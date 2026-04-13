using System;
using System.Reflection;
using System.Runtime.Loader;

namespace NotepadPlusPlus.Plugins
{
    /// <summary>
    /// Custom AssemblyLoadContext for plugin isolation.
    /// </summary>
    public class PluginLoadContext : AssemblyLoadContext
    {
        private readonly AssemblyDependencyResolver _resolver;
        private readonly string _pluginName;

        public string PluginName => _pluginName;

        public PluginLoadContext(string pluginPath) : base(isCollectible: true)
        {
            _pluginName = System.IO.Path.GetFileNameWithoutExtension(pluginPath);
            _resolver = new AssemblyDependencyResolver(pluginPath);
        }

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            // Don't load host assemblies into plugin context
            if (IsHostAssembly(assemblyName))
            {
                return null;
            }

            string? assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
            if (assemblyPath != null)
            {
                return LoadFromAssemblyPath(assemblyPath);
            }

            return null;
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
        {
            string? libraryPath = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            if (libraryPath != null)
            {
                return LoadUnmanagedDllFromPath(libraryPath);
            }

            return IntPtr.Zero;
        }

        private static bool IsHostAssembly(AssemblyName assemblyName)
        {
            // List of host assemblies that should not be loaded into plugin context
            var hostAssemblies = new[]
            {
                "NotepadPlusPlus.Core",
                "Avalonia",
                "Avalonia.Base",
                "Avalonia.Controls",
                "Avalonia.Markup",
                "Avalonia.Markup.Xaml"
            };

            foreach (var hostAssembly in hostAssemblies)
            {
                if (assemblyName.Name?.StartsWith(hostAssembly, StringComparison.OrdinalIgnoreCase) == true)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
