using System.Collections.ObjectModel;
using SensiOX.Core.Models;

namespace SensiOX.UI.ViewModels
{
    public class AdvancedSettingsViewModel : BaseViewModel
    {
        private AdvancedSettings _settings = new();

        public AdvancedSettings Settings
        {
            get => _settings;
            set => SetField(ref _settings, value);
        }
    }

    public class PluginsViewModel : BaseViewModel
    {
        public ObservableCollection<PluginInfo> Plugins { get; } = new()
        {
            new PluginInfo { Name = "Discord Rich Presence", Version = "1.0.0", Description = "Shows current DPI and active game status on Discord profile", IsEnabled = true },
            new PluginInfo { Name = "OBS Studio Integration", Version = "1.0.0", Description = "Broadcasts mouse telemetry to OBS browser source dock", IsEnabled = true },
            new PluginInfo { Name = "RGB Sync", Version = "1.0.0", Description = "Syncs DPI accent colors across Razer, Corsair, OpenRGB hardware", IsEnabled = true },
            new PluginInfo { Name = "Custom Lua Script Engine", Version = "1.0.0", Description = "Allows custom user macros via official peripheral SDKs", IsEnabled = false }
        };
    }

    public class PluginInfo : BaseViewModel
    {
        private bool _isEnabled;
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public bool IsEnabled
        {
            get => _isEnabled;
            set => SetField(ref _isEnabled, value);
        }
    }
}
