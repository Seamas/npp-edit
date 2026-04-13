using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// API for editor operations available to plugins.
    /// </summary>
    public interface IEditorApi
    {
        /// <summary>
        /// Gets the currently active document.
        /// </summary>
        IDocument? ActiveDocument { get; }

        /// <summary>
        /// Gets all open documents.
        /// </summary>
        IReadOnlyList<IDocument> OpenDocuments { get; }

        /// <summary>
        /// Creates a new document.
        /// </summary>
        Task<IDocument> NewDocumentAsync();

        /// <summary>
        /// Opens a document from the specified file path.
        /// </summary>
        Task<IDocument?> OpenDocumentAsync(string filePath);

        /// <summary>
        /// Saves the specified document.
        /// </summary>
        Task<bool> SaveDocumentAsync(IDocument document);

        /// <summary>
        /// Saves the specified document to a new location.
        /// </summary>
        Task<bool> SaveDocumentAsAsync(IDocument document, string filePath);

        /// <summary>
        /// Closes the specified document.
        /// </summary>
        Task<bool> CloseDocumentAsync(IDocument document);

        /// <summary>
        /// Closes all open documents.
        /// </summary>
        Task<bool> CloseAllDocumentsAsync();

        /// <summary>
        /// Activates the specified document.
        /// </summary>
        void ActivateDocument(IDocument document);

        /// <summary>
        /// Gets the selected text in the active document.
        /// </summary>
        string? GetSelectedText();

        /// <summary>
        /// Sets the selected text in the active document.
        /// </summary>
        void SetSelectedText(string text);

        /// <summary>
        /// Gets the current selection range.
        /// </summary>
        (int Start, int Length) GetSelection();

        /// <summary>
        /// Sets the current selection range.
        /// </summary>
        void SetSelection(int start, int length);

        /// <summary>
        /// Inserts text at the current caret position.
        /// </summary>
        void InsertText(string text);

        /// <summary>
        /// Inserts text at the specified offset.
        /// </summary>
        void InsertTextAt(int offset, string text);

        /// <summary>
        /// Replaces the current selection with the specified text.
        /// </summary>
        void ReplaceSelection(string text);

        /// <summary>
        /// Finds text in the active document.
        /// </summary>
        IEnumerable<(int Start, int Length)> Find(string pattern, bool matchCase = false, bool wholeWord = false, bool useRegex = false);

        /// <summary>
        /// Replaces text in the active document.
        /// </summary>
        int Replace(string pattern, string replacement, bool matchCase = false, bool wholeWord = false, bool useRegex = false, bool replaceAll = false);

        /// <summary>
        /// Goes to the specified line number.
        /// </summary>
        void GoToLine(int lineNumber);

        /// <summary>
        /// Goes to the specified offset.
        /// </summary>
        void GoToOffset(int offset);

        /// <summary>
        /// Undoes the last action.
        /// </summary>
        void Undo();

        /// <summary>
        /// Redoes the last undone action.
        /// </summary>
        void Redo();

        /// <summary>
        /// Cuts the current selection to the clipboard.
        /// </summary>
        void Cut();

        /// <summary>
        /// Copies the current selection to the clipboard.
        /// </summary>
        void Copy();

        /// <summary>
        /// Pastes from the clipboard.
        /// </summary>
        void Paste();

        /// <summary>
        /// Selects all text in the active document.
        /// </summary>
        void SelectAll();

        /// <summary>
        /// Event raised when the active document changes.
        /// </summary>
        event EventHandler<IDocument?>? ActiveDocumentChanged;

        /// <summary>
        /// Event raised when a document is modified.
        /// </summary>
        event EventHandler<IDocument>? DocumentModified;

        /// <summary>
        /// Event raised when the selection changes.
        /// </summary>
        event EventHandler? SelectionChanged;
    }
}
