using System;
using System.Collections.Generic;
using System.Composition.Hosting;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NotepadPlusPlus.Core;

namespace NotepadPlusPlus.Plugins
{
    /// <summary>
    /// Discovers and loads plugins using MEF.
    /// </summary>
    public class PluginCatalog : IDisposable
    {
        private readonly string _pluginsDirectory;
        private readonly List<PluginInfo> _plugins = new();
        private readonly Dictionary<string, PluginLoadContext> _loadContexts = new();
        private CompositionHost? _compositionHost;

        public IReadOnlyList<PluginInfo> Plugins => _plugins;

        public PluginCatalog(string pluginsDirectory)
        {
            _pluginsDirectory = pluginsDirectory;
        }

        /// <summary>
        /// Discovers all plugins in the plugins directory.
        /// </summary>
        public async Task DiscoverPluginsAsync()
        {
            if (!Directory.Exists(_pluginsDirectory))
            {
                Directory.CreateDirectory(_pluginsDirectory);
                return;
            }

            var pluginDirectories = Directory.GetDirectories(_pluginsDirectory);

            foreach (var pluginDir in pluginDirectories)
            {
                try
                {
                    await DiscoverPluginAsync(pluginDir);
                }
                catch (Exception ex)
                {
                    // Log error but continue with other plugins
                    System.Diagnostics.Debug.WriteLine($"Failed to discover plugin at {pluginDir}: {ex}");
                }
            }
        }

        private async Task DiscoverPluginAsync(string pluginDirectory)
        {
            var dllFiles = Directory.GetFiles(pluginDirectory, "*.dll");
            
            foreach (var dllPath in dllFiles)
            {
                try
                {
                    var pluginName = Path.GetFileNameWithoutExtension(dllPath);
                    
                    // Create isolated load context for this plugin
                    var loadContext = new PluginLoadContext(dllPath);
                    _loadContexts[pluginName] = loadContext;

                    // Load the assembly
                    var assembly = loadContext.LoadFromAssemblyPath(dllPath);

                    // Check for plugin exports
                    var pluginTypes = assembly.GetTypes()
                        .Where(t => typeof(IPlugin).IsAssignableFrom(t) && !t.IsAbstract)
                        .ToList();

                    foreach (var pluginType in pluginTypes)
                    {
                        var metadata = pluginType.GetCustomAttribute<PluginMetadataAttribute>();
                        
                        var pluginInfo = new PluginInfo
                        {
                            Name = metadata?.Name ?? pluginName,
                            Id = metadata?.Id ?? pluginName,
                            Description = metadata?.Description ?? string.Empty,
                            Version = metadata?.Version ?? "1.0.0",
                            Author = metadata?.Author ?? string.Empty,
                            AssemblyPath = dllPath,
                            PluginType = pluginType,
                            LoadContext = loadContext,
                            Metadata = metadata
                        };

                        _plugins.Add(pluginInfo);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to load plugin assembly {dllPath}: {ex}");
                }
            }
        }

        /// <summary>
        /// Creates composition container for discovered plugins.
        /// </summary>
        public void Compose()
        {
            var assemblies = _plugins.Select(p => p.PluginType.Assembly).Distinct().ToArray();
            
            var configuration = new ContainerConfiguration()
                .WithAssemblies(assemblies);

            _compositionHost = configuration.CreateContainer();
        }

        /// <summary>
        /// Gets all exported plugins.
        /// </summary>
        public IEnumerable<IPlugin> GetExportedPlugins()
        {
            if (_compositionHost == null)
                return Enumerable.Empty<IPlugin>();

            return _compositionHost.GetExports<IPlugin>();
        }

        /// <summary>
        /// Gets plugin exports with their metadata.
        /// </summary>
        public IEnumerable<Lazy<IPlugin, IPluginMetadata>> GetExportedPluginsWithMetadata()
        {
            if (_compositionHost == null)
                return Enumerable.Empty<Lazy<IPlugin, IPluginMetadata>>();

            return _compositionHost.GetExports<Lazy<IPlugin, IPluginMetadata>>();
        }

        public void Dispose()
        {
            _compositionHost?.Dispose();
            
            foreach (var loadContext in _loadContexts.Values)
            {
                try
                {
                    loadContext.Unload();
                }
                catch
                {
                    // Ignore unload errors
                }
            }
            
            _loadContexts.Clear();
            _plugins.Clear();
        }
    }

    /// <summary>
    /// Information about a discovered plugin.
    /// </summary>
    public class PluginInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string AssemblyPath { get; set; } = string.Empty;
        public Type PluginType { get; set; } = null!;
        public PluginLoadContext LoadContext { get; set; } = null!;
        public PluginMetadataAttribute? Metadata { get; set; }
    }
}
