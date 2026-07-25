using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SensiOX.Core.Models;

namespace SensiOX.Plugins
{
    public interface ISensiOXPlugin
    {
        string Name { get; }
        string Version { get; }
        string Author { get; }
        string Description { get; }
        bool IsEnabled { get; set; }

        Task InitializeAsync(IPluginContext context);
        Task OnProfileChangedAsync(DpiProfile newProfile);
        Task ShutdownAsync();
    }

    public interface IPluginContext
    {
        void LogInformation(string message);
        void LogError(string message, Exception? ex = null);
        Task BroadcastEventAsync(string eventName, object payload);
    }

    public class PluginManager
    {
        private readonly List<ISensiOXPlugin> _plugins = new();

        public IReadOnlyList<ISensiOXPlugin> ActivePlugins => _plugins.AsReadOnly();

        public void RegisterPlugin(ISensiOXPlugin plugin)
        {
            _plugins.Add(plugin);
        }

        public async Task NotifyProfileChangedAsync(DpiProfile newProfile)
        {
            foreach (var plugin in _plugins)
            {
                if (plugin.IsEnabled)
                {
                    try
                    {
                        await plugin.OnProfileChangedAsync(newProfile);
                    }
                    catch
                    {
                        // Plugin exception guard
                    }
                }
            }
        }
    }
}
