using System;
using SensiOX.Core.Interfaces;

namespace SensiOX.UI.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        private object _currentView;

        public DashboardViewModel DashboardVM { get; }
        public ProfilesViewModel ProfilesVM { get; }
        public RealTimePreviewViewModel PreviewVM { get; }
        public HardwareViewModel HardwareVM { get; }
        public AdvancedSettingsViewModel SettingsVM { get; }
        public PluginsViewModel PluginsVM { get; }

        public object CurrentView
        {
            get => _currentView;
            set => SetField(ref _currentView, value);
        }

        public MainViewModel(
            DashboardViewModel dashboardVM,
            ProfilesViewModel profilesVM,
            RealTimePreviewViewModel previewVM,
            HardwareViewModel hardwareVM,
            AdvancedSettingsViewModel settingsVM,
            PluginsViewModel pluginsVM)
        {
            DashboardVM = dashboardVM;
            ProfilesVM = profilesVM;
            PreviewVM = previewVM;
            HardwareVM = hardwareVM;
            SettingsVM = settingsVM;
            PluginsVM = pluginsVM;

            _currentView = DashboardVM;
        }

        public void NavigateTo(string viewName)
        {
            CurrentView = viewName switch
            {
                "Dashboard" => DashboardVM,
                "Profiles" => ProfilesVM,
                "Preview" => PreviewVM,
                "Hardware" => HardwareVM,
                "Settings" => SettingsVM,
                "Plugins" => PluginsVM,
                _ => DashboardVM
            };
        }
    }
}
