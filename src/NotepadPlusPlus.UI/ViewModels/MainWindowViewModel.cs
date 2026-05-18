using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NotepadPlusPlus.Core;
using NotepadPlusPlus.Languages;
using NotepadPlusPlus.Themes;

namespace NotepadPlusPlus.UI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly DocumentManager _documentManager;
    private readonly LanguageRegistry _languageRegistry;
    private readonly ThemeRegistry _themeRegistry;
    private readonly Window? _parentWindow;

    [ObservableProperty]
    private ITheme _currentTheme;

    [ObservableProperty]
    private bool _showLineNumbers = true;

    [ObservableProperty]
    private bool _wordWrap;

    [ObservableProperty]
    private double _fontSize = 14;

    [ObservableProperty]
    private string _statusBarText = "Ready";

    public MainWindowViewModel() : this(null) { }

    public MainWindowViewModel(Window? parentWindow)
    {
        _parentWindow = parentWindow;
        _languageRegistry = new LanguageRegistry();
        _languageRegistry.RegisterDefaultLanguages();
        
        _themeRegistry = new ThemeRegistry();
        _currentTheme = _themeRegistry.CurrentTheme;
        
        _documentManager = new DocumentManager(_languageRegistry);
        _documentManager.ActiveDocumentChanged += OnActiveDocumentChanged;

        // Initialize commands
        NewDocumentCommand = new AsyncRelayCommand(NewDocumentAsync);
        OpenDocumentCommand = new AsyncRelayCommand(OpenDocumentAsync);
        SaveDocumentCommand = new AsyncRelayCommand(SaveDocumentAsync, () => CanSave);
        SaveAsDocumentCommand = new AsyncRelayCommand(SaveAsDocumentAsync, () => CanSaveAs);
        CloseDocumentCommand = new AsyncRelayCommand<IDocument>(CloseDocumentAsync, _ => CanClose);
        ExitCommand = new RelayCommand(Exit);
        
        UndoCommand = new RelayCommand(Undo, () => CanUndo);
        RedoCommand = new RelayCommand(Redo, () => CanRedo);
        CutCommand = new RelayCommand(Cut, () => CanCut);
        CopyCommand = new RelayCommand(Copy, () => CanCopy);
        PasteCommand = new RelayCommand(Paste, () => CanPaste);
        DeleteCommand = new RelayCommand(Delete);
        SelectAllCommand = new RelayCommand(SelectAll);
        
        FindCommand = new RelayCommand(Find);
        FindNextCommand = new RelayCommand(Find);
        FindPreviousCommand = new RelayCommand(Find);
        ReplaceCommand = new RelayCommand(Replace);
        GoToLineCommand = new RelayCommand(GoToLine);
        
        ZoomInCommand = new RelayCommand(ZoomIn);
        ZoomOutCommand = new RelayCommand(ZoomOut);
        ZoomResetCommand = new RelayCommand(ZoomReset);
        
        ToggleWordWrapCommand = new RelayCommand(() => WordWrap = !WordWrap);
        ToggleLineNumbersCommand = new RelayCommand(() => ShowLineNumbers = !ShowLineNumbers);
        SetDarkThemeCommand = new RelayCommand(() => IsDarkTheme = true);
        SetLightThemeCommand = new RelayCommand(() => IsLightTheme = true);
        
        SetLanguageCommand = new RelayCommand<string>(SetLanguage);
        PluginManagerCommand = new RelayCommand(() => { });
        AboutCommand = new RelayCommand(ShowAbout);
    }

    #region Properties

    public ReadOnlyObservableCollection<IDocument> Documents => _documentManager.Documents;
    
    public IDocument? ActiveDocument
    {
        get => _documentManager.ActiveDocument;
        set => _documentManager.ActiveDocument = value;
    }

    public bool HasDocuments => Documents.Count > 0;
    
    public bool CanSave => ActiveDocument != null;
    public bool CanSaveAs => ActiveDocument != null;
    public bool CanClose => ActiveDocument != null;
    public bool CanUndo => ActiveDocument is Document doc && doc.CanUndo;
    public bool CanRedo => ActiveDocument is Document doc && doc.CanRedo;
    public bool CanCut => ActiveDocument != null;
    public bool CanCopy => ActiveDocument != null;
    public bool CanPaste => ActiveDocument != null;
    public bool HasSelection => ActiveDocument != null; // Simplified

    public bool IsDarkTheme
    {
        get => CurrentTheme.IsDark;
        set
        {
            if (value && !CurrentTheme.IsDark)
            {
                CurrentTheme = _themeRegistry.GetTheme("dark") ?? CurrentTheme;
            }
        }
    }

    public bool IsLightTheme
    {
        get => !CurrentTheme.IsDark;
        set
        {
            if (value && CurrentTheme.IsDark)
            {
                CurrentTheme = _themeRegistry.GetTheme("light") ?? CurrentTheme;
            }
        }
    }

    public string CursorPositionText
    {
        get
        {
            if (ActiveDocument == null)
                return string.Empty;
            return $"Ln {ActiveDocument.CurrentLine + 1}, Col {ActiveDocument.CurrentColumn + 1}";
        }
    }

    public string SelectionText => "Sel 0"; // Simplified
    
    public string EncodingText => ActiveDocument?.Encoding.EncodingName ?? string.Empty;
    
    public string LanguageText => ActiveDocument?.Language?.Name ?? "Plain Text";
    
    public string ZoomText => $"{FontSize / 14.0 * 100:F0}%";

    #endregion

    #region Commands

    public ICommand NewDocumentCommand { get; }
    public ICommand OpenDocumentCommand { get; }
    public ICommand SaveDocumentCommand { get; }
    public ICommand SaveAsDocumentCommand { get; }
    public ICommand CloseDocumentCommand { get; }
    public ICommand ExitCommand { get; }
    
    public ICommand UndoCommand { get; }
    public ICommand RedoCommand { get; }
    public ICommand CutCommand { get; }
    public ICommand CopyCommand { get; }
    public ICommand PasteCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand SelectAllCommand { get; }
    
    public ICommand FindCommand { get; }
    public ICommand FindNextCommand { get; }
    public ICommand FindPreviousCommand { get; }
    public ICommand ReplaceCommand { get; }
    public ICommand GoToLineCommand { get; }
    
    public ICommand ZoomInCommand { get; }
    public ICommand ZoomOutCommand { get; }
    public ICommand ZoomResetCommand { get; }
    
    public ICommand SetLanguageCommand { get; }
    public ICommand PluginManagerCommand { get; }
    public ICommand AboutCommand { get; }
    public ICommand ToggleWordWrapCommand { get; }
    public ICommand ToggleLineNumbersCommand { get; }
    public ICommand SetDarkThemeCommand { get; }
    public ICommand SetLightThemeCommand { get; }

    #endregion

    #region Command Implementations

    private async Task NewDocumentAsync()
    {
        _documentManager.NewDocument();
        OnPropertyChanged(nameof(HasDocuments));
        UpdateCommandStates();
    }

    private async Task OpenDocumentAsync()
    {
        if (_parentWindow == null) return;

        var options = new FilePickerOpenOptions
        {
            Title = "Open File",
            AllowMultiple = true,
            FileTypeFilter = new List<FilePickerFileType>
            {
                new("All Files") { Patterns = new[] { "*.*" } },
                new("C# Files") { Patterns = new[] { "*.cs" } },
                new("Java Files") { Patterns = new[] { "*.java" } },
                new("C/C++ Files") { Patterns = new[] { "*.c", "*.cpp", "*.h", "*.hpp" } },
                new("Text Files") { Patterns = new[] { "*.txt" } }
            }
        };

        var result = await _parentWindow.StorageProvider.OpenFilePickerAsync(options);
        
        foreach (var file in result)
        {
            if (file.TryGetLocalPath() is string path)
            {
                await _documentManager.OpenDocumentAsync(path);
            }
        }
        
        OnPropertyChanged(nameof(HasDocuments));
        UpdateCommandStates();
    }

    private async Task SaveDocumentAsync()
    {
        if (ActiveDocument == null) return;

        if (ActiveDocument.IsNew)
        {
            await SaveAsDocumentAsync();
        }
        else
        {
            await _documentManager.SaveDocumentAsync(ActiveDocument);
        }
        
        UpdateCommandStates();
    }

    private async Task SaveAsDocumentAsync()
    {
        if (ActiveDocument == null || _parentWindow == null) return;

        var options = new FilePickerSaveOptions
        {
            Title = "Save As",
            DefaultExtension = ".txt",
            FileTypeChoices = new List<FilePickerFileType>
            {
                new("Text Files") { Patterns = new[] { "*.txt" } },
                new("All Files") { Patterns = new[] { "*.*" } }
            }
        };

        var result = await _parentWindow.StorageProvider.SaveFilePickerAsync(options);
        
        if (result != null && result.TryGetLocalPath() is string path)
        {
            await _documentManager.SaveDocumentAsAsync(ActiveDocument, path);
        }
        
        UpdateCommandStates();
    }

    private async Task CloseDocumentAsync(IDocument? document)
    {
        var docToClose = document ?? ActiveDocument;
        if (docToClose == null) return;

        if (docToClose.IsModified)
        {
            // Show save prompt (simplified - just save for now)
            await _documentManager.SaveDocumentAsync(docToClose);
        }

        _documentManager.CloseDocument(docToClose);
        OnPropertyChanged(nameof(HasDocuments));
        UpdateCommandStates();
    }

    private void Exit()
    {
        if (App.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }

    private void Undo()
    {
        if (ActiveDocument is Document doc)
        {
            doc.Undo();
        }
    }

    private void Redo()
    {
        if (ActiveDocument is Document doc)
        {
            doc.Redo();
        }
    }

    public event EventHandler? CutRequested;
    public event EventHandler? CopyRequested;
    public event EventHandler? PasteRequested;
    public event EventHandler? SelectAllRequested;

    private void Cut()
    {
        CutRequested?.Invoke(this, EventArgs.Empty);
    }

    private void Copy()
    {
        CopyRequested?.Invoke(this, EventArgs.Empty);
    }

    private void Paste()
    {
        PasteRequested?.Invoke(this, EventArgs.Empty);
    }

    private void Delete()
    {
        // Delete selected text - handled by editor
        DeleteRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? DeleteRequested;

    private void SelectAll()
    {
        SelectAllRequested?.Invoke(this, EventArgs.Empty);
    }

    private void Find()
    {
        // Show find dialog
    }

    private void Replace()
    {
        // Show replace dialog
    }

    private void GoToLine()
    {
        // Show go to line dialog
    }

    private void ZoomIn()
    {
        FontSize = Math.Min(FontSize + 2, 72);
    }

    private void ZoomOut()
    {
        FontSize = Math.Max(FontSize - 2, 8);
    }

    private void ZoomReset()
    {
        FontSize = 14;
    }

    private void SetLanguage(string? languageId)
    {
        if (ActiveDocument == null || languageId == null) return;

        var language = _languageRegistry.GetLanguageById(languageId);
        if (language != null && ActiveDocument is Document doc)
        {
            doc.Language = language;
            OnPropertyChanged(nameof(LanguageText));
        }
    }

    private void ShowAbout()
    {
        // Show about dialog
    }

    #endregion

    #region Event Handlers

    private void OnActiveDocumentChanged(object? sender, IDocument? e)
    {
        OnPropertyChanged(nameof(ActiveDocument));
        OnPropertyChanged(nameof(CursorPositionText));
        OnPropertyChanged(nameof(EncodingText));
        OnPropertyChanged(nameof(LanguageText));
        UpdateCommandStates();
    }

    partial void OnCurrentThemeChanged(ITheme value)
    {
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(IsLightTheme));
    }

    partial void OnFontSizeChanged(double value)
    {
        OnPropertyChanged(nameof(ZoomText));
    }

    #endregion

    private void UpdateCommandStates()
    {
        // Notify that CanExecute may have changed
        (SaveDocumentCommand as AsyncRelayCommand)?.NotifyCanExecuteChanged();
        (SaveAsDocumentCommand as AsyncRelayCommand)?.NotifyCanExecuteChanged();
        (CloseDocumentCommand as AsyncRelayCommand<IDocument>)?.NotifyCanExecuteChanged();
        (UndoCommand as RelayCommand)?.NotifyCanExecuteChanged();
        (RedoCommand as RelayCommand)?.NotifyCanExecuteChanged();
        (CutCommand as RelayCommand)?.NotifyCanExecuteChanged();
        (CopyCommand as RelayCommand)?.NotifyCanExecuteChanged();
        (PasteCommand as RelayCommand)?.NotifyCanExecuteChanged();
        
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(CanSaveAs));
        OnPropertyChanged(nameof(CanClose));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(CanCut));
        OnPropertyChanged(nameof(CanCopy));
        OnPropertyChanged(nameof(CanPaste));
    }
}
