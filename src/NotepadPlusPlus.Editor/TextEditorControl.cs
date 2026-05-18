using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;
using NotepadPlusPlus.Core;
using NotepadPlusPlus.Themes;

namespace NotepadPlusPlus.Editor
{
    /// <summary>
    /// A text editor control with syntax highlighting support.
    /// </summary>
    public class TextEditorControl : Control
    {
        private IDocument? _document;
        private ITheme? _theme;
        private ISyntaxHighlighter? _highlighter;
        private readonly List<HighlightToken> _tokens = new();
        private readonly DispatcherTimer _caretBlinkTimer;
        private bool _caretVisible = true;
        private int _scrollOffsetY;
        private int _scrollOffsetX;
        private int _lineHeight = 20;
        private int _charWidth = 8;
        private bool _showLineNumbers = true;
        private int _lineNumberWidth = 50;
        private Typeface _typeface;
        
        // Selection fields
        private bool _isSelecting;
        private int _selectionAnchor;
        private IClipboard? _clipboard;

        public static readonly StyledProperty<IDocument?> DocumentProperty =
            AvaloniaProperty.Register<TextEditorControl, IDocument?>(nameof(Document));

        public static readonly StyledProperty<ITheme?> ThemeProperty =
            AvaloniaProperty.Register<TextEditorControl, ITheme?>(nameof(Theme));

        public static readonly StyledProperty<bool> ShowLineNumbersProperty =
            AvaloniaProperty.Register<TextEditorControl, bool>(nameof(ShowLineNumbers), true);

        public static readonly StyledProperty<double> FontSizeProperty =
            AvaloniaProperty.Register<TextEditorControl, double>(nameof(FontSize), 14);

        public IDocument? Document
        {
            get => GetValue(DocumentProperty);
            set => SetValue(DocumentProperty, value);
        }

        public ITheme? Theme
        {
            get => GetValue(ThemeProperty);
            set => SetValue(ThemeProperty, value);
        }

        public bool ShowLineNumbers
        {
            get => GetValue(ShowLineNumbersProperty);
            set => SetValue(ShowLineNumbersProperty, value);
        }

        public new double FontSize
        {
            get => GetValue(FontSizeProperty);
            set => SetValue(FontSizeProperty, value);
        }

        public int ScrollOffsetY
        {
            get => _scrollOffsetY;
            set
            {
                _scrollOffsetY = Math.Max(0, value);
                InvalidateVisual();
            }
        }

        public int ScrollOffsetX
        {
            get => _scrollOffsetX;
            set
            {
                _scrollOffsetX = Math.Max(0, value);
                InvalidateVisual();
            }
        }

        public TextEditorControl()
        {
            _typeface = new Typeface("Consolas, Monaco, monospace");
            Focusable = true;
            
            _caretBlinkTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _caretBlinkTimer.Tick += (s, e) =>
            {
                _caretVisible = !_caretVisible;
                InvalidateVisual();
            };
            _caretBlinkTimer.Start();

            DocumentProperty.Changed.AddClassHandler<TextEditorControl>((x, e) => x.OnDocumentChanged(e));
            ThemeProperty.Changed.AddClassHandler<TextEditorControl>((x, e) => x.OnThemeChanged(e));
            ShowLineNumbersProperty.Changed.AddClassHandler<TextEditorControl>((x, e) => x.InvalidateVisual());
            FontSizeProperty.Changed.AddClassHandler<TextEditorControl>((x, e) => x.OnFontSizeChanged(e));
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Focus();
            
            // Get clipboard from top-level
            if (VisualRoot is TopLevel topLevel)
            {
                _clipboard = topLevel.Clipboard;
            }
            
            // Ensure clipboard is not null by trying to get it on demand
            _clipboard ??= TopLevel.GetTopLevel(this)?.Clipboard;
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            _caretBlinkTimer.Stop();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (Document == null)
                return;

            var modifiers = e.KeyModifiers;
            var isCtrl = modifiers.HasFlag(KeyModifiers.Control);
            var isShift = modifiers.HasFlag(KeyModifiers.Shift);

            // Handle clipboard operations (Ctrl+C, Ctrl+X, Ctrl+V)
            if (isCtrl)
            {
                switch (e.Key)
                {
                    case Key.C:
                        Copy();
                        e.Handled = true;
                        break;
                    case Key.X:
                        Cut();
                        e.Handled = true;
                        break;
                    case Key.V:
                        Paste();
                        e.Handled = true;
                        break;
                    case Key.A:
                        SelectAll();
                        e.Handled = true;
                        break;
                    case Key.Z:
                        Undo();
                        e.Handled = true;
                        break;
                    case Key.Y:
                        Redo();
                        e.Handled = true;
                        break;
                }

                if (e.Handled)
                {
                    InvalidateVisual();
                    return;
                }
            }

            // Handle selection with Shift
            switch (e.Key)
            {
                case Key.Left:
                    if (isShift)
                    {
                        ExtendSelection(-1);
                    }
                    else
                    {
                        ClearSelection();
                        Document.CaretOffset = Math.Max(0, Document.CaretOffset - 1);
                    }
                    e.Handled = true;
                    break;
                case Key.Right:
                    if (isShift)
                    {
                        ExtendSelection(1);
                    }
                    else
                    {
                        ClearSelection();
                        Document.CaretOffset = Math.Min(Document.Text.Length, Document.CaretOffset + 1);
                    }
                    e.Handled = true;
                    break;
                case Key.Up:
                    if (isShift)
                    {
                        ExtendSelectionLine(-1);
                    }
                    else
                    {
                        ClearSelection();
                        if (Document.CurrentLine > 0)
                        {
                            Document.CurrentLine--;
                        }
                    }
                    e.Handled = true;
                    break;
                case Key.Down:
                    if (isShift)
                    {
                        ExtendSelectionLine(1);
                    }
                    else
                    {
                        ClearSelection();
                        Document.CurrentLine++;
                    }
                    e.Handled = true;
                    break;
                case Key.Home:
                    if (isShift)
                    {
                        ExtendSelectionToStartOfLine();
                    }
                    else
                    {
                        ClearSelection();
                        Document.CurrentColumn = 0;
                    }
                    e.Handled = true;
                    break;
                case Key.End:
                    if (isShift)
                    {
                        ExtendSelectionToEndOfLine();
                    }
                    else
                    {
                        ClearSelection();
                        var currentLineLength = Document.GetLineLength(Document.CurrentLine);
                        Document.CurrentColumn = currentLineLength;
                    }
                    e.Handled = true;
                    break;
                case Key.PageUp:
                    if (isShift)
                    {
                        ExtendSelectionPage(-20);
                    }
                    else
                    {
                        ClearSelection();
                        Document.CurrentLine = Math.Max(0, Document.CurrentLine - 20);
                    }
                    e.Handled = true;
                    break;
                case Key.PageDown:
                    if (isShift)
                    {
                        ExtendSelectionPage(20);
                    }
                    else
                    {
                        ClearSelection();
                        Document.CurrentLine += 20;
                    }
                    e.Handled = true;
                    break;
                case Key.Back:
                    if (Document.HasSelection)
                    {
                        DeleteSelection();
                    }
                    else if (Document.CaretOffset > 0)
                    {
                        Document.Remove(Document.CaretOffset - 1, 1);
                    }
                    e.Handled = true;
                    break;
                case Key.Delete:
                    if (Document.HasSelection)
                    {
                        DeleteSelection();
                    }
                    else if (Document.CaretOffset < Document.Text.Length)
                    {
                        Document.Remove(Document.CaretOffset, 1);
                    }
                    e.Handled = true;
                    break;
                case Key.Enter:
                    if (Document.HasSelection)
                    {
                        DeleteSelection();
                    }
                    Document.Insert(Document.CaretOffset, Environment.NewLine);
                    e.Handled = true;
                    break;
                case Key.Tab:
                    if (Document.HasSelection)
                    {
                        DeleteSelection();
                    }
                    Document.Insert(Document.CaretOffset, "    ");
                    e.Handled = true;
                    break;
            }

            if (e.Handled)
            {
                EnsureCaretVisible();
                InvalidateVisual();
            }
        }

        #region Selection Methods

        private void ClearSelection()
        {
            if (Document != null)
            {
                Document.ClearSelection();
                _selectionAnchor = Document.CaretOffset;
            }
        }

        private void ExtendSelection(int charCount)
        {
            if (Document == null)
                return;

            if (!Document.HasSelection)
            {
                _selectionAnchor = Document.CaretOffset;
            }

            var newOffset = Math.Clamp(Document.CaretOffset + charCount, 0, Document.Text.Length);
            Document.CaretOffset = newOffset;

            var start = Math.Min(_selectionAnchor, newOffset);
            var length = Math.Abs(newOffset - _selectionAnchor);
            Document.Select(start, length);
        }

        private void ExtendSelectionLine(int lineDelta)
        {
            if (Document == null)
                return;

            if (!Document.HasSelection)
            {
                _selectionAnchor = Document.CaretOffset;
            }

            var newLine = Math.Clamp(Document.CurrentLine + lineDelta, 0, Document.LineCount - 1);
            Document.CurrentLine = newLine;

            var start = Math.Min(_selectionAnchor, Document.CaretOffset);
            var length = Math.Abs(Document.CaretOffset - _selectionAnchor);
            Document.Select(start, length);
        }

        private void ExtendSelectionToStartOfLine()
        {
            if (Document == null)
                return;

            if (!Document.HasSelection)
            {
                _selectionAnchor = Document.CaretOffset;
            }

            Document.CurrentColumn = 0;

            var start = Math.Min(_selectionAnchor, Document.CaretOffset);
            var length = Math.Abs(Document.CaretOffset - _selectionAnchor);
            Document.Select(start, length);
        }

        private void ExtendSelectionToEndOfLine()
        {
            if (Document == null)
                return;

            if (!Document.HasSelection)
            {
                _selectionAnchor = Document.CaretOffset;
            }

            var lineLength = Document.GetLineLength(Document.CurrentLine);
            Document.CurrentColumn = lineLength;

            var start = Math.Min(_selectionAnchor, Document.CaretOffset);
            var length = Math.Abs(Document.CaretOffset - _selectionAnchor);
            Document.Select(start, length);
        }

        private void ExtendSelectionPage(int lineDelta)
        {
            if (Document == null)
                return;

            if (!Document.HasSelection)
            {
                _selectionAnchor = Document.CaretOffset;
            }

            var newLine = Math.Clamp(Document.CurrentLine + lineDelta, 0, Document.LineCount - 1);
            Document.CurrentLine = newLine;

            var start = Math.Min(_selectionAnchor, Document.CaretOffset);
            var length = Math.Abs(Document.CaretOffset - _selectionAnchor);
            Document.Select(start, length);
        }

        public void DeleteSelection()
        {
            if (Document?.HasSelection == true)
            {
                Document.Remove(Document.SelectionStart, Document.SelectionLength);
                Document.ClearSelection();
                _selectionAnchor = Document.CaretOffset;
            }
        }

        public void SelectAll()
        {
            if (Document != null)
            {
                Document.Select(0, Document.Text.Length);
                _selectionAnchor = 0;
                InvalidateVisual();
            }
        }

        #endregion

        #region Clipboard Operations

        public async void Copy()
        {
            if (Document?.HasSelection == true && _clipboard != null)
            {
                var text = Document.SelectedText;
                await _clipboard.SetTextAsync(text);
            }
        }

        public async void Cut()
        {
            if (Document?.HasSelection == true && _clipboard != null)
            {
                var text = Document.SelectedText;
                await _clipboard.SetTextAsync(text);
                DeleteSelection();
                InvalidateVisual();
            }
        }

        public async void Paste()
        {
            if (Document == null || _clipboard == null)
                return;

            var text = await _clipboard.GetTextAsync();
            if (!string.IsNullOrEmpty(text))
            {
                if (Document.HasSelection)
                {
                    DeleteSelection();
                }
                Document.Insert(Document.CaretOffset, text);
                EnsureCaretVisible();
                InvalidateVisual();
            }
        }

        #endregion

        #region Undo/Redo

        private void Undo()
        {
            if (Document is Document doc && doc.CanUndo)
            {
                doc.Undo();
                InvalidateVisual();
            }
        }

        private void Redo()
        {
            if (Document is Document doc && doc.CanRedo)
            {
                doc.Redo();
                InvalidateVisual();
            }
        }

        #endregion

        protected override void OnTextInput(TextInputEventArgs e)
        {
            base.OnTextInput(e);

            if (Document == null || string.IsNullOrEmpty(e.Text))
                return;

            // Filter out control characters
            var text = e.Text;
            if (text.Length == 1 && char.IsControl(text[0]) && text[0] != '\t' && text[0] != '\r' && text[0] != '\n')
                return;

            // If there's a selection, delete it first
            if (Document.HasSelection)
            {
                DeleteSelection();
            }

            Document.Insert(Document.CaretOffset, text);
            ClearSelection();
            
            EnsureCaretVisible();
            InvalidateVisual();
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            Focus();

            if (Document == null)
                return;

            var point = e.GetPosition(this);
            var textX = point.X - (_showLineNumbers ? _lineNumberWidth : 0) - 5 + _scrollOffsetX;
            var textY = point.Y - 5 + _scrollOffsetY;

            var line = (int)(textY / _lineHeight);

            // Set line first (clamped to valid range)
            Document.CurrentLine = Math.Max(0, Math.Min(line, Document.LineCount - 1));
            
            // Convert X position to column using actual text measurement
            var lineText = Document.GetLineText(Document.CurrentLine);
            var column = XToColumn(lineText, textX);
            
            // Column will be automatically clamped to line length by the setter
            Document.CurrentColumn = column;

            // Handle selection
            var properties = e.GetCurrentPoint(this).Properties;
            if (properties.IsLeftButtonPressed)
            {
                if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                {
                    // Extend selection from anchor to current position
                    if (!Document.HasSelection)
                    {
                        _selectionAnchor = Document.CaretOffset;
                    }
                    var start = Math.Min(_selectionAnchor, Document.CaretOffset);
                    var length = Math.Abs(Document.CaretOffset - _selectionAnchor);
                    Document.Select(start, length);
                }
                else
                {
                    // Start new selection
                    ClearSelection();
                    _selectionAnchor = Document.CaretOffset;
                    _isSelecting = true;
                }
            }

            InvalidateVisual();
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            if (Document == null || !_isSelecting)
                return;

            var point = e.GetPosition(this);
            var textX = point.X - (_showLineNumbers ? _lineNumberWidth : 0) - 5 + _scrollOffsetX;
            var textY = point.Y - 5 + _scrollOffsetY;

            var line = (int)(textY / _lineHeight);

            // Set line first (clamped to valid range)
            Document.CurrentLine = Math.Max(0, Math.Min(line, Document.LineCount - 1));
            
            // Convert X position to column using actual text measurement
            var lineText = Document.GetLineText(Document.CurrentLine);
            var column = XToColumn(lineText, textX);
            
            // Column will be automatically clamped to line length by the setter
            Document.CurrentColumn = column;

            // Update selection
            var start = Math.Min(_selectionAnchor, Document.CaretOffset);
            var length = Math.Abs(Document.CaretOffset - _selectionAnchor);
            Document.Select(start, length);

            InvalidateVisual();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            _isSelecting = false;
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);

            if (e.Delta.Y != 0)
            {
                ScrollOffsetY = Math.Max(0, _scrollOffsetY - (int)(e.Delta.Y * 3) * _lineHeight);
            }
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);

            IBrush backgroundBrush = Theme?.Background != null 
                ? new SolidColorBrush(ConvertColor(Theme.Background)) 
                : Brushes.White;
            
            context.FillRectangle(backgroundBrush, new Rect(Bounds.Size));

            if (Document == null)
                return;

            UpdateTokens();

            var textOffsetX = (_showLineNumbers ? _lineNumberWidth : 0) + 5 - _scrollOffsetX;
            var textOffsetY = 5 - _scrollOffsetY;

            // Draw line numbers
            if (_showLineNumbers)
            {
                DrawLineNumbers(context);
            }

            // Draw current line highlight
            if (Theme?.CurrentLineBackground != null)
            {
                var currentLineY = textOffsetY + Document.CurrentLine * _lineHeight;
                var highlightBrush = new SolidColorBrush(ConvertColor(Theme.CurrentLineBackground));
                context.FillRectangle(highlightBrush, 
                    new Rect(_showLineNumbers ? _lineNumberWidth : 0, currentLineY, Bounds.Width, _lineHeight));
            }

            // Draw text with highlighting
            DrawHighlightedText(context, textOffsetX, textOffsetY);

            // Draw caret
            if (_caretVisible && IsFocused)
            {
                DrawCaret(context, textOffsetX, textOffsetY);
            }
        }

        private void DrawLineNumbers(DrawingContext context)
        {
            if (Theme?.LineNumberBackground != null)
            {
                var bgBrush = new SolidColorBrush(ConvertColor(Theme.LineNumberBackground));
                context.FillRectangle(bgBrush, new Rect(0, 0, _lineNumberWidth, Bounds.Height));
            }

            if (Theme?.LineNumberForeground != null)
            {
                var fgBrush = new SolidColorBrush(ConvertColor(Theme.LineNumberForeground));
                var typeface = new Typeface(_typeface.FontFamily, FontStyle.Normal, FontWeight.Normal);
                
                var startLine = _scrollOffsetY / _lineHeight;
                var endLine = Math.Min(startLine + (int)(Bounds.Height / _lineHeight) + 1, Document?.LineCount ?? 0);

                for (int i = startLine; i < endLine; i++)
                {
                    var y = 5 + i * _lineHeight - _scrollOffsetY;
                    var text = new FormattedText(
                        (i + 1).ToString(),
                        System.Globalization.CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight,
                        typeface,
                        FontSize,
                        fgBrush);
                    
                    context.DrawText(text, new Point(_lineNumberWidth - text.Width - 5, y));
                }
            }
        }

        private void DrawHighlightedText(DrawingContext context, double offsetX, double offsetY)
        {
            if (Document == null)
                return;

            IBrush defaultBrush = Theme?.Foreground != null 
                ? new SolidColorBrush(ConvertColor(Theme.Foreground)) 
                : Brushes.Black;

            // Selection background brush
            IBrush selectionBrush = Theme?.SelectionBackground != null
                ? new SolidColorBrush(ConvertColor(Theme.SelectionBackground))
                : new SolidColorBrush(Colors.Blue);

            var startLine = Math.Max(0, _scrollOffsetY / _lineHeight);
            var endLine = Math.Min(startLine + (int)(Bounds.Height / _lineHeight) + 2, Document.LineCount);

            for (int lineIndex = startLine; lineIndex < endLine; lineIndex++)
            {
                var lineText = Document.GetLineText(lineIndex);
                var lineOffset = Document.GetLineOffset(lineIndex);
                var y = offsetY + lineIndex * _lineHeight;

                if (y < -_lineHeight || y > Bounds.Height)
                    continue;

                // Calculate selection range for this line
                int selectionStartInLine = -1;
                int selectionEndInLine = -1;
                if (Document.HasSelection)
                {
                    var selStart = Document.SelectionStart;
                    var selEnd = Document.SelectionStart + Document.SelectionLength;
                    var lineStart = lineOffset;
                    var lineEnd = lineOffset + lineText.Length;

                    if (selStart < lineEnd && selEnd > lineStart)
                    {
                        selectionStartInLine = Math.Max(0, selStart - lineStart);
                        selectionEndInLine = Math.Min(lineText.Length, selEnd - lineStart);
                    }
                }

                // Get tokens for this line
                var lineTokens = _tokens
                    .Where(t => t.StartOffset >= lineOffset && t.StartOffset < lineOffset + lineText.Length)
                    .OrderBy(t => t.StartOffset)
                    .ToList();

                if (lineTokens.Count == 0)
                {
                    // Draw selection background if needed
                    if (selectionStartInLine >= 0)
                    {
                        var textBeforeSel = lineText.Substring(0, selectionStartInLine);
                        var selText = lineText.Substring(selectionStartInLine, selectionEndInLine - selectionStartInLine);
                        var x = offsetX + MeasureTextWidth(textBeforeSel);
                        var width = MeasureTextWidth(selText);
                        context.FillRectangle(selectionBrush, new Rect(x, y, width, _lineHeight));
                    }

                    // Draw plain text
                    var text = CreateFormattedText(lineText, defaultBrush);
                    context.DrawText(text, new Point(offsetX, y));
                }
                else
                {
                    // Draw highlighted text with proper text measurement
                    var currentOffset = lineOffset;
                    double currentX = offsetX;
                    
                    foreach (var token in lineTokens)
                    {
                        // Draw text before token
                        if (token.StartOffset > currentOffset)
                        {
                            var beforeText = lineText.Substring(currentOffset - lineOffset, token.StartOffset - currentOffset);
                            
                            // Check if this text overlaps with selection
                            DrawTextWithSelection(context, beforeText, currentOffset - lineOffset, offsetX, y, 
                                selectionStartInLine, selectionEndInLine, defaultBrush, selectionBrush, lineText);
                            
                            currentX = offsetX + MeasureTextWidth(lineText.Substring(0, token.StartOffset - lineOffset));
                        }

                        // Draw token
                        var tokenText = lineText.Substring(token.StartOffset - lineOffset, Math.Min(token.Length, lineOffset + lineText.Length - token.StartOffset));
                        var brush = token.Foreground != null 
                            ? new SolidColorBrush(ConvertColor(token.Foreground)) 
                            : defaultBrush;
                        
                        DrawTextWithSelection(context, tokenText, token.StartOffset - lineOffset, offsetX, y,
                            selectionStartInLine, selectionEndInLine, brush, selectionBrush, lineText);

                        currentOffset = token.StartOffset + token.Length;
                        currentX = offsetX + MeasureTextWidth(lineText.Substring(0, currentOffset - lineOffset));
                    }

                    // Draw remaining text after last token
                    if (currentOffset < lineOffset + lineText.Length)
                    {
                        var remainingText = lineText.Substring(currentOffset - lineOffset);
                        DrawTextWithSelection(context, remainingText, currentOffset - lineOffset, offsetX, y,
                            selectionStartInLine, selectionEndInLine, defaultBrush, selectionBrush, lineText);
                    }
                }
            }
        }

        private void DrawTextWithSelection(DrawingContext context, string text, int textStartInLine, 
            double offsetX, double y, int selectionStartInLine, int selectionEndInLine, 
            IBrush textBrush, IBrush selectionBrush, string fullLineText)
        {
            if (string.IsNullOrEmpty(text))
                return;

            var textEndInLine = textStartInLine + text.Length;

            // Check if this text overlaps with selection
            if (selectionStartInLine >= 0 && textEndInLine > selectionStartInLine && textStartInLine < selectionEndInLine)
            {
                // Calculate parts: before selection, selection, after selection
                var beforeSelLength = Math.Max(0, selectionStartInLine - textStartInLine);
                var selStartInText = Math.Max(0, selectionStartInLine - textStartInLine);
                var selEndInText = Math.Min(text.Length, selectionEndInLine - textStartInLine);
                var selLength = Math.Max(0, selEndInText - selStartInText);

                double currentX = offsetX;

                // Draw text before selection
                if (beforeSelLength > 0)
                {
                    var beforeText = text.Substring(0, beforeSelLength);
                    var beforeFormatted = CreateFormattedText(beforeText, textBrush);
                    context.DrawText(beforeFormatted, new Point(currentX, y));
                    currentX += beforeFormatted.Width;
                }

                // Draw selection background and text
                if (selLength > 0)
                {
                    var selText = text.Substring(selStartInText, selLength);
                    var selFormatted = CreateFormattedText(selText, textBrush);
                    context.FillRectangle(selectionBrush, new Rect(currentX, y, selFormatted.Width, _lineHeight));
                    context.DrawText(selFormatted, new Point(currentX, y));
                    currentX += selFormatted.Width;
                }

                // Draw text after selection
                var afterSelStart = selEndInText;
                if (afterSelStart < text.Length)
                {
                    var afterText = text.Substring(afterSelStart);
                    var afterFormatted = CreateFormattedText(afterText, textBrush);
                    context.DrawText(afterFormatted, new Point(currentX, y));
                }
            }
            else
            {
                // No selection overlap, draw normally
                var formattedText = CreateFormattedText(text, textBrush);
                var textBeforeThis = fullLineText.Substring(0, textStartInLine);
                var x = offsetX + MeasureTextWidth(textBeforeThis);
                context.DrawText(formattedText, new Point(x, y));
            }
        }

        private void DrawCaret(DrawingContext context, double offsetX, double offsetY)
        {
            if (Document == null)
                return;

            IBrush caretBrush = Theme?.Caret != null 
                ? new SolidColorBrush(ConvertColor(Theme.Caret)) 
                : Brushes.Black;

            // Calculate actual X position by measuring text up to caret column
            var lineText = Document.GetLineText(Document.CurrentLine);
            var caretColumn = Math.Min(Document.CurrentColumn, lineText.Length);
            var textBeforeCaret = lineText.Substring(0, caretColumn);
            
            var x = offsetX + MeasureTextWidth(textBeforeCaret);
            var y = offsetY + Document.CurrentLine * _lineHeight;

            context.DrawLine(
                new Pen(caretBrush, 2),
                new Point(x, y),
                new Point(x, y + _lineHeight));
        }

        /// <summary>
        /// Measures the width of text using the current font.
        /// </summary>
        private double MeasureTextWidth(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            var formattedText = CreateFormattedText(text, Brushes.Black);
            return formattedText.Width;
        }

        /// <summary>
        /// Converts an X coordinate to a column position in text.
        /// </summary>
        private int XToColumn(string lineText, double x)
        {
            if (string.IsNullOrEmpty(lineText) || x <= 0)
                return 0;

            // Binary search to find the closest column
            int low = 0;
            int high = lineText.Length;
            
            while (low < high)
            {
                int mid = (low + high + 1) / 2;
                var width = MeasureTextWidth(lineText.Substring(0, mid));
                
                if (width < x)
                {
                    low = mid;
                }
                else
                {
                    high = mid - 1;
                }
            }
            
            // Check if we're closer to the next character
            if (low < lineText.Length)
            {
                var widthBefore = MeasureTextWidth(lineText.Substring(0, low));
                var widthAfter = MeasureTextWidth(lineText.Substring(0, low + 1));
                var charWidth = widthAfter - widthBefore;
                
                if (x - widthBefore > charWidth / 2)
                {
                    low++;
                }
            }
            
            return low;
        }

        private FormattedText CreateFormattedText(string text, IBrush brush, bool bold = false, bool italic = false)
        {
            var weight = bold ? FontWeight.Bold : FontWeight.Normal;
            var style = italic ? FontStyle.Italic : FontStyle.Normal;
            var typeface = new Typeface(_typeface.FontFamily, style, weight);

            return new FormattedText(
                text,
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                FontSize,
                brush);
        }

        private void UpdateTokens()
        {
            _tokens.Clear();

            if (Document == null || _highlighter == null)
                return;

            try
            {
                var newTokens = _highlighter.Tokenize(Document.Text);
                _tokens.AddRange(newTokens);
            }
            catch
            {
                // Ignore highlighting errors
            }
        }

        private void EnsureCaretVisible()
        {
            if (Document == null)
                return;

            var caretY = Document.CurrentLine * _lineHeight;
            
            // Calculate actual caret X position based on text measurement
            var lineText = Document.GetLineText(Document.CurrentLine);
            var caretColumn = Math.Min(Document.CurrentColumn, lineText.Length);
            var textBeforeCaret = lineText.Substring(0, caretColumn);
            var caretX = (int)MeasureTextWidth(textBeforeCaret);

            // Vertical scrolling
            if (caretY < _scrollOffsetY)
            {
                ScrollOffsetY = caretY;
            }
            else if (caretY + _lineHeight > _scrollOffsetY + Bounds.Height)
            {
                ScrollOffsetY = caretY + _lineHeight - (int)Bounds.Height;
            }

            // Horizontal scrolling
            var textAreaWidth = Bounds.Width - (_showLineNumbers ? _lineNumberWidth : 0) - 10;
            if (caretX < _scrollOffsetX)
            {
                ScrollOffsetX = caretX;
            }
            else if (caretX > _scrollOffsetX + textAreaWidth)
            {
                ScrollOffsetX = caretX - (int)textAreaWidth + 50;
            }
        }

        private void OnDocumentChanged(AvaloniaPropertyChangedEventArgs e)
        {
            if (e.OldValue is IDocument oldDoc)
            {
                oldDoc.TextChanged -= OnDocumentTextChanged;
                oldDoc.CaretPositionChanged -= OnCaretPositionChanged;
            }

            if (e.NewValue is IDocument newDoc)
            {
                newDoc.TextChanged += OnDocumentTextChanged;
                newDoc.CaretPositionChanged += OnCaretPositionChanged;
                UpdateHighlighter(newDoc);
            }

            InvalidateVisual();
        }

        private void OnThemeChanged(AvaloniaPropertyChangedEventArgs e)
        {
            InvalidateVisual();
        }

        private void OnFontSizeChanged(AvaloniaPropertyChangedEventArgs e)
        {
            _lineHeight = (int)(FontSize * 1.4);
            _charWidth = (int)(FontSize * 0.6);
            InvalidateVisual();
        }

        private void OnDocumentTextChanged(object? sender, DocumentChangeEventArgs e)
        {
            InvalidateVisual();
        }

        private void OnCaretPositionChanged(object? sender, EventArgs e)
        {
            EnsureCaretVisible();
            InvalidateVisual();
        }

        private void UpdateHighlighter(IDocument document)
        {
            // This would be set by the host application based on the document language
            _highlighter = null;
        }

        public void SetHighlighter(ISyntaxHighlighter? highlighter)
        {
            _highlighter = highlighter;
            InvalidateVisual();
        }

        private static Avalonia.Media.Color ConvertColor(IColor color)
        {
            return new Avalonia.Media.Color(color.A, color.R, color.G, color.B);
        }
    }
}
