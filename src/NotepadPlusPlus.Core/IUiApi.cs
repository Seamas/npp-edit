using System;
using System.Threading.Tasks;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// API for UI operations available to plugins.
    /// </summary>
    public interface IUiApi
    {
        /// <summary>
        /// Shows a message box.
        /// </summary>
        Task<MessageBoxResult> ShowMessageBoxAsync(string title, string message, MessageBoxButtons buttons = MessageBoxButtons.OK, MessageBoxIcon icon = MessageBoxIcon.Information);

        /// <summary>
        /// Shows an input dialog.
        /// </summary>
        Task<string?> ShowInputDialogAsync(string title, string prompt, string defaultValue = "");

        /// <summary>
        /// Shows a file open dialog.
        /// </summary>
        Task<string[]?> ShowOpenFileDialogAsync(string title, string? filter = null, bool allowMultiple = false);

        /// <summary>
        /// Shows a file save dialog.
        /// </summary>
        Task<string?> ShowSaveFileDialogAsync(string title, string? filter = null, string? defaultFileName = null);

        /// <summary>
        /// Shows a folder browser dialog.
        /// </summary>
        Task<string?> ShowFolderBrowserDialogAsync(string title, string? initialPath = null);

        /// <summary>
        /// Creates a dockable panel.
        /// </summary>
        IDockablePanel CreateDockablePanel(string id, string title, object content, DockLocation location);

        /// <summary>
        /// Shows a dockable panel.
        /// </summary>
        void ShowDockablePanel(IDockablePanel panel);

        /// <summary>
        /// Hides a dockable panel.
        /// </summary>
        void HideDockablePanel(IDockablePanel panel);

        /// <summary>
        /// Gets the main window handle or reference.
        /// </summary>
        object MainWindow { get; }

        /// <summary>
        /// Gets or sets the status bar text.
        /// </summary>
        string StatusBarText { get; set; }

        /// <summary>
        /// Shows a progress indicator.
        /// </summary>
        void ShowProgress(string message);

        /// <summary>
        /// Hides the progress indicator.
        /// </summary>
        void HideProgress();

        /// <summary>
        /// Updates the progress indicator.
        /// </summary>
        void UpdateProgress(int percentComplete, string? message = null);
    }

    /// <summary>
    /// Represents a dockable panel.
    /// </summary>
    public interface IDockablePanel
    {
        /// <summary>
        /// Gets the unique identifier of the panel.
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Gets or sets the title of the panel.
        /// </summary>
        string Title { get; set; }

        /// <summary>
        /// Gets or sets the content of the panel.
        /// </summary>
        object Content { get; set; }

        /// <summary>
        /// Gets or sets the location of the panel.
        /// </summary>
        DockLocation Location { get; set; }

        /// <summary>
        /// Gets a value indicating whether the panel is visible.
        /// </summary>
        bool IsVisible { get; }

        /// <summary>
        /// Event raised when the panel is closed.
        /// </summary>
        event EventHandler? Closed;
    }

    /// <summary>
    /// Dock location for panels.
    /// </summary>
    public enum DockLocation
    {
        Left,
        Right,
        Bottom,
        Top,
        Document,
        Floating
    }

    /// <summary>
    /// Message box button combinations.
    /// </summary>
    public enum MessageBoxButtons
    {
        OK,
        OKCancel,
        YesNo,
        YesNoCancel,
        RetryCancel,
        AbortRetryIgnore
    }

    /// <summary>
    /// Message box icons.
    /// </summary>
    public enum MessageBoxIcon
    {
        None,
        Information,
        Warning,
        Error,
        Question
    }

    /// <summary>
    /// Message box results.
    /// </summary>
    public enum MessageBoxResult
    {
        None,
        OK,
        Cancel,
        Yes,
        No,
        Retry,
        Abort,
        Ignore
    }
}
