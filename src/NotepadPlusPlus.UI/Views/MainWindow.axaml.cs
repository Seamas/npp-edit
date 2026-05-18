using Avalonia.Controls;
using Avalonia.VisualTree;
using NotepadPlusPlus.Editor;
using NotepadPlusPlus.UI.ViewModels;

namespace NotepadPlusPlus.UI.Views;

public partial class MainWindow : Window
{
    private MainWindowViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        
        // Subscribe to DataContext changes to hook up event handlers
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        // Unsubscribe from old ViewModel events
        if (_viewModel != null)
        {
            _viewModel.CutRequested -= OnCutRequested;
            _viewModel.CopyRequested -= OnCopyRequested;
            _viewModel.PasteRequested -= OnPasteRequested;
            _viewModel.SelectAllRequested -= OnSelectAllRequested;
            _viewModel.DeleteRequested -= OnDeleteRequested;
            _viewModel = null;
        }

        // Subscribe to new ViewModel events
        if (DataContext is MainWindowViewModel newViewModel)
        {
            _viewModel = newViewModel;
            newViewModel.CutRequested += OnCutRequested;
            newViewModel.CopyRequested += OnCopyRequested;
            newViewModel.PasteRequested += OnPasteRequested;
            newViewModel.SelectAllRequested += OnSelectAllRequested;
            newViewModel.DeleteRequested += OnDeleteRequested;
        }
    }

    private void OnCutRequested(object? sender, System.EventArgs e)
    {
        GetActiveEditor()?.Cut();
    }

    private void OnCopyRequested(object? sender, System.EventArgs e)
    {
        GetActiveEditor()?.Copy();
    }

    private void OnPasteRequested(object? sender, System.EventArgs e)
    {
        GetActiveEditor()?.Paste();
    }

    private void OnSelectAllRequested(object? sender, System.EventArgs e)
    {
        GetActiveEditor()?.SelectAll();
    }

    private void OnDeleteRequested(object? sender, System.EventArgs e)
    {
        GetActiveEditor()?.DeleteSelection();
    }

    private TextEditorControl? GetActiveEditor()
    {
        // Find the TabControl
        var tabControl = this.FindDescendantOfType<TabControl>();
        if (tabControl == null)
            return null;

        // The SelectedContent might be the TextEditorControl directly or wrapped
        if (tabControl.SelectedContent is TextEditorControl editor)
        {
            return editor;
        }
        
        // Or search for it in the visual tree
        return tabControl.FindDescendantOfType<TextEditorControl>();
    }
}