using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using SensiOX.Core.Interfaces;
using SensiOX.Core.Native;

namespace SensiOX.Overlay
{
    /// <summary>
    /// Lightweight non-focus-stealing transparent overlay window working over DirectX / Vulkan / OpenGL games.
    /// </summary>
    public class OverlayWindow : Window, IOverlayService
    {
        private DispatcherTimer? _autoHideTimer;
        private TextBlock _dpiText = null!;
        private TextBlock _pollingText = null!;
        private TextBlock _profileText = null!;

        public bool IsOverlayVisible => Visibility == Visibility.Visible;

        public OverlayWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = true;
            Width = 340;
            Height = 220;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = SystemParameters.PrimaryScreenWidth - 360;
            Top = 60;

            Content = BuildOverlayUI();

            _autoHideTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(6)
            };
            _autoHideTimer.Tick += (s, e) => HideOverlay();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            var helper = new WindowInteropHelper(this);
            int currentExStyle = NativeMethods.GetWindowLong(helper.Handle, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(helper.Handle, NativeMethods.GWL_EXSTYLE,
                currentExStyle | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOPMOST);

            NativeMethods.SetWindowPos(helper.Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);
        }

        private UIElement BuildOverlayUI()
        {
            var grid = new Grid { Margin = new Thickness(16) };
            
            var cardBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(235, 20, 10, 42)),
                CornerRadius = new CornerRadius(14),
                BorderBrush = new SolidColorBrush(Color.FromArgb(180, 192, 132, 252)),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(16),
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(168, 85, 247),
                    BlurRadius = 18,
                    ShadowDepth = 2,
                    Opacity = 0.5
                }
            };

            var stack = new StackPanel();

            var header = new TextBlock
            {
                Text = "⚡ SensiOX Overlay",
                Foreground = new SolidColorBrush(Color.FromRgb(192, 132, 252)),
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 12),
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 8, Opacity = 0.8 }
            };

            _dpiText = new TextBlock
            {
                Text = "Active DPI: 1600 DPI",
                Foreground = Brushes.White,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4)
            };

            _pollingText = new TextBlock
            {
                Text = "Polling Rate: 1000 Hz",
                Foreground = new SolidColorBrush(Color.FromRgb(236, 72, 153)),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4)
            };

            _profileText = new TextBlock
            {
                Text = "Active Profile: FiveM / GTA V Tactical",
                Foreground = new SolidColorBrush(Color.FromRgb(196, 181, 253)),
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 12)
            };

            var hintText = new TextBlock
            {
                Text = "Press ALT + M to toggle",
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 11,
                FontStyle = FontStyles.Italic
            };

            stack.Children.Add(header);
            stack.Children.Add(_dpiText);
            stack.Children.Add(_pollingText);
            stack.Children.Add(_profileText);
            stack.Children.Add(hintText);

            cardBorder.Child = stack;
            grid.Children.Add(cardBorder);

            return grid;
        }

        public void UpdateOverlayInfo(string profileName, int dpi, int pollingRate)
        {
            Dispatcher.Invoke(() =>
            {
                _profileText.Text = $"Active Profile: {profileName}";
                _dpiText.Text = $"Active DPI: {dpi} DPI";
                _pollingText.Text = $"Polling Rate: {pollingRate} Hz";
            });
        }

        public void ShowOverlay()
        {
            Dispatcher.Invoke(() =>
            {
                Show();
                var helper = new WindowInteropHelper(this);
                if (helper.Handle != IntPtr.Zero)
                {
                    NativeMethods.SetWindowPos(helper.Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);
                }
                _autoHideTimer?.Stop();
                _autoHideTimer?.Start();
            });
        }

        public void HideOverlay()
        {
            Dispatcher.Invoke(() =>
            {
                _autoHideTimer?.Stop();
                Hide();
            });
        }

        public void ToggleOverlay()
        {
            if (IsOverlayVisible) HideOverlay();
            else ShowOverlay();
        }
    }
}
