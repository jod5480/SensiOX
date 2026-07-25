using System;
using System.Threading.Tasks;
using SensiOX.Core.Models;

namespace SensiOX.Plugins.SamplePlugins
{
    public class DiscordRpcPlugin : ISensiOXPlugin
    {
        public string Name => "Discord Rich Presence";
        public string Version => "1.0.0";
        public string Author => "SensiOX Team";
        public string Description => "Displays your active gaming mouse DPI and active game profile on your Discord status.";
        public bool IsEnabled { get; set; } = true;

        public Task InitializeAsync(IPluginContext context)
        {
            context.LogInformation("Discord Rich Presence Plugin Initialized.");
            return Task.CompletedTask;
        }

        public Task OnProfileChangedAsync(DpiProfile newProfile)
        {
            // Mocks sending Rich Presence update to Discord IPC Pipe
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }
    }

    public class ObsIntegrationPlugin : ISensiOXPlugin
    {
        public string Name => "OBS Studio Overlay Stream Dock";
        public string Version => "1.0.0";
        public string Author => "SensiOX Team";
        public string Description => "Streams your real-time DPI and sensitivity curve to OBS WebSocket browser source.";
        public bool IsEnabled { get; set; } = true;

        public Task InitializeAsync(IPluginContext context)
        {
            context.LogInformation("OBS Integration Plugin Initialized.");
            return Task.CompletedTask;
        }

        public Task OnProfileChangedAsync(DpiProfile newProfile)
        {
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }
    }

    public class RgbSyncPlugin : ISensiOXPlugin
    {
        public string Name => "RGB Ecosystem Sync";
        public string Version => "1.0.0";
        public string Author => "SensiOX Team";
        public string Description => "Synchronizes profile accent colors across OpenRGB, Corsair iCUE, and Razer Chroma.";
        public bool IsEnabled { get; set; } = true;

        public Task InitializeAsync(IPluginContext context)
        {
            context.LogInformation("RGB Ecosystem Sync Plugin Initialized.");
            return Task.CompletedTask;
        }

        public Task OnProfileChangedAsync(DpiProfile newProfile)
        {
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }
    }
}
