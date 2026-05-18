using System;
using System.ComponentModel;
using System.Text;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// Represents a document in the editor.
    /// </summary>
    public interface IDocument : INotifyPropertyChanged, IDisposable
    {
        /// <summary>
        /// Gets or sets the document title.
        /// </summary>
        string Title { get; set; }

        /// <summary>
        /// Gets or sets the file path of the document.
        /// </summary>
        string? FilePath { get; set; }

        /// <summary>
        /// Gets the file name without path.
        /// </summary>
        string FileName { get; }

        /// <summary>
        /// Gets or sets the text content of the document.
        /// </summary>
        string Text { get; set; }

        /// <summary>
        /// Gets or sets the encoding of the document.
        /// </summary>
        Encoding Encoding { get; set; }

        /// <summary>
        /// Gets a value indicating whether the document has been modified.
        /// </summary>
        bool IsModified { get; }

        /// <summary>
        /// Gets a value indicating whether the document is new (not saved to disk).
        /// </summary>
        bool IsNew { get; }

        /// <summary>
        /// Gets the language definition associated with this document.
        /// </summary>
        ILanguageDefinition? Language { get; }

        /// <summary>
        /// Gets or sets the current caret position (character offset from start).
        /// </summary>
        int CaretOffset { get; set; }

        /// <summary>
        /// Gets or sets the current line number (0-based).
        /// </summary>
        int CurrentLine { get; set; }

        /// <summary>
        /// Gets or sets the current column number (0-based).
        /// </summary>
        int CurrentColumn { get; set; }

        /// <summary>
        /// Gets or sets the selection start offset.
        /// </summary>
        int SelectionStart { get; set; }

        /// <summary>
        /// Gets or sets the selection length.
        /// </summary>
        int SelectionLength { get; set; }

        /// <summary>
        /// Gets the selected text.
        /// </summary>
        string SelectedText { get; }

        /// <summary>
        /// Gets a value indicating whether there is an active selection.
        /// </summary>
        bool HasSelection { get; }

        /// <summary>
        /// Selects the specified range.
        /// </summary>
        void Select(int start, int length);

        /// <summary>
        /// Clears the current selection.
        /// </summary>
        void ClearSelection();

        /// <summary>
        /// Marks the document as saved.
        /// </summary>
        void MarkAsSaved();

        /// <summary>
        /// Marks the document as modified.
        /// </summary>
        void MarkAsModified();

        /// <summary>
        /// Inserts text at the specified offset.
        /// </summary>
        void Insert(int offset, string text);

        /// <summary>
        /// Removes text from the specified range.
        /// </summary>
        void Remove(int offset, int length);

        /// <summary>
        /// Replaces text in the specified range.
        /// </summary>
        void Replace(int offset, int length, string text);

        /// <summary>
        /// Gets the text in the specified range.
        /// </summary>
        string GetText(int offset, int length);

        /// <summary>
        /// Gets the total number of lines in the document.
        /// </summary>
        int LineCount { get; }

        /// <summary>
        /// Gets the length of the specified line.
        /// </summary>
        int GetLineLength(int lineIndex);

        /// <summary>
        /// Gets the text of the specified line.
        /// </summary>
        string GetLineText(int lineIndex);

        /// <summary>
        /// Gets the offset of the specified line.
        /// </summary>
        int GetLineOffset(int lineIndex);

        /// <summary>
        /// Converts an offset to a line number.
        /// </summary>
        int OffsetToLine(int offset);

        /// <summary>
        /// Converts an offset to a column number.
        /// </summary>
        int OffsetToColumn(int offset);

        /// <summary>
        /// Converts a line and column to an offset.
        /// </summary>
        int LineColumnToOffset(int line, int column);

        /// <summary>
        /// Event raised when the document text changes.
        /// </summary>
        event EventHandler<DocumentChangeEventArgs>? TextChanged;

        /// <summary>
        /// Event raised when the caret position changes.
        /// </summary>
        event EventHandler? CaretPositionChanged;
    }

    /// <summary>
    /// Event arguments for document text changes.
    /// </summary>
    public class DocumentChangeEventArgs : EventArgs
    {
        public int Offset { get; }
        public int RemovedLength { get; }
        public int InsertedLength { get; }
        public string? RemovedText { get; }
        public string? InsertedText { get; }

        public DocumentChangeEventArgs(int offset, int removedLength, int insertedLength, string? removedText = null, string? insertedText = null)
        {
            Offset = offset;
            RemovedLength = removedLength;
            InsertedLength = insertedLength;
            RemovedText = removedText;
            InsertedText = insertedText;
        }
    }
}
