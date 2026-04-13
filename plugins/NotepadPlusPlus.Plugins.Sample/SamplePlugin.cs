using System;
using System.Collections.Generic;
using System.Composition;
using System.Threading.Tasks;
using NotepadPlusPlus.Core;

namespace NotepadPlusPlus.Plugins.Sample
{
    /// <summary>
    /// A sample plugin demonstrating the plugin API.
    /// </summary>
    [Export(typeof(IPlugin))]
    [PluginMetadata(
        Id = "SamplePlugin",
        Name = "Sample Plugin",
        Description = "A sample plugin demonstrating the Notepad++ plugin API",
        Version = "1.0.0",
        Author = "Notepad++ Clone Team",
        MinimumHostVersion = "1.0.0"
    )]
    public class SamplePlugin : IPlugin
    {
        private IPluginHost? _host;
        private readonly List<IMenuItem> _menuItems = new();
        private int _documentOpenCount = 0;

        public IPluginMetadata Metadata { get; } = new SamplePluginMetadata();

        public Task InitializeAsync(IPluginHost host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));

            // Subscribe to events
            host.DocumentOpened += OnDocumentOpened;
            host.DocumentSaved += OnDocumentSaved;

            // Create menu items
            CreateMenuItems();

            host.Logger.Info("SamplePlugin initialized successfully");

            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            _host?.Logger.Info("SamplePlugin shutting down");

            // Unsubscribe from events
            if (_host != null)
            {
                _host.DocumentOpened -= OnDocumentOpened;
                _host.DocumentSaved -= OnDocumentSaved;
            }

            return Task.CompletedTask;
        }

        public IEnumerable<IMenuItem> GetMenuItems()
        {
            return _menuItems;
        }

        public IEnumerable<IToolbarItem> GetToolbarItems()
        {
            // No toolbar items for this sample
            return Array.Empty<IToolbarItem>();
        }

        public void Dispose()
        {
            ShutdownAsync().Wait();
        }

        private void CreateMenuItems()
        {
            // Add a menu item under Plugins menu
            _menuItems.Add(new PluginMenuItem(
                "Plugins/Sample/Show Statistics",
                "Show Document Statistics",
                null,
                0,
                OnShowStatisticsAsync
            ));

            _menuItems.Add(new PluginMenuItem(
                "Plugins/Sample/Insert Timestamp",
                "Insert Timestamp",
                null,
                1,
                OnInsertTimestampAsync
            ));

            _menuItems.Add(new PluginMenuItem(
                "Plugins/Sample/About",
                "About Sample Plugin",
                null,
                100,
                OnShowAboutAsync
            ));
        }

        private void OnDocumentOpened(object? sender, IDocument document)
        {
            _documentOpenCount++;
            _host?.Logger.Info($"Document opened: {document.FileName} (Total: {_documentOpenCount})");
        }

        private void OnDocumentSaved(object? sender, IDocument document)
        {
            _host?.Logger.Info($"Document saved: {document.FileName}");
        }

        private async Task OnShowStatisticsAsync()
        {
            if (_host?.Editor.ActiveDocument == null)
            {
                await _host!.UI.ShowMessageBoxAsync(
                    "No Document",
                    "Please open a document first.",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            var doc = _host.Editor.ActiveDocument;
            var lineCount = doc.LineCount;
            var charCount = doc.Text.Length;
            var wordCount = doc.Text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;

            var message = $"""
                Document Statistics:
                
                File: {doc.FileName}
                Lines: {lineCount:N0}
                Characters: {charCount:N0}
                Words: {wordCount:N0}
                Encoding: {doc.Encoding.EncodingName}
                """;

            await _host.UI.ShowMessageBoxAsync(
                "Document Statistics",
                message,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private async Task OnInsertTimestampAsync()
        {
            if (_host?.Editor.ActiveDocument == null)
                return;

            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            _host.Editor.InsertText($"// {timestamp}{Environment.NewLine}");
        }

        private async Task OnShowAboutAsync()
        {
            await _host!.UI.ShowMessageBoxAsync(
                "About Sample Plugin",
                """
                Sample Plugin for Notepad++ Clone
                
                Version: 1.0.0
                Author: Notepad++ Clone Team
                
                This is a demonstration plugin showing
                how to extend the editor with custom
                functionality.
                """,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    /// <summary>
    /// Metadata for the sample plugin.
    /// </summary>
    public class SamplePluginMetadata : IPluginMetadata
    {
        public string Id => "SamplePlugin";
        public string Name => "Sample Plugin";
        public string Description => "A sample plugin demonstrating the Notepad++ plugin API";
        public string Version => "1.0.0";
        public string Author => "Notepad++ Clone Team";
        public string MinimumHostVersion => "1.0.0";
    }

    /// <summary>
    /// Simple implementation of IMenuItem for plugins.
    /// </summary>
    public class PluginMenuItem : IMenuItem
    {
        private readonly Func<Task> _executeAction;

        public string Path { get; }
        public string Text { get; }
        public string? Shortcut { get; }
        public string? Icon { get; }
        public int Order { get; }
        public bool IsEnabled => true;
        public bool IsChecked => false;
        public IEnumerable<IMenuItem>? Children => null;

        public PluginMenuItem(string path, string text, string? shortcut, int order, Func<Task> executeAction)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Shortcut = shortcut;
            Order = order;
            _executeAction = executeAction ?? throw new ArgumentNullException(nameof(executeAction));
        }

        public Task ExecuteAsync()
        {
            return _executeAction();
        }
    }
}
