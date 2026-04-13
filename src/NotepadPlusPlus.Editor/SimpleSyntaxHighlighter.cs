using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NotepadPlusPlus.Core;
using NotepadPlusPlus.Themes;

namespace NotepadPlusPlus.Editor
{
    /// <summary>
    /// A simple regex-based syntax highlighter for demonstration.
    /// In production, this would use TextMate grammars.
    /// </summary>
    public class SimpleSyntaxHighlighter : ISyntaxHighlighter
    {
        private readonly ILanguageDefinition _language;
        private readonly ITheme? _theme;
        private readonly Dictionary<string, Regex> _tokenPatterns;

        public ILanguageDefinition Language => _language;

        public event EventHandler? HighlightingChanged;

        public SimpleSyntaxHighlighter(ILanguageDefinition language, ITheme? theme = null)
        {
            _language = language ?? throw new ArgumentNullException(nameof(language));
            _theme = theme;
            _tokenPatterns = BuildTokenPatterns(language);
        }

        public IEnumerable<HighlightToken> Tokenize(string text, int startOffset = 0)
        {
            var tokens = new List<HighlightToken>();
            var lines = text.Split('\n');
            var offset = startOffset;
            object? state = false;

            foreach (var line in lines)
            {
                var lineTokens = TokenizeLine(line, offset, state);
                tokens.AddRange(lineTokens);
                offset += line.Length + 1; // +1 for newline
            }

            return tokens;
        }

        public IEnumerable<HighlightToken> TokenizeLine(string lineText, int lineOffset, object? state = null)
        {
            var tokens = new List<HighlightToken>();
            var inBlockComment = state is bool b && b;

            // Handle block comments
            if (!string.IsNullOrEmpty(_language.BlockCommentStart) && !string.IsNullOrEmpty(_language.BlockCommentEnd))
            {
                if (inBlockComment)
                {
                    var endIndex = lineText.IndexOf(_language.BlockCommentEnd, StringComparison.Ordinal);
                    if (endIndex >= 0)
                    {
                        tokens.Add(CreateToken(lineOffset, endIndex + _language.BlockCommentEnd.Length, "comment"));
                        lineText = lineText[(endIndex + _language.BlockCommentEnd.Length)..];
                        lineOffset += endIndex + _language.BlockCommentEnd.Length;
                        inBlockComment = false;
                    }
                    else
                    {
                        tokens.Add(CreateToken(lineOffset, lineText.Length, "comment"));
                        return tokens;
                    }
                }

                // Look for block comment start
                var startIndex = lineText.IndexOf(_language.BlockCommentStart, StringComparison.Ordinal);
                while (startIndex >= 0)
                {
                    var endIndex = lineText.IndexOf(_language.BlockCommentEnd, startIndex + _language.BlockCommentStart.Length, StringComparison.Ordinal);
                    if (endIndex >= 0)
                    {
                        var length = endIndex - startIndex + _language.BlockCommentEnd.Length;
                        tokens.Add(CreateToken(lineOffset + startIndex, length, "comment"));
                        
                        // Remove the commented part from consideration
                        lineText = lineText[..startIndex] + lineText[(endIndex + _language.BlockCommentEnd.Length)..];
                    }
                    else
                    {
                        tokens.Add(CreateToken(lineOffset + startIndex, lineText.Length - startIndex, "comment"));
                        inBlockComment = true;
                        break;
                    }
                    
                    startIndex = lineText.IndexOf(_language.BlockCommentStart, StringComparison.Ordinal);
                }
            }

            // Handle line comments
            if (!string.IsNullOrEmpty(_language.LineComment))
            {
                var commentIndex = lineText.IndexOf(_language.LineComment, StringComparison.Ordinal);
                if (commentIndex >= 0)
                {
                    tokens.Add(CreateToken(lineOffset + commentIndex, lineText.Length - commentIndex, "comment"));
                    lineText = lineText[..commentIndex];
                }
            }

            // Tokenize remaining text
            foreach (var pattern in _tokenPatterns)
            {
                var matches = pattern.Value.Matches(lineText);
                foreach (Match match in matches)
                {
                    // Check if this position is already covered by a comment
                    if (!tokens.Any(t => t.StartOffset <= lineOffset + match.Index && 
                                         t.StartOffset + t.Length > lineOffset + match.Index))
                    {
                        tokens.Add(CreateToken(lineOffset + match.Index, match.Length, pattern.Key));
                    }
                }
            }

            return tokens.OrderBy(t => t.StartOffset);
        }

        private HighlightToken CreateToken(int startOffset, int length, string tokenType)
        {
            var color = _theme?.GetTokenColor(tokenType);
            
            return new HighlightToken
            {
                StartOffset = startOffset,
                Length = length,
                TokenType = tokenType,
                Foreground = color
            };
        }

        private Dictionary<string, Regex> BuildTokenPatterns(ILanguageDefinition language)
        {
            var patterns = new Dictionary<string, Regex>();

            // Keywords - C-style languages
            var keywords = language.Id switch
            {
                "csharp" => @"\b(abstract|as|base|bool|break|byte|case|catch|char|checked|class|const|continue|decimal|default|delegate|do|double|else|enum|event|explicit|extern|false|finally|fixed|float|for|foreach|goto|if|implicit|in|int|interface|internal|is|lock|long|namespace|new|null|object|operator|out|override|params|private|protected|public|readonly|ref|return|sbyte|sealed|short|sizeof|stackalloc|static|string|struct|switch|this|throw|true|try|typeof|uint|ulong|unchecked|unsafe|ushort|using|virtual|void|volatile|while|add|alias|ascending|async|await|descending|dynamic|from|get|global|group|into|join|let|orderby|partial|remove|select|set|value|var|where|yield)\b",
                "java" => @"\b(abstract|assert|boolean|break|byte|case|catch|char|class|const|continue|default|do|double|else|enum|extends|false|final|finally|float|for|goto|if|implements|import|instanceof|int|interface|long|native|new|null|package|private|protected|public|return|short|static|strictfp|super|switch|synchronized|this|throw|throws|transient|true|try|void|volatile|while)\b",
                "c" or "cpp" => @"\b(alignas|alignof|and|and_eq|asm|auto|bitand|bitor|bool|break|case|catch|char|char8_t|char16_t|char32_t|class|compl|concept|const|consteval|constexpr|constinit|const_cast|continue|co_await|co_return|co_yield|decltype|default|delete|do|double|dynamic_cast|else|enum|explicit|export|extern|false|float|for|friend|goto|if|inline|int|long|mutable|namespace|new|noexcept|not|not_eq|nullptr|operator|or|or_eq|private|protected|public|register|reinterpret_cast|requires|return|short|signed|sizeof|static|static_assert|static_cast|struct|switch|template|this|thread_local|throw|true|try|typedef|typeid|typename|union|unsigned|using|virtual|void|volatile|wchar_t|while|xor|xor_eq)\b",
                "javascript" or "typescript" => @"\b(break|case|catch|class|const|continue|debugger|default|delete|do|else|enum|export|extends|false|finally|for|function|if|import|in|instanceof|new|null|return|super|switch|this|throw|true|try|typeof|var|void|while|with|let|static|yield|await|of|interface|type|namespace|readonly|implements|as|satisfies)\b",
                "python" => @"\b(False|None|True|and|as|assert|async|await|break|class|continue|def|del|elif|else|except|finally|for|from|global|if|import|in|is|lambda|nonlocal|not|or|pass|raise|return|try|while|with|yield)\b",
                _ => null
            };

            if (keywords != null)
            {
                patterns["keyword"] = new Regex(keywords, RegexOptions.Compiled);
            }

            // Strings - simplified pattern
            patterns["string"] = new Regex("\"[^\"\\r\\n]*\"|'[^'\\r\\n]*'", RegexOptions.Compiled);

            // Numbers
            patterns["number"] = new Regex(@"\b\d+\.?\d*([eE][+-]?\d+)?\b|\b0[xX][0-9a-fA-F]+\b|\b0[bB][01]+\b|\b0[oO][0-7]+\b", RegexOptions.Compiled);

            // Types (for C-style languages)
            if (language.Id is "csharp" or "java" or "c" or "cpp")
            {
                patterns["type"] = new Regex(@"\b([A-Z][a-zA-Z0-9_]*|int|long|float|double|bool|char|void|string)\b", RegexOptions.Compiled);
            }

            // Functions/Methods
            patterns["function"] = new Regex(@"\b[a-zA-Z_][a-zA-Z0-9_]*(?=\s*\()", RegexOptions.Compiled);

            // Preprocessor directives
            if (language.Id is "csharp" or "c" or "cpp")
            {
                patterns["preprocessor"] = new Regex(@"^\s*#\s*(define|undef|if|elif|else|endif|line|error|warning|region|endregion|pragma|nullable)\b", RegexOptions.Compiled | RegexOptions.Multiline);
            }

            return patterns;
        }
    }
}
