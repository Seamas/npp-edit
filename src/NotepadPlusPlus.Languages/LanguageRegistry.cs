using System;
using System.Collections.Generic;
using System.Linq;
using NotepadPlusPlus.Core;

namespace NotepadPlusPlus.Languages
{
    /// <summary>
    /// Registry for language definitions.
    /// </summary>
    public class LanguageRegistry : ISyntaxHighlighterRegistry
    {
        private readonly Dictionary<string, ILanguageDefinition> _languages = new();
        private readonly Dictionary<string, Func<ILanguageDefinition, ISyntaxHighlighter>> _highlighterFactories = new();

        public void RegisterLanguage(ILanguageDefinition language)
        {
            if (language == null)
                throw new ArgumentNullException(nameof(language));

            _languages[language.Id] = language;
        }

        public void RegisterHighlighter(string languageId, Func<ILanguageDefinition, ISyntaxHighlighter> factory)
        {
            if (string.IsNullOrEmpty(languageId))
                throw new ArgumentException("Language ID cannot be null or empty", nameof(languageId));

            if (factory == null)
                throw new ArgumentNullException(nameof(factory));

            _highlighterFactories[languageId] = factory;
        }

        public ISyntaxHighlighter? GetHighlighter(ILanguageDefinition language)
        {
            if (language == null)
                return null;

            if (_highlighterFactories.TryGetValue(language.Id, out var factory))
            {
                return factory(language);
            }

            return null;
        }

        public ISyntaxHighlighter? GetHighlighterForExtension(string extension)
        {
            var language = GetAllLanguages()
                .FirstOrDefault(l => l.SupportsExtension(extension));

            return language != null ? GetHighlighter(language) : null;
        }

        public IEnumerable<ILanguageDefinition> GetAllLanguages()
        {
            return _languages.Values;
        }

        public ILanguageDefinition? GetLanguageById(string id)
        {
            return _languages.TryGetValue(id, out var language) ? language : null;
        }

        public ILanguageDefinition? GetLanguageByExtension(string extension)
        {
            return GetAllLanguages()
                .FirstOrDefault(l => l.SupportsExtension(extension));
        }

        /// <summary>
        /// Registers all built-in languages.
        /// </summary>
        public void RegisterDefaultLanguages()
        {
            RegisterLanguage(LanguageDefinition.CreateCSharp());
            RegisterLanguage(LanguageDefinition.CreateJava());
            RegisterLanguage(LanguageDefinition.CreateC());
            RegisterLanguage(LanguageDefinition.CreateCpp());
            RegisterLanguage(LanguageDefinition.CreateJavaScript());
            RegisterLanguage(LanguageDefinition.CreateTypeScript());
            RegisterLanguage(LanguageDefinition.CreateHtml());
            RegisterLanguage(LanguageDefinition.CreateCss());
            RegisterLanguage(LanguageDefinition.CreateJson());
            RegisterLanguage(LanguageDefinition.CreateXml());
            RegisterLanguage(LanguageDefinition.CreatePython());
            RegisterLanguage(LanguageDefinition.CreatePlainText());
        }
    }
}
