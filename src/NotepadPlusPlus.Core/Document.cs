using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// Default implementation of the document interface.
    /// </summary>
    public class Document : IDocument
    {
        private string _title = "Untitled";
        private string? _filePath;
        private string _text = string.Empty;
        private Encoding _encoding = Encoding.UTF8;
        private bool _isModified;
        private int _caretOffset;
        private int _currentLine;
        private int _currentColumn;
        private int _selectionStart;
        private int _selectionLength;
        private ILanguageDefinition? _language;
        private readonly List<DocumentChange> _undoStack = new();
        private readonly List<DocumentChange> _redoStack = new();
        private bool _isUndoing;
        private int _undoGroupDepth;
        private List<DocumentChange>? _currentUndoGroup;

        /// <inheritdoc />
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        /// <inheritdoc />
        public string? FilePath
        {
            get => _filePath;
            set
            {
                if (SetProperty(ref _filePath, value))
                {
                    OnPropertyChanged(nameof(FileName));
                    OnPropertyChanged(nameof(IsNew));
                    UpdateTitle();
                }
            }
        }

        /// <inheritdoc />
        public string FileName => Path.GetFileName(_filePath) ?? _title;

        /// <inheritdoc />
        public string Text
        {
            get => _text;
            set
            {
                if (_text != value)
                {
                    var oldText = _text;
                    _text = value ?? string.Empty;
                    OnPropertyChanged();
                    MarkAsModified();
                    OnTextChanged(new DocumentChangeEventArgs(0, oldText?.Length ?? 0, _text.Length, oldText, _text));
                }
            }
        }

        /// <inheritdoc />
        public Encoding Encoding
        {
            get => _encoding;
            set => SetProperty(ref _encoding, value);
        }

        /// <inheritdoc />
        public bool IsModified
        {
            get => _isModified;
            private set => SetProperty(ref _isModified, value);
        }

        /// <inheritdoc />
        public bool IsNew => string.IsNullOrEmpty(_filePath);

        /// <inheritdoc />
        public ILanguageDefinition? Language
        {
            get => _language;
            set => SetProperty(ref _language, value);
        }

        /// <inheritdoc />
        public int CaretOffset
        {
            get => _caretOffset;
            set
            {
                if (SetProperty(ref _caretOffset, Math.Clamp(value, 0, _text.Length)))
                {
                    UpdateLineColumnFromOffset();
                    CaretPositionChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        /// <inheritdoc />
        public int CurrentLine
        {
            get => _currentLine;
            set
            {
                if (SetProperty(ref _currentLine, Math.Clamp(value, 0, Math.Max(0, LineCount - 1))))
                {
                    UpdateOffsetFromLineColumn();
                }
            }
        }

        /// <inheritdoc />
        public int CurrentColumn
        {
            get => _currentColumn;
            set
            {
                // Clamp column to the actual length of the current line
                var lineLength = GetLineLength(_currentLine);
                var clampedValue = Math.Clamp(value, 0, lineLength);
                if (SetProperty(ref _currentColumn, clampedValue))
                {
                    UpdateOffsetFromLineColumn();
                }
            }
        }

        /// <inheritdoc />
        public int SelectionStart
        {
            get => _selectionStart;
            set
            {
                if (SetProperty(ref _selectionStart, Math.Clamp(value, 0, _text.Length)))
                {
                    OnPropertyChanged(nameof(SelectedText));
                    OnPropertyChanged(nameof(HasSelection));
                }
            }
        }

        /// <inheritdoc />
        public int SelectionLength
        {
            get => _selectionLength;
            set
            {
                if (SetProperty(ref _selectionLength, Math.Max(0, value)))
                {
                    OnPropertyChanged(nameof(SelectedText));
                    OnPropertyChanged(nameof(HasSelection));
                }
            }
        }

        /// <inheritdoc />
        public string SelectedText
        {
            get
            {
                if (_selectionLength <= 0)
                    return string.Empty;
                return GetText(_selectionStart, _selectionLength);
            }
        }

        /// <inheritdoc />
        public bool HasSelection => _selectionLength > 0;

        /// <inheritdoc />
        public void Select(int start, int length)
        {
            SelectionStart = start;
            SelectionLength = length;
        }

        /// <inheritdoc />
        public void ClearSelection()
        {
            SelectionLength = 0;
        }

        /// <inheritdoc />
        public int LineCount => CountLines();

        /// <inheritdoc />
        public event EventHandler<DocumentChangeEventArgs>? TextChanged;

        /// <inheritdoc />
        public event EventHandler? CaretPositionChanged;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Creates a new document with the specified file path.
        /// </summary>
        public Document(string? filePath = null, string? initialText = null)
        {
            _filePath = filePath;
            _text = initialText ?? string.Empty;
            _isModified = false;
            
            if (!string.IsNullOrEmpty(filePath))
            {
                _title = Path.GetFileName(filePath);
            }
            else
            {
                _title = "Untitled";
            }
        }

        /// <inheritdoc />
        public void MarkAsSaved()
        {
            IsModified = false;
            UpdateTitle();
        }

        /// <inheritdoc />
        public void MarkAsModified()
        {
            if (!_isUndoing)
            {
                IsModified = true;
                UpdateTitle();
            }
        }

        /// <inheritdoc />
        public void Insert(int offset, string text)
        {
            if (string.IsNullOrEmpty(text))
                return;

            offset = Math.Clamp(offset, 0, _text.Length);
            
            RecordChange(new DocumentChange
            {
                Offset = offset,
                RemovedLength = 0,
                InsertedText = text,
                RemovedText = null
            });

            _text = _text.Insert(offset, text);
            OnPropertyChanged(nameof(Text));
            MarkAsModified();
            OnTextChanged(new DocumentChangeEventArgs(offset, 0, text.Length, null, text));

            if (_caretOffset >= offset)
            {
                CaretOffset += text.Length;
            }
        }

        /// <inheritdoc />
        public void Remove(int offset, int length)
        {
            if (length <= 0 || offset >= _text.Length)
                return;

            offset = Math.Clamp(offset, 0, _text.Length);
            length = Math.Min(length, _text.Length - offset);

            var removedText = _text.Substring(offset, length);

            RecordChange(new DocumentChange
            {
                Offset = offset,
                RemovedLength = length,
                InsertedText = null,
                RemovedText = removedText
            });

            _text = _text.Remove(offset, length);
            OnPropertyChanged(nameof(Text));
            MarkAsModified();
            OnTextChanged(new DocumentChangeEventArgs(offset, length, 0, removedText, null));

            if (_caretOffset > offset)
            {
                CaretOffset = Math.Max(offset, _caretOffset - length);
            }
        }

        /// <inheritdoc />
        public void Replace(int offset, int length, string text)
        {
            offset = Math.Clamp(offset, 0, _text.Length);
            length = Math.Min(length, _text.Length - offset);

            var removedText = length > 0 ? _text.Substring(offset, length) : null;

            RecordChange(new DocumentChange
            {
                Offset = offset,
                RemovedLength = length,
                InsertedText = text,
                RemovedText = removedText
            });

            _text = _text.Remove(offset, length).Insert(offset, text);
            OnPropertyChanged(nameof(Text));
            MarkAsModified();
            OnTextChanged(new DocumentChangeEventArgs(offset, length, text.Length, removedText, text));

            if (_caretOffset > offset + length)
            {
                CaretOffset = offset + text.Length + (_caretOffset - offset - length);
            }
            else if (_caretOffset > offset)
            {
                CaretOffset = offset + text.Length;
            }
        }

        /// <inheritdoc />
        public string GetText(int offset, int length)
        {
            offset = Math.Clamp(offset, 0, _text.Length);
            length = Math.Min(length, _text.Length - offset);
            return _text.Substring(offset, length);
        }

        /// <inheritdoc />
        public int GetLineLength(int lineIndex)
        {
            return GetLineText(lineIndex).Length;
        }

        /// <inheritdoc />
        public string GetLineText(int lineIndex)
        {
            var lines = _text.Split('\n');
            if (lineIndex < 0 || lineIndex >= lines.Length)
                return string.Empty;

            var line = lines[lineIndex];
            // Remove trailing \r if present
            if (line.EndsWith("\r"))
                line = line[..^1];

            return line;
        }

        /// <inheritdoc />
        public int GetLineOffset(int lineIndex)
        {
            var lines = _text.Split('\n');
            var offset = 0;
            for (int i = 0; i < lineIndex && i < lines.Length; i++)
            {
                offset += lines[i].Length + 1; // +1 for \n
            }
            return offset;
        }

        /// <inheritdoc />
        public int OffsetToLine(int offset)
        {
            offset = Math.Clamp(offset, 0, _text.Length);
            var line = 0;
            for (int i = 0; i < offset && i < _text.Length; i++)
            {
                if (_text[i] == '\n')
                    line++;
            }
            return line;
        }

        /// <inheritdoc />
        public int OffsetToColumn(int offset)
        {
            offset = Math.Clamp(offset, 0, _text.Length);
            var lineStart = offset;
            while (lineStart > 0 && _text[lineStart - 1] != '\n')
            {
                lineStart--;
            }
            return offset - lineStart;
        }

        /// <inheritdoc />
        public int LineColumnToOffset(int line, int column)
        {
            var offset = GetLineOffset(line);
            var lineLength = GetLineLength(line);
            return offset + Math.Min(column, lineLength);
        }

        /// <summary>
        /// Begins an undo group for batching multiple changes.
        /// </summary>
        public void BeginUndoGroup()
        {
            _undoGroupDepth++;
            if (_undoGroupDepth == 1)
            {
                _currentUndoGroup = new List<DocumentChange>();
            }
        }

        /// <summary>
        /// Ends the current undo group.
        /// </summary>
        public void EndUndoGroup()
        {
            if (_undoGroupDepth <= 0)
                return;

            _undoGroupDepth--;
            if (_undoGroupDepth == 0 && _currentUndoGroup?.Count > 0)
            {
                _undoStack.Add(new DocumentChangeGroup(_currentUndoGroup));
                _redoStack.Clear();
                _currentUndoGroup = null;
            }
        }

        /// <summary>
        /// Undoes the last change.
        /// </summary>
        public void Undo()
        {
            if (_undoStack.Count == 0)
                return;

            var change = _undoStack[^1];
            _undoStack.RemoveAt(_undoStack.Count - 1);

            _isUndoing = true;
            try
            {
                change.Undo(this);
                _redoStack.Add(change);
            }
            finally
            {
                _isUndoing = false;
            }
        }

        /// <summary>
        /// Redoes the last undone change.
        /// </summary>
        public void Redo()
        {
            if (_redoStack.Count == 0)
                return;

            var change = _redoStack[^1];
            _redoStack.RemoveAt(_redoStack.Count - 1);

            _isUndoing = true;
            try
            {
                change.Redo(this);
                _undoStack.Add(change);
            }
            finally
            {
                _isUndoing = false;
            }
        }

        /// <summary>
        /// Gets a value indicating whether an undo operation is available.
        /// </summary>
        public bool CanUndo => _undoStack.Count > 0;

        /// <summary>
        /// Gets a value indicating whether a redo operation is available.
        /// </summary>
        public bool CanRedo => _redoStack.Count > 0;

        /// <inheritdoc />
        public void Dispose()
        {
            _undoStack.Clear();
            _redoStack.Clear();
            _currentUndoGroup?.Clear();
        }

        private void RecordChange(DocumentChange change)
        {
            if (_isUndoing)
                return;

            if (_undoGroupDepth > 0 && _currentUndoGroup != null)
            {
                _currentUndoGroup.Add(change);
            }
            else
            {
                _undoStack.Add(change);
                _redoStack.Clear();
            }
        }

        private void UpdateLineColumnFromOffset()
        {
            _currentLine = OffsetToLine(_caretOffset);
            _currentColumn = OffsetToColumn(_caretOffset);
            OnPropertyChanged(nameof(CurrentLine));
            OnPropertyChanged(nameof(CurrentColumn));
        }

        private void UpdateOffsetFromLineColumn()
        {
            _caretOffset = LineColumnToOffset(_currentLine, _currentColumn);
            OnPropertyChanged(nameof(CaretOffset));
            CaretPositionChanged?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateTitle()
        {
            // Get the base name without any existing prefix
            string baseName;
            if (IsNew)
            {
                baseName = _title.TrimStart('*');
            }
            else
            {
                baseName = FileName.TrimStart('*');
            }
            
            var prefix = _isModified ? "*" : "";
            Title = $"{prefix}{baseName}";
        }

        private int CountLines()
        {
            if (string.IsNullOrEmpty(_text))
                return 1;

            var count = 1;
            foreach (var c in _text)
            {
                if (c == '\n')
                    count++;
            }
            return count;
        }

        protected virtual void OnTextChanged(DocumentChangeEventArgs e)
        {
            TextChanged?.Invoke(this, e);
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        /// <summary>
        /// Represents a single document change for undo/redo.
        /// </summary>
        private class DocumentChange
        {
            public int Offset { get; set; }
            public int RemovedLength { get; set; }
            public string? InsertedText { get; set; }
            public string? RemovedText { get; set; }

            public virtual void Undo(Document document)
            {
                // Remove inserted text
                if (!string.IsNullOrEmpty(InsertedText))
                {
                    document._text = document._text.Remove(Offset, InsertedText.Length);
                }
                
                // Restore removed text
                if (!string.IsNullOrEmpty(RemovedText))
                {
                    document._text = document._text.Insert(Offset, RemovedText);
                }
                
                document.OnPropertyChanged(nameof(Text));
                document.MarkAsModified();
            }

            public virtual void Redo(Document document)
            {
                // Remove text that was replaced
                if (RemovedLength > 0)
                {
                    document._text = document._text.Remove(Offset, RemovedLength);
                }
                
                // Insert new text
                if (!string.IsNullOrEmpty(InsertedText))
                {
                    document._text = document._text.Insert(Offset, InsertedText);
                }
                
                document.OnPropertyChanged(nameof(Text));
                document.MarkAsModified();
            }
        }

        /// <summary>
        /// Represents a group of document changes.
        /// </summary>
        private class DocumentChangeGroup : DocumentChange
        {
            private readonly List<DocumentChange> _changes;

            public DocumentChangeGroup(List<DocumentChange> changes)
            {
                _changes = new List<DocumentChange>(changes);
            }

            public override void Undo(Document document)
            {
                for (int i = _changes.Count - 1; i >= 0; i--)
                {
                    _changes[i].Undo(document);
                }
            }

            public override void Redo(Document document)
            {
                foreach (var change in _changes)
                {
                    change.Redo(document);
                }
            }
        }
    }
}
