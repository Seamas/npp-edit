using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// Manages open documents in the editor.
    /// </summary>
    public class DocumentManager : INotifyPropertyChanged, IDisposable
    {
        private readonly ObservableCollection<IDocument> _documents = new();
        private IDocument? _activeDocument;
        private readonly ISyntaxHighlighterRegistry? _highlighterRegistry;
        private int _untitledCount = 1;

        /// <summary>
        /// Gets the collection of open documents.
        /// </summary>
        public ReadOnlyObservableCollection<IDocument> Documents { get; }

        /// <summary>
        /// Gets or sets the currently active document.
        /// </summary>
        public IDocument? ActiveDocument
        {
            get => _activeDocument;
            set
            {
                if (SetProperty(ref _activeDocument, value))
                {
                    ActiveDocumentChanged?.Invoke(this, value);
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether there are any modified documents.
        /// </summary>
        public bool HasModifiedDocuments => _documents.Any(d => d.IsModified);

        /// <summary>
        /// Event raised when the active document changes.
        /// </summary>
        public event EventHandler<IDocument?>? ActiveDocumentChanged;

        /// <summary>
        /// Event raised when a document is opened.
        /// </summary>
        public event EventHandler<IDocument>? DocumentOpened;

        /// <summary>
        /// Event raised when a document is closed.
        /// </summary>
        public event EventHandler<IDocument>? DocumentClosed;

        /// <summary>
        /// Event raised when a document is saved.
        /// </summary>
        public event EventHandler<IDocument>? DocumentSaved;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Creates a new document manager.
        /// </summary>
        public DocumentManager(ISyntaxHighlighterRegistry? highlighterRegistry = null)
        {
            _highlighterRegistry = highlighterRegistry;
            Documents = new ReadOnlyObservableCollection<IDocument>(_documents);
        }

        /// <summary>
        /// Creates a new untitled document.
        /// </summary>
        public IDocument NewDocument()
        {
            var document = new Document
            {
                Title = $"Untitled {_untitledCount++}"
            };

            AddDocument(document);
            return document;
        }

        /// <summary>
        /// Opens a document from the specified file path.
        /// </summary>
        public async Task<IDocument?> OpenDocumentAsync(string filePath)
        {
            if (!File.Exists(filePath))
                return null;

            // Check if already open
            var existing = _documents.FirstOrDefault(d => 
                string.Equals(d.FilePath, filePath, StringComparison.OrdinalIgnoreCase));
            
            if (existing != null)
            {
                ActiveDocument = existing;
                return existing;
            }

            // Detect encoding and read file
            var encoding = await DetectEncodingAsync(filePath);
            var text = await File.ReadAllTextAsync(filePath, encoding);

            var document = new Document(filePath, text)
            {
                Encoding = encoding,
                Language = DetectLanguage(filePath)
            };

            AddDocument(document);
            return document;
        }

        /// <summary>
        /// Saves the specified document.
        /// </summary>
        public async Task<bool> SaveDocumentAsync(IDocument document)
        {
            if (document.IsNew)
                return false;

            return await SaveDocumentAsAsync(document, document.FilePath!);
        }

        /// <summary>
        /// Saves the specified document to a new location.
        /// </summary>
        public async Task<bool> SaveDocumentAsAsync(IDocument document, string filePath)
        {
            try
            {
                var directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                await File.WriteAllTextAsync(filePath, document.Text, document.Encoding);
                
                var oldPath = document.FilePath;
                document.FilePath = filePath;
                document.MarkAsSaved();

                // Update language if extension changed
                if (!string.Equals(Path.GetExtension(oldPath), Path.GetExtension(filePath), StringComparison.OrdinalIgnoreCase)
                    && document is Document doc)
                {
                    doc.Language = DetectLanguage(filePath);
                }

                DocumentSaved?.Invoke(this, document);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Closes the specified document.
        /// </summary>
        public bool CloseDocument(IDocument document)
        {
            if (!_documents.Contains(document))
                return false;

            _documents.Remove(document);
            document.Dispose();

            if (ActiveDocument == document)
            {
                ActiveDocument = _documents.FirstOrDefault();
            }

            DocumentClosed?.Invoke(this, document);
            return true;
        }

        /// <summary>
        /// Closes all documents.
        /// </summary>
        public void CloseAllDocuments()
        {
            var docs = _documents.ToList();
            foreach (var doc in docs)
            {
                CloseDocument(doc);
            }
        }

        /// <summary>
        /// Activates the document at the specified index.
        /// </summary>
        public void ActivateDocumentAt(int index)
        {
            if (index >= 0 && index < _documents.Count)
            {
                ActiveDocument = _documents[index];
            }
        }

        /// <summary>
        /// Gets the index of the specified document.
        /// </summary>
        public int GetDocumentIndex(IDocument document)
        {
            return _documents.IndexOf(document);
        }

        /// <summary>
        /// Moves a document to a new index.
        /// </summary>
        public void MoveDocument(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || fromIndex >= _documents.Count ||
                toIndex < 0 || toIndex >= _documents.Count)
                return;

            var document = _documents[fromIndex];
            _documents.RemoveAt(fromIndex);
            _documents.Insert(toIndex, document);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            var docs = _documents.ToList();
            foreach (var doc in docs)
            {
                doc.Dispose();
            }
            _documents.Clear();
        }

        private void AddDocument(IDocument document)
        {
            _documents.Add(document);
            ActiveDocument = document;
            DocumentOpened?.Invoke(this, document);
        }

        private ILanguageDefinition? DetectLanguage(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            return _highlighterRegistry?.GetAllLanguages()
                .FirstOrDefault(l => l.SupportsExtension(extension));
        }

        private static async Task<Encoding> DetectEncodingAsync(string filePath)
        {
            // Read BOM if present
            await using var stream = File.OpenRead(filePath);
            var bom = new byte[4];
            var read = await stream.ReadAsync(bom.AsMemory(0, 4));

            if (read >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF)
                return Encoding.UTF8;
            if (read >= 2 && bom[0] == 0xFE && bom[1] == 0xFF)
                return Encoding.BigEndianUnicode;
            if (read >= 2 && bom[0] == 0xFF && bom[1] == 0xFE)
                return Encoding.Unicode;
            if (read >= 4 && bom[0] == 0x00 && bom[1] == 0x00 && bom[2] == 0xFE && bom[3] == 0xFF)
                return Encoding.UTF32;

            // Default to UTF-8 without BOM
            return new UTF8Encoding(false);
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
    }
}
