using System.Collections.Generic;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// Defines a programming language for syntax highlighting.
    /// </summary>
    public interface ILanguageDefinition
    {
        /// <summary>
        /// Gets the unique identifier for the language.
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Gets the display name of the language.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets the file extensions associated with this language (e.g., ".cs", ".java").
        /// </summary>
        IReadOnlyList<string> FileExtensions { get; }

        /// <summary>
        /// Gets the TextMate scope name for this language (e.g., "source.cs").
        /// </summary>
        string? TextMateScope { get; }

        /// <summary>
        /// Gets the path to the TextMate grammar file.
        /// </summary>
        string? GrammarPath { get; }

        /// <summary>
        /// Gets the line comment string (e.g., "//" for C-style languages).
        /// </summary>
        string? LineComment { get; }

        /// <summary>
        /// Gets the block comment start string (e.g., "/*").
        /// </summary>
        string? BlockCommentStart { get; }

        /// <summary>
        /// Gets the block comment end string (e.g., "*/").
        /// </summary>
        string? BlockCommentEnd { get; }

        /// <summary>
        /// Determines whether this language supports the specified file extension.
        /// </summary>
        bool SupportsExtension(string extension);
    }
}
