using System;

namespace SensiOX.Core.Models
{
    public class MouseDevice
    {
        public string DeviceId { get; set; } = "HID_GENERIC_MOUSE";
        public string DeviceName { get; set; } = "Generic Gaming Mouse";
        public string Vendor { get; set; } = "Universal";
        public ushort VendorId { get; set; } = 0x0000;
        public ushort ProductId { get; set; } = 0x0000;
        public string FirmwareVersion { get; set; } = "v1.0.0";
        public int BatteryPercentage { get; set; } = 100;
        public string ConnectionType { get; set; } = "USB Wired"; // USB Wired, 2.4GHz Wireless, Bluetooth
        public int CurrentPollingRateHz { get; set; } = 1000;
        public int CurrentDpi { get; set; } = 800;
        public bool IsConnected { get; set; } = true;
        public bool SupportsOfficialSdk { get; set; } = false;
        public string SdkName { get; set; } = "Windows HID Fallback";
    }

    public class GameProcess
    {
        public string GameTitle { get; set; } = string.Empty;
        public string ExecutableName { get; set; } = string.Empty; // e.g. cs2.exe
        public string AssociatedProfileId { get; set; } = string.Empty;
        public bool AutoSwitchEnabled { get; set; } = true;
        public string IconPath { get; set; } = string.Empty;
    }

    public class AdvancedSettings
    {
        public int DebounceTimeMs { get; set; } = 4;
        public int ScrollSensitivity { get; set; } = 3;
        public bool HorizontalScrollEnabled { get; set; } = false;
        public bool PointerPrecisionEnabled { get; set; } = false;
        public int AngleCorrectionDegree { get; set; } = 0;
        public double LiftOffDistance { get; set; } = 1.0;
        public int ClickLatencyMs { get; set; } = 1;
        public bool MotionSyncEnabled { get; set; } = true;
        public int SleepTimerMinutes { get; set; } = 15;
    }
}
