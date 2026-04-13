using System;
using System.Collections.Generic;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// Represents a syntax highlighting token.
    /// </summary>
    public class HighlightToken
    {
        /// <summary>
        /// Gets or sets the start offset of the token.
        /// </summary>
        public int StartOffset { get; set; }

        /// <summary>
        /// Gets or sets the length of the token.
        /// </summary>
        public int Length { get; set; }

        /// <summary>
        /// Gets or sets the token type (e.g., "keyword", "string", "comment").
        /// </summary>
        public string TokenType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the foreground color.
        /// </summary>
        public IColor? Foreground { get; set; }

        /// <summary>
        /// Gets or sets the background color.
        /// </summary>
        public IColor? Background { get; set; }

        /// <summary>
        /// Gets or sets whether the token should be rendered in bold.
        /// </summary>
        public bool IsBold { get; set; }

        /// <summary>
        /// Gets or sets whether the token should be rendered in italic.
        /// </summary>
        public bool IsItalic { get; set; }
    }

    /// <summary>
    /// Represents a color.
    /// </summary>
    public interface IColor
    {
        byte R { get; }
        byte G { get; }
        byte B { get; }
        byte A { get; }
    }

    /// <summary>
    /// Provides syntax highlighting services.
    /// </summary>
    public interface ISyntaxHighlighter
    {
        /// <summary>
        /// Gets the language definition for this highlighter.
        /// </summary>
        ILanguageDefinition Language { get; }

        /// <summary>
        /// Tokenizes the specified text and returns highlight tokens.
        /// </summary>
        IEnumerable<HighlightToken> Tokenize(string text, int startOffset = 0);

        /// <summary>
        /// Tokenizes a specific line of text.
        /// </summary>
        IEnumerable<HighlightToken> TokenizeLine(string lineText, int lineOffset, object? state = null);

        /// <summary>
        /// Event raised when the highlighting rules change (e.g., theme change).
        /// </summary>
        event EventHandler? HighlightingChanged;
    }

    /// <summary>
    /// Registry for syntax highlighters.
    /// </summary>
    public interface ISyntaxHighlighterRegistry
    {
        /// <summary>
        /// Registers a syntax highlighter factory for a language.
        /// </summary>
        void RegisterHighlighter(string languageId, Func<ILanguageDefinition, ISyntaxHighlighter> factory);

        /// <summary>
        /// Gets a syntax highlighter for the specified language.
        /// </summary>
        ISyntaxHighlighter? GetHighlighter(ILanguageDefinition language);

        /// <summary>
        /// Gets a syntax highlighter for the specified file extension.
        /// </summary>
        ISyntaxHighlighter? GetHighlighterForExtension(string extension);

        /// <summary>
        /// Gets all registered language definitions.
        /// </summary>
        IEnumerable<ILanguageDefinition> GetAllLanguages();

        /// <summary>
        /// Registers a language definition.
        /// </summary>
        void RegisterLanguage(ILanguageDefinition language);
    }
}
