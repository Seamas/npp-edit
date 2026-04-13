using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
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

            switch (e.Key)
            {
                case Key.Left:
                    Document.CaretOffset = Math.Max(0, Document.CaretOffset - 1);
                    e.Handled = true;
                    break;
                case Key.Right:
                    Document.CaretOffset = Math.Min(Document.Text.Length, Document.CaretOffset + 1);
                    e.Handled = true;
                    break;
                case Key.Up:
                    if (Document.CurrentLine > 0)
                    {
                        Document.CurrentLine--;
                    }
                    e.Handled = true;
                    break;
                case Key.Down:
                    Document.CurrentLine++;
                    e.Handled = true;
                    break;
                case Key.Home:
                    Document.CurrentColumn = 0;
                    e.Handled = true;
                    break;
                case Key.End:
                    // Move to end of current line
                    var currentLineLength = Document.GetLineLength(Document.CurrentLine);
                    Document.CurrentColumn = currentLineLength;
                    e.Handled = true;
                    break;
                case Key.PageUp:
                    Document.CurrentLine = Math.Max(0, Document.CurrentLine - 20);
                    e.Handled = true;
                    break;
                case Key.PageDown:
                    Document.CurrentLine += 20;
                    e.Handled = true;
                    break;
                case Key.Back:
                    if (Document.CaretOffset > 0)
                    {
                        Document.Remove(Document.CaretOffset - 1, 1);
                    }
                    e.Handled = true;
                    break;
                case Key.Delete:
                    if (Document.CaretOffset < Document.Text.Length)
                    {
                        Document.Remove(Document.CaretOffset, 1);
                    }
                    e.Handled = true;
                    break;
                case Key.Enter:
                    Document.Insert(Document.CaretOffset, Environment.NewLine);
                    e.Handled = true;
                    break;
                case Key.Tab:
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

        protected override void OnTextInput(TextInputEventArgs e)
        {
            base.OnTextInput(e);

            if (Document == null || string.IsNullOrEmpty(e.Text))
                return;

            // Filter out control characters
            var text = e.Text;
            if (text.Length == 1 && char.IsControl(text[0]) && text[0] != '\t' && text[0] != '\r' && text[0] != '\n')
                return;

            Document.Insert(Document.CaretOffset, text);
            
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

            InvalidateVisual();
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

            var startLine = Math.Max(0, _scrollOffsetY / _lineHeight);
            var endLine = Math.Min(startLine + (int)(Bounds.Height / _lineHeight) + 2, Document.LineCount);

            for (int lineIndex = startLine; lineIndex < endLine; lineIndex++)
            {
                var lineText = Document.GetLineText(lineIndex);
                var lineOffset = Document.GetLineOffset(lineIndex);
                var y = offsetY + lineIndex * _lineHeight;

                if (y < -_lineHeight || y > Bounds.Height)
                    continue;

                // Get tokens for this line
                var lineTokens = _tokens
                    .Where(t => t.StartOffset >= lineOffset && t.StartOffset < lineOffset + lineText.Length)
                    .OrderBy(t => t.StartOffset)
                    .ToList();

                if (lineTokens.Count == 0)
                {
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
                            var text = CreateFormattedText(beforeText, defaultBrush);
                            context.DrawText(text, new Point(currentX, y));
                            currentX += text.Width;
                        }

                        // Draw token
                        var tokenText = lineText.Substring(token.StartOffset - lineOffset, Math.Min(token.Length, lineOffset + lineText.Length - token.StartOffset));
                        var brush = token.Foreground != null 
                            ? new SolidColorBrush(ConvertColor(token.Foreground)) 
                            : defaultBrush;
                        var formattedToken = CreateFormattedText(tokenText, brush, token.IsBold, token.IsItalic);
                        context.DrawText(formattedToken, new Point(currentX, y));
                        currentX += formattedToken.Width;

                        currentOffset = token.StartOffset + token.Length;
                    }

                    // Draw remaining text after last token
                    if (currentOffset < lineOffset + lineText.Length)
                    {
                        var remainingText = lineText.Substring(currentOffset - lineOffset);
                        var text = CreateFormattedText(remainingText, defaultBrush);
                        context.DrawText(text, new Point(currentX, y));
                    }
                }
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
