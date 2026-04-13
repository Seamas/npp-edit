using System;
using System.Collections.Generic;
using NotepadPlusPlus.Core;

namespace NotepadPlusPlus.Themes
{
    /// <summary>
    /// Implementation of ITheme.
    /// </summary>
    public class Theme : ITheme
    {
        private readonly Dictionary<string, IColor> _tokenColors = new();

        public string Id { get; }
        public string Name { get; }
        public bool IsDark { get; }

        public IColor Background { get; set; }
        public IColor Foreground { get; set; }
        public IColor Caret { get; set; }
        public IColor SelectionBackground { get; set; }
        public IColor SelectionForeground { get; set; }
        public IColor LineNumberForeground { get; set; }
        public IColor LineNumberBackground { get; set; }
        public IColor CurrentLineBackground { get; set; }

        public IReadOnlyDictionary<string, IColor> TokenColors => _tokenColors;

        public event EventHandler? ThemeChanged;

        public Theme(string id, string name, bool isDark)
        {
            Id = id;
            Name = name;
            IsDark = isDark;

            // Default colors
            Background = new Color(255, 255, 255);
            Foreground = new Color(0, 0, 0);
            Caret = new Color(0, 0, 0);
            SelectionBackground = new Color(0, 120, 215);
            SelectionForeground = new Color(255, 255, 255);
            LineNumberForeground = new Color(128, 128, 128);
            LineNumberBackground = new Color(240, 240, 240);
            CurrentLineBackground = new Color(240, 240, 240);
        }

        public IColor GetTokenColor(string tokenType)
        {
            return _tokenColors.TryGetValue(tokenType, out var color) 
                ? color 
                : Foreground;
        }

        public void SetTokenColor(string tokenType, IColor color)
        {
            _tokenColors[tokenType] = color;
        }

        public void SetTokenColor(string tokenType, string hexColor)
        {
            _tokenColors[tokenType] = new Color(hexColor);
        }

        public void NotifyChanged()
        {
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Creates a default dark theme.
        /// </summary>
        public static Theme CreateDarkTheme()
        {
            var theme = new Theme("dark", "Dark", true)
            {
                Background = new Color(30, 30, 30),
                Foreground = new Color(212, 212, 212),
                Caret = new Color(212, 212, 212),
                SelectionBackground = new Color(58, 78, 100),
                SelectionForeground = new Color(255, 255, 255),
                LineNumberForeground = new Color(128, 128, 128),
                LineNumberBackground = new Color(30, 30, 30),
                CurrentLineBackground = new Color(40, 40, 40)
            };

            // Common token colors for dark theme
            theme.SetTokenColor("comment", "#6A9955");
            theme.SetTokenColor("string", "#CE9178");
            theme.SetTokenColor("keyword", "#569CD6");
            theme.SetTokenColor("keyword.control", "#C586C0");
            theme.SetTokenColor("number", "#B5CEA8");
            theme.SetTokenColor("identifier", "#9CDCFE");
            theme.SetTokenColor("type", "#4EC9B0");
            theme.SetTokenColor("function", "#DCDCAA");
            theme.SetTokenColor("operator", "#D4D4D4");
            theme.SetTokenColor("punctuation", "#D4D4D4");
            theme.SetTokenColor("preprocessor", "#808080");

            return theme;
        }

        /// <summary>
        /// Creates a default light theme.
        /// </summary>
        public static Theme CreateLightTheme()
        {
            var theme = new Theme("light", "Light", false)
            {
                Background = new Color(255, 255, 255),
                Foreground = new Color(0, 0, 0),
                Caret = new Color(0, 0, 0),
                SelectionBackground = new Color(0, 120, 215),
                SelectionForeground = new Color(255, 255, 255),
                LineNumberForeground = new Color(128, 128, 128),
                LineNumberBackground = new Color(240, 240, 240),
                CurrentLineBackground = new Color(240, 240, 240)
            };

            // Common token colors for light theme
            theme.SetTokenColor("comment", "#008000");
            theme.SetTokenColor("string", "#A31515");
            theme.SetTokenColor("keyword", "#0000FF");
            theme.SetTokenColor("keyword.control", "#AF00DB");
            theme.SetTokenColor("number", "#098658");
            theme.SetTokenColor("identifier", "#001080");
            theme.SetTokenColor("type", "#267F99");
            theme.SetTokenColor("function", "#795E26");
            theme.SetTokenColor("operator", "#000000");
            theme.SetTokenColor("punctuation", "#000000");
            theme.SetTokenColor("preprocessor", "#808080");

            return theme;
        }
    }
}
