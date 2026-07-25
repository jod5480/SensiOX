using System;
using System.Threading.Tasks;
using SensiOX.Core.Interfaces;
using SensiOX.Core.Models;
using SensiOX.Core.Native;

namespace SensiOX.UI.ViewModels
{
    public class DashboardViewModel : BaseViewModel
    {
        private readonly IDeviceService _deviceService;
        private readonly IProfileRepository _profileRepository;
        private readonly IProcessMonitorService _processMonitor;

        private string _activeDeviceName = "Pro Gaming Mouse (HID Universal)";
        private int _currentDpi = 800;
        private int _currentPollingRateHz = 1000;
        private string _currentProfileName = "CS2 / Valorant Pro";
        private int _batteryPercentage = 88;
        private int _windowsMouseSpeed = 10;
        private bool _isAccelerationOn = false;
        private string _activeGameTitle = "No Active Game (Desktop)";

        public string ActiveDeviceName { get => _activeDeviceName; set => SetField(ref _activeDeviceName, value); }
        public int CurrentDpi { get => _currentDpi; set => SetField(ref _currentDpi, value); }
        public int CurrentPollingRateHz { get => _currentPollingRateHz; set => SetField(ref _currentPollingRateHz, value); }
        public string CurrentProfileName { get => _currentProfileName; set => SetField(ref _currentProfileName, value); }
        public int BatteryPercentage { get => _batteryPercentage; set => SetField(ref _batteryPercentage, value); }
        public int WindowsMouseSpeed { get => _windowsMouseSpeed; set => SetField(ref _windowsMouseSpeed, value); }
        public bool IsAccelerationOn { get => _isAccelerationOn; set => SetField(ref _isAccelerationOn, value); }
        public string ActiveGameTitle { get => _activeGameTitle; set => SetField(ref _activeGameTitle, value); }

        public DashboardViewModel(IDeviceService deviceService, IProfileRepository profileRepository, IProcessMonitorService processMonitor)
        {
            _deviceService = deviceService;
            _profileRepository = profileRepository;
            _processMonitor = processMonitor;

            RefreshOsSettings();
        }

        public void RefreshOsSettings()
        {
            WindowsMouseSpeed = NativeMethods.GetWindowsMouseSpeed();
            IsAccelerationOn = NativeMethods.GetMouseAccelerationEnabled();
        }

        public void SetWindowsSpeed(int newSpeed)
        {
            if (NativeMethods.SetWindowsMouseSpeed(newSpeed))
            {
                WindowsMouseSpeed = newSpeed;
            }
        }

        public void ToggleAcceleration(bool enable)
        {
            if (NativeMethods.SetMouseAccelerationEnabled(enable))
            {
                IsAccelerationOn = enable;
            }
        }
    }
}
