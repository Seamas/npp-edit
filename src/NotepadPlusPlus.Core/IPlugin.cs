using System;
using System.Collections.Generic;
using System.Composition;
using System.Threading.Tasks;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// Metadata attribute for plugins.
    /// </summary>
    [MetadataAttribute]
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class PluginMetadataAttribute : Attribute
    {
        /// <summary>
        /// Gets or sets the unique identifier of the plugin.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name of the plugin.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description of the plugin.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the version of the plugin.
        /// </summary>
        public string Version { get; set; } = "1.0.0";

        /// <summary>
        /// Gets or sets the author of the plugin.
        /// </summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the minimum host version required.
        /// </summary>
        public string MinimumHostVersion { get; set; } = "1.0.0";
    }

    /// <summary>
    /// Interface for plugin metadata.
    /// </summary>
    public interface IPluginMetadata
    {
        string Id { get; }
        string Name { get; }
        string Description { get; }
        string Version { get; }
        string Author { get; }
        string MinimumHostVersion { get; }
    }

    /// <summary>
    /// Represents a plugin that can extend the editor functionality.
    /// </summary>
    public interface IPlugin : IDisposable
    {
        /// <summary>
        /// Gets the metadata for this plugin.
        /// </summary>
        IPluginMetadata Metadata { get; }

        /// <summary>
        /// Initializes the plugin with the plugin host.
        /// </summary>
        Task InitializeAsync(IPluginHost host);

        /// <summary>
        /// Called when the plugin is being shut down.
        /// </summary>
        Task ShutdownAsync();

        /// <summary>
        /// Gets the menu items contributed by this plugin.
        /// </summary>
        IEnumerable<IMenuItem> GetMenuItems();

        /// <summary>
        /// Gets the toolbar items contributed by this plugin.
        /// </summary>
        IEnumerable<IToolbarItem> GetToolbarItems();
    }

    /// <summary>
    /// Represents a menu item contributed by a plugin.
    /// </summary>
    public interface IMenuItem
    {
        /// <summary>
        /// Gets the path of the menu item (e.g., "File/New" or "Plugins/MyPlugin/Action").
        /// </summary>
        string Path { get; }

        /// <summary>
        /// Gets the display text of the menu item.
        /// </summary>
        string Text { get; }

        /// <summary>
        /// Gets the keyboard shortcut for this menu item.
        /// </summary>
        string? Shortcut { get; }

        /// <summary>
        /// Gets the icon path or resource key.
        /// </summary>
        string? Icon { get; }

        /// <summary>
        /// Gets the order of the menu item within its parent.
        /// </summary>
        int Order { get; }

        /// <summary>
        /// Gets a value indicating whether the menu item is enabled.
        /// </summary>
        bool IsEnabled { get; }

        /// <summary>
        /// Gets a value indicating whether the menu item is checked.
        /// </summary>
        bool IsChecked { get; }

        /// <summary>
        /// Gets the sub-menu items.
        /// </summary>
        IEnumerable<IMenuItem>? Children { get; }

        /// <summary>
        /// Executes the menu item action.
        /// </summary>
        Task ExecuteAsync();
    }

    /// <summary>
    /// Represents a toolbar item contributed by a plugin.
    /// </summary>
    public interface IToolbarItem
    {
        /// <summary>
        /// Gets the unique identifier of the toolbar item.
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Gets the tooltip text.
        /// </summary>
        string? Tooltip { get; }

        /// <summary>
        /// Gets the icon path or resource key.
        /// </summary>
        string Icon { get; }

        /// <summary>
        /// Gets the order of the toolbar item.
        /// </summary>
        int Order { get; }

        /// <summary>
        /// Gets a value indicating whether the toolbar item is enabled.
        /// </summary>
        bool IsEnabled { get; }

        /// <summary>
        /// Executes the toolbar item action.
        /// </summary>
        Task ExecuteAsync();
    }

    /// <summary>
    /// Host interface provided to plugins.
    /// </summary>
    public interface IPluginHost
    {
        /// <summary>
        /// Gets the host version.
        /// </summary>
        string HostVersion { get; }

        /// <summary>
        /// Gets the editor API.
        /// </summary>
        IEditorApi Editor { get; }

        /// <summary>
        /// Gets the UI API.
        /// </summary>
        IUiApi UI { get; }

        /// <summary>
        /// Gets the settings API.
        /// </summary>
        ISettingsApi Settings { get; }

        /// <summary>
        /// Gets the logger for the plugin.
        /// </summary>
        IPluginLogger Logger { get; }

        /// <summary>
        /// Event raised when a document is opened.
        /// </summary>
        event EventHandler<IDocument>? DocumentOpened;

        /// <summary>
        /// Event raised when a document is closed.
        /// </summary>
        event EventHandler<IDocument>? DocumentClosed;

        /// <summary>
        /// Event raised when a document is saved.
        /// </summary>
        event EventHandler<IDocument>? DocumentSaved;

        /// <summary>
        /// Event raised when the active document changes.
        /// </summary>
        event EventHandler<IDocument?>? ActiveDocumentChanged;

        /// <summary>
        /// Event raised when text is modified in the active document.
        /// </summary>
        event EventHandler<DocumentChangeEventArgs>? DocumentTextChanged;
    }

    /// <summary>
    /// Logger interface for plugins.
    /// </summary>
    public interface IPluginLogger
    {
        void Debug(string message);
        void Info(string message);
        void Warning(string message);
        void Error(string message, Exception? exception = null);
    }
}
