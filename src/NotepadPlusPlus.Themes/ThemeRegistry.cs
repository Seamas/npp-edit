using System;
using System.Collections.Generic;
using System.Linq;
using NotepadPlusPlus.Core;

namespace NotepadPlusPlus.Themes
{
    /// <summary>
    /// Implementation of IThemeRegistry.
    /// </summary>
    public class ThemeRegistry : IThemeRegistry
    {
        private readonly Dictionary<string, ITheme> _themes = new();
        private ITheme _currentTheme;

        public ITheme CurrentTheme
        {
            get => _currentTheme;
            set
            {
                if (value == null)
                    throw new ArgumentNullException(nameof(value));

                if (_currentTheme != value)
                {
                    var oldTheme = _currentTheme;
                    _currentTheme = value;
                    CurrentThemeChanged?.Invoke(this, value);
                }
            }
        }

        public event EventHandler<ITheme>? CurrentThemeChanged;

        public ThemeRegistry()
        {
            // Register default themes
            var lightTheme = Theme.CreateLightTheme();
            var darkTheme = Theme.CreateDarkTheme();

            RegisterTheme(lightTheme);
            RegisterTheme(darkTheme);

            _currentTheme = darkTheme;
        }

        public void RegisterTheme(ITheme theme)
        {
            if (theme == null)
                throw new ArgumentNullException(nameof(theme));

            _themes[theme.Id] = theme;
        }

        public void UnregisterTheme(string themeId)
        {
            _themes.Remove(themeId);
        }

        public ITheme? GetTheme(string themeId)
        {
            return _themes.TryGetValue(themeId, out var theme) ? theme : null;
        }

        public IEnumerable<ITheme> GetAllThemes()
        {
            return _themes.Values;
        }
    }
}
