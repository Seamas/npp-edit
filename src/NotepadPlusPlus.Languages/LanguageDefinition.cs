using System;
using System.Collections.Generic;
using System.Linq;
using NotepadPlusPlus.Core;

namespace NotepadPlusPlus.Languages
{
    /// <summary>
    /// Implementation of ILanguageDefinition.
    /// </summary>
    public class LanguageDefinition : ILanguageDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public IReadOnlyList<string> FileExtensions { get; }
        public string? TextMateScope { get; set; }
        public string? GrammarPath { get; set; }
        public string? LineComment { get; set; }
        public string? BlockCommentStart { get; set; }
        public string? BlockCommentEnd { get; set; }

        public LanguageDefinition(string id, string name, params string[] fileExtensions)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            FileExtensions = fileExtensions?.ToList() ?? new List<string>();
        }

        public bool SupportsExtension(string extension)
        {
            if (string.IsNullOrEmpty(extension))
                return false;

            extension = extension.ToLowerInvariant();
            if (!extension.StartsWith("."))
                extension = "." + extension;

            return FileExtensions.Any(e => 
                e.Equals(extension, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Creates a C# language definition.
        /// </summary>
        public static LanguageDefinition CreateCSharp()
        {
            return new LanguageDefinition("csharp", "C#", ".cs", ".csx")
            {
                TextMateScope = "source.cs",
                LineComment = "//",
                BlockCommentStart = "/*",
                BlockCommentEnd = "*/"
            };
        }

        /// <summary>
        /// Creates a Java language definition.
        /// </summary>
        public static LanguageDefinition CreateJava()
        {
            return new LanguageDefinition("java", "Java", ".java")
            {
                TextMateScope = "source.java",
                LineComment = "//",
                BlockCommentStart = "/*",
                BlockCommentEnd = "*/"
            };
        }

        /// <summary>
        /// Creates a C language definition.
        /// </summary>
        public static LanguageDefinition CreateC()
        {
            return new LanguageDefinition("c", "C", ".c", ".h")
            {
                TextMateScope = "source.c",
                LineComment = "//",
                BlockCommentStart = "/*",
                BlockCommentEnd = "*/"
            };
        }

        /// <summary>
        /// Creates a C++ language definition.
        /// </summary>
        public static LanguageDefinition CreateCpp()
        {
            return new LanguageDefinition("cpp", "C++", ".cpp", ".cc", ".cxx", ".hpp", ".hxx", ".h")
            {
                TextMateScope = "source.cpp",
                LineComment = "//",
                BlockCommentStart = "/*",
                BlockCommentEnd = "*/"
            };
        }

        /// <summary>
        /// Creates a JavaScript language definition.
        /// </summary>
        public static LanguageDefinition CreateJavaScript()
        {
            return new LanguageDefinition("javascript", "JavaScript", ".js", ".jsx", ".mjs")
            {
                TextMateScope = "source.js",
                LineComment = "//",
                BlockCommentStart = "/*",
                BlockCommentEnd = "*/"
            };
        }

        /// <summary>
        /// Creates a TypeScript language definition.
        /// </summary>
        public static LanguageDefinition CreateTypeScript()
        {
            return new LanguageDefinition("typescript", "TypeScript", ".ts", ".tsx")
            {
                TextMateScope = "source.ts",
                LineComment = "//",
                BlockCommentStart = "/*",
                BlockCommentEnd = "*/"
            };
        }

        /// <summary>
        /// Creates an HTML language definition.
        /// </summary>
        public static LanguageDefinition CreateHtml()
        {
            return new LanguageDefinition("html", "HTML", ".html", ".htm", ".xhtml")
            {
                TextMateScope = "text.html.basic",
                LineComment = null,
                BlockCommentStart = "<!--",
                BlockCommentEnd = "-->"
            };
        }

        /// <summary>
        /// Creates a CSS language definition.
        /// </summary>
        public static LanguageDefinition CreateCss()
        {
            return new LanguageDefinition("css", "CSS", ".css")
            {
                TextMateScope = "source.css",
                LineComment = null,
                BlockCommentStart = "/*",
                BlockCommentEnd = "*/"
            };
        }

        /// <summary>
        /// Creates a JSON language definition.
        /// </summary>
        public static LanguageDefinition CreateJson()
        {
            return new LanguageDefinition("json", "JSON", ".json")
            {
                TextMateScope = "source.json",
                LineComment = null,
                BlockCommentStart = null,
                BlockCommentEnd = null
            };
        }

        /// <summary>
        /// Creates an XML language definition.
        /// </summary>
        public static LanguageDefinition CreateXml()
        {
            return new LanguageDefinition("xml", "XML", ".xml", ".xaml", ".config", ".csproj", ".sln")
            {
                TextMateScope = "text.xml",
                LineComment = null,
                BlockCommentStart = "<!--",
                BlockCommentEnd = "-->"
            };
        }

        /// <summary>
        /// Creates a Python language definition.
        /// </summary>
        public static LanguageDefinition CreatePython()
        {
            return new LanguageDefinition("python", "Python", ".py", ".pyw", ".pyi")
            {
                TextMateScope = "source.python",
                LineComment = "#",
                BlockCommentStart = null,
                BlockCommentEnd = null
            };
        }

        /// <summary>
        /// Creates a plain text language definition.
        /// </summary>
        public static LanguageDefinition CreatePlainText()
        {
            return new LanguageDefinition("plaintext", "Plain Text", ".txt")
            {
                TextMateScope = "text.plain",
                LineComment = null,
                BlockCommentStart = null,
                BlockCommentEnd = null
            };
        }
    }
}
