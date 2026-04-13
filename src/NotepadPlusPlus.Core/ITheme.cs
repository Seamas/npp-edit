using System;
using System.Collections.Generic;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// Represents a color theme for the editor.
    /// </summary>
    public interface ITheme
    {
        /// <summary>
        /// Gets the unique identifier of the theme.
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Gets the display name of the theme.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets a value indicating whether this is a dark theme.
        /// </summary>
        bool IsDark { get; }

        /// <summary>
        /// Gets the background color.
        /// </summary>
        IColor Background { get; }

        /// <summary>
        /// Gets the foreground color.
        /// </summary>
        IColor Foreground { get; }

        /// <summary>
        /// Gets the caret color.
        /// </summary>
        IColor Caret { get; }

        /// <summary>
        /// Gets the selection background color.
        /// </summary>
        IColor SelectionBackground { get; }

        /// <summary>
        /// Gets the selection foreground color.
        /// </summary>
        IColor SelectionForeground { get; }

        /// <summary>
        /// Gets the line number foreground color.
        /// </summary>
        IColor LineNumberForeground { get; }

        /// <summary>
        /// Gets the line number background color.
        /// </summary>
        IColor LineNumberBackground { get; }

        /// <summary>
        /// Gets the current line background color.
        /// </summary>
        IColor CurrentLineBackground { get; }

        /// <summary>
        /// Gets the color for a specific token type.
        /// </summary>
        IColor GetTokenColor(string tokenType);

        /// <summary>
        /// Gets all defined token colors.
        /// </summary>
        IReadOnlyDictionary<string, IColor> TokenColors { get; }

        /// <summary>
        /// Event raised when the theme changes.
        /// </summary>
        event EventHandler? ThemeChanged;
    }

    /// <summary>
    /// Registry for themes.
    /// </summary>
    public interface IThemeRegistry
    {
        /// <summary>
        /// Registers a theme.
        /// </summary>
        void RegisterTheme(ITheme theme);

        /// <summary>
        /// Unregisters a theme.
        /// </summary>
        void UnregisterTheme(string themeId);

        /// <summary>
        /// Gets a theme by ID.
        /// </summary>
        ITheme? GetTheme(string themeId);

        /// <summary>
        /// Gets all registered themes.
        /// </summary>
        IEnumerable<ITheme> GetAllThemes();

        /// <summary>
        /// Gets or sets the current theme.
        /// </summary>
        ITheme CurrentTheme { get; set; }

        /// <summary>
        /// Event raised when the current theme changes.
        /// </summary>
        event EventHandler<ITheme>? CurrentThemeChanged;
    }
}
