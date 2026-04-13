using System;
using System.Collections.Generic;
using System.Composition;
using System.Linq;
using System.Threading.Tasks;
using NotepadPlusPlus.Core;

namespace NotepadPlusPlus.Plugins
{
    /// <summary>
    /// Implementation of IPluginHost that provides services to plugins.
    /// </summary>
    [Export(typeof(IPluginHost))]
    public class PluginHost : IPluginHost
    {
        private readonly IEditorApi _editorApi;
        private readonly IUiApi _uiApi;
        private readonly ISettingsApi _settingsApi;
        private readonly List<IPlugin> _loadedPlugins = new();

        public string HostVersion => "1.0.0";
        public IEditorApi Editor => _editorApi;
        public IUiApi UI => _uiApi;
        public ISettingsApi Settings => _settingsApi;
        public IPluginLogger Logger => new PluginLogger("Host");

        public event EventHandler<IDocument>? DocumentOpened;
        public event EventHandler<IDocument>? DocumentClosed;
        public event EventHandler<IDocument>? DocumentSaved;
        public event EventHandler<IDocument?>? ActiveDocumentChanged;
        public event EventHandler<DocumentChangeEventArgs>? DocumentTextChanged;

        public PluginHost(IEditorApi editorApi, IUiApi uiApi, ISettingsApi settingsApi)
        {
            _editorApi = editorApi ?? throw new ArgumentNullException(nameof(editorApi));
            _uiApi = uiApi ?? throw new ArgumentNullException(nameof(uiApi));
            _settingsApi = settingsApi ?? throw new ArgumentNullException(nameof(settingsApi));

            // Forward events from editor API
            _editorApi.ActiveDocumentChanged += (s, e) => ActiveDocumentChanged?.Invoke(this, e);
            _editorApi.DocumentModified += (s, e) => DocumentTextChanged?.Invoke(this, new DocumentChangeEventArgs(0, 0, 0));
        }

        /// <summary>
        /// Loads and initializes a plugin.
        /// </summary>
        public async Task<bool> LoadPluginAsync(IPlugin plugin)
        {
            try
            {
                // Check version compatibility
                if (!IsVersionCompatible(plugin.Metadata.MinimumHostVersion))
                {
                    return false;
                }

                await plugin.InitializeAsync(this);
                _loadedPlugins.Add(plugin);
                return true;
            }
            catch (Exception ex)
            {
                // Log error
                System.Diagnostics.Debug.WriteLine($"Failed to load plugin {plugin.Metadata.Name}: {ex}");
                return false;
            }
        }

        /// <summary>
        /// Unloads a plugin.
        /// </summary>
        public async Task<bool> UnloadPluginAsync(IPlugin plugin)
        {
            try
            {
                if (_loadedPlugins.Contains(plugin))
                {
                    await plugin.ShutdownAsync();
                    plugin.Dispose();
                    _loadedPlugins.Remove(plugin);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to unload plugin {plugin.Metadata.Name}: {ex}");
                return false;
            }
        }

        /// <summary>
        /// Gets all loaded plugins.
        /// </summary>
        public IReadOnlyList<IPlugin> GetLoadedPlugins()
        {
            return _loadedPlugins.AsReadOnly();
        }

        /// <summary>
        /// Notifies plugins that a document was opened.
        /// </summary>
        public void NotifyDocumentOpened(IDocument document)
        {
            DocumentOpened?.Invoke(this, document);
        }

        /// <summary>
        /// Notifies plugins that a document was closed.
        /// </summary>
        public void NotifyDocumentClosed(IDocument document)
        {
            DocumentClosed?.Invoke(this, document);
        }

        /// <summary>
        /// Notifies plugins that a document was saved.
        /// </summary>
        public void NotifyDocumentSaved(IDocument document)
        {
            DocumentSaved?.Invoke(this, document);
        }

        private bool IsVersionCompatible(string minimumVersion)
        {
            if (Version.TryParse(minimumVersion, out var minVersion) &&
                Version.TryParse(HostVersion, out var hostVersion))
            {
                return hostVersion >= minVersion;
            }
            return true; // If parsing fails, assume compatible
        }

        #region IPluginLogger Implementation

        private class PluginLogger : IPluginLogger
        {
            private readonly string _pluginName;

            public PluginLogger(string pluginName)
            {
                _pluginName = pluginName;
            }

            public void Debug(string message)
            {
                System.Diagnostics.Debug.WriteLine($"[{_pluginName}] DEBUG: {message}");
            }

            public void Info(string message)
            {
                System.Diagnostics.Debug.WriteLine($"[{_pluginName}] INFO: {message}");
            }

            public void Warning(string message)
            {
                System.Diagnostics.Debug.WriteLine($"[{_pluginName}] WARNING: {message}");
            }

            public void Error(string message, Exception? exception = null)
            {
                System.Diagnostics.Debug.WriteLine($"[{_pluginName}] ERROR: {message}");
                if (exception != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Exception: {exception}");
                }
            }
        }

        #endregion
    }
}
