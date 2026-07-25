using System;
using System.Collections.Concurrent;
using SensiOX.Core.Interfaces;
using SensiOX.Core.Native;

namespace SensiOX.Services.Hotkeys
{
    public class HotkeyService : IHotkeyService
    {
        public event EventHandler<int>? HotkeyTriggered;

        private readonly ConcurrentDictionary<int, string> _hotkeyProfileBindings = new();
        private IntPtr _windowHandle = IntPtr.Zero;

        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;

        public const int HOTKEY_OVERLAY_ID = 9000;
        public const int HOTKEY_PROFILE_1 = 9001;
        public const int HOTKEY_PROFILE_2 = 9002;
        public const int HOTKEY_PROFILE_3 = 9003;

        public void SetWindowHandle(IntPtr hWnd)
        {
            _windowHandle = hWnd;
        }

        public bool RegisterHotkey(int hotkeyId, uint modifiers, uint key)
        {
            if (_windowHandle != IntPtr.Zero)
            {
                return NativeMethods.RegisterHotKey(_windowHandle, hotkeyId, modifiers, key);
            }
            return false;
        }

        public bool UnregisterHotkey(int hotkeyId)
        {
            if (_windowHandle != IntPtr.Zero)
            {
                return NativeMethods.UnregisterHotKey(_windowHandle, hotkeyId);
            }
            return false;
        }

        public void BindProfileToHotkey(int hotkeyId, string profileId)
        {
            _hotkeyProfileBindings[hotkeyId] = profileId;
        }

        public void RaiseHotkeyTriggered(int hotkeyId)
        {
            HotkeyTriggered?.Invoke(this, hotkeyId);
        }

        public string? GetBoundProfileId(int hotkeyId)
        {
            _hotkeyProfileBindings.TryGetValue(hotkeyId, out var id);
            return id;
        }
    }
}
