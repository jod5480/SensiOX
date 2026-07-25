using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SensiOX.Core.Models;

namespace SensiOX.Core.Interfaces
{
    public interface IProfileRepository
    {
        Task<List<DpiProfile>> GetAllProfilesAsync();
        Task<DpiProfile?> GetProfileByIdAsync(string id);
        Task<DpiProfile> CreateProfileAsync(DpiProfile profile);
        Task<bool> UpdateProfileAsync(DpiProfile profile);
        Task<bool> DeleteProfileAsync(string id);
        Task<DpiProfile> DuplicateProfileAsync(string id);
        Task<string> ExportProfilesToJsonAsync();
        Task<bool> ImportProfilesFromJsonAsync(string jsonContent);
        
        Task<SensitivityProfile?> GetSensitivityProfileByGameAsync(string gameExecutable);
        Task SaveSensitivityProfileAsync(SensitivityProfile sensitivityProfile);
    }

    public interface IDeviceService
    {
        Task<List<MouseDevice>> GetConnectedDevicesAsync();
        Task<MouseDevice?> GetActiveDeviceAsync();
        Task<bool> SetDeviceDpiAsync(string deviceId, int dpi);
        Task<bool> SetDevicePollingRateAsync(string deviceId, int pollingRateHz);
    }

    public interface IProcessMonitorService
    {
        event EventHandler<string> GameProcessStarted;
        event EventHandler<string> GameProcessStopped;

        void StartMonitoring();
        void StopMonitoring();
        void RegisterGameMapping(string executableName, string profileId);
        void UnregisterGameMapping(string executableName);
        string? GetActiveGameExecutable();
    }

    public interface IHotkeyService
    {
        event EventHandler<int> HotkeyTriggered;

        bool RegisterHotkey(int hotkeyId, uint modifiers, uint key);
        bool UnregisterHotkey(int hotkeyId);
        void BindProfileToHotkey(int hotkeyId, string profileId);
    }

    public interface IOverlayService
    {
        bool IsOverlayVisible { get; }
        void ShowOverlay();
        void HideOverlay();
        void ToggleOverlay();
    }

    public interface IOsdService
    {
        void ShowNotification(string profileName, int dpi, int pollingRate);
    }
}
