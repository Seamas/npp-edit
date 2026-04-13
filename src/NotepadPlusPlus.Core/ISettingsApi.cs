using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NotepadPlusPlus.Core
{
    /// <summary>
    /// API for settings storage available to plugins.
    /// </summary>
    public interface ISettingsApi
    {
        /// <summary>
        /// Gets a setting value.
        /// </summary>
        T? Get<T>(string key, T? defaultValue = default);

        /// <summary>
        /// Sets a setting value.
        /// </summary>
        void Set<T>(string key, T value);

        /// <summary>
        /// Checks if a setting exists.
        /// </summary>
        bool Contains(string key);

        /// <summary>
        /// Removes a setting.
        /// </summary>
        void Remove(string key);

        /// <summary>
        /// Gets all setting keys.
        /// </summary>
        IEnumerable<string> GetKeys();

        /// <summary>
        /// Saves all settings.
        /// </summary>
        Task SaveAsync();

        /// <summary>
        /// Loads all settings.
        /// </summary>
        Task LoadAsync();

        /// <summary>
        /// Event raised when a setting changes.
        /// </summary>
        event EventHandler<SettingChangedEventArgs>? SettingChanged;
    }

    /// <summary>
    /// Event arguments for setting changes.
    /// </summary>
    public class SettingChangedEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the key of the changed setting.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// Gets the old value.
        /// </summary>
        public object? OldValue { get; }

        /// <summary>
        /// Gets the new value.
        /// </summary>
        public object? NewValue { get; }

        public SettingChangedEventArgs(string key, object? oldValue, object? newValue)
        {
            Key = key;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }
}
