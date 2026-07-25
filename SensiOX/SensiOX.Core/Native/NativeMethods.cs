using System;
using System.Runtime.InteropServices;

namespace SensiOX.Core.Native
{
    public static class NativeMethods
    {
        public const uint SPI_GETMOUSESPEED = 0x0070;
        public const uint SPI_SETMOUSESPEED = 0x0071;
        public const uint SPI_GETMOUSE = 0x0003;
        public const uint SPI_SETMOUSE = 0x0004;
        public const uint SPIF_UPDATEINIFILE = 0x01;
        public const uint SPIF_SENDCHANGE = 0x02;

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_LAYERED = 0x00080000;

        public const int WM_HOTKEY = 0x0312;
        public const int WM_INPUT = 0x00FF;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_SHOWWINDOW = 0x0040;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SystemParametersInfo(
            uint uiAction,
            uint uiParam,
            IntPtr pvParam,
            uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SystemParametersInfo(
            uint uiAction,
            uint uiParam,
            ref int pvParam,
            uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SystemParametersInfo(
            uint uiAction,
            uint uiParam,
            [In, Out] int[] pvParam,
            uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        /// <summary>
        /// Gets current Windows Mouse Speed (1 to 20).
        /// </summary>
        public static int GetWindowsMouseSpeed()
        {
            int speed = 10;
            try
            {
                SystemParametersInfo(SPI_GETMOUSESPEED, 0, ref speed, 0);
            }
            catch
            {
            }
            return speed;
        }

        /// <summary>
        /// Sets Windows Mouse Speed (1 to 20).
        /// </summary>
        public static bool SetWindowsMouseSpeed(int speed)
        {
            if (speed < 1) speed = 1;
            if (speed > 20) speed = 20;

            return SystemParametersInfo(SPI_SETMOUSESPEED, 0, (IntPtr)speed, 0);
        }

        /// <summary>
        /// Gets Windows Mouse Acceleration status (Enhance Pointer Precision).
        /// </summary>
        public static bool GetMouseAccelerationEnabled()
        {
            int[] mouseParams = new int[3];
            if (SystemParametersInfo(SPI_GETMOUSE, 0, mouseParams, 0))
            {
                return mouseParams[2] != 0;
            }
            return false;
        }

        /// <summary>
        /// Sets Windows Mouse Acceleration status (Enhance Pointer Precision).
        /// </summary>
        public static bool SetMouseAccelerationEnabled(bool enable)
        {
            int[] mouseParams = new int[3];
            if (SystemParametersInfo(SPI_GETMOUSE, 0, mouseParams, 0))
            {
                mouseParams[2] = enable ? 1 : 0;
                return SystemParametersInfo(SPI_SETMOUSE, 0, mouseParams, 0);
            }
            return false;
        }
    }
}
