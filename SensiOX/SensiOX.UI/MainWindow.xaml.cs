using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using SensiOX.Core.Interfaces;
using SensiOX.Core.Models;
using SensiOX.Core.Native;
using SensiOX.Devices.Services;
using SensiOX.Overlay;
using SensiOX.Profiles.Data;
using SensiOX.Services.Hotkeys;
using SensiOX.Services.OSD;
using SensiOX.Services.Process;
using SensiOX.UI.ViewModels;

namespace SensiOX.UI
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _mainViewModel;
        private readonly OverlayWindow _overlayWindow;
        private readonly HotkeyService _hotkeyService;
        private readonly OsdNotificationService _osdService;
        private readonly ProcessMonitorService _processMonitor;
        private readonly ProfileRepository _profileRepository;

        private ContentControl _mainContentHost = null!;
        private StackPanel _profilesListStack = null!;
        private ScrollViewer? _profilesListScroll;
        private ScrollViewer? _mainOuterScroll;
        private StackPanel _profileEditorStack = null!;
        private DispatcherTimer? _graphAnimationTimer;
        private Polyline? _livePolyline;
        private TextBlock? _txtVelocity;
        private TextBlock? _txtLatency;
        private double _animPhase = 0;

        // Figma-style Purple & Black Palette Brushes
        private static readonly Brush WindowBgBrush = new LinearGradientBrush(
            Color.FromRgb(7, 4, 13),
            Color.FromRgb(18, 8, 38),
            new Point(0, 0),
            new Point(1, 1));
            
        private static readonly SolidColorBrush GlassSurfaceBrush = new SolidColorBrush(Color.FromArgb(115, 26, 12, 52));
        private static readonly SolidColorBrush GlassBorderBrush = new SolidColorBrush(Color.FromArgb(85, 168, 85, 247));
        private static readonly SolidColorBrush GlassBorderGlowBrush = new SolidColorBrush(Color.FromArgb(160, 192, 132, 252));
        private static readonly SolidColorBrush AccentPurpleBrush = new SolidColorBrush(Color.FromRgb(168, 85, 247));
        private static readonly SolidColorBrush AccentPurpleGlowBrush = new SolidColorBrush(Color.FromRgb(192, 132, 252));
        private static readonly SolidColorBrush AccentMagentaBrush = new SolidColorBrush(Color.FromRgb(236, 72, 153));
        private static readonly SolidColorBrush TextSecondaryBrush = new SolidColorBrush(Color.FromRgb(196, 181, 253));
        private static readonly SolidColorBrush TextMutedBrush = new SolidColorBrush(Color.FromRgb(156, 163, 175));
        private static readonly SolidColorBrush FigmaInputBgBrush = new SolidColorBrush(Color.FromArgb(120, 38, 18, 72));

        private Point _lastMousePos;
        private long _lastMouseTicks;
        private double _realHardwareVelCountsPerMs = 0;
        private double _realHardwareLatencyMs = 1.0;

        public MainWindow()
        {
            Title = "SensiOX - Universal Gaming Mouse Tuning Utility";
            Height = 760;
            Width = 1180;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = WindowBgBrush;

            this.PreviewMouseMove += (s, e) =>
            {
                Point curPos = e.GetPosition(this);
                long curTicks = System.Diagnostics.Stopwatch.GetTimestamp();
                
                if (_lastMouseTicks > 0)
                {
                    double dtMs = (curTicks - _lastMouseTicks) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                    if (dtMs > 0.1)
                    {
                        double dx = curPos.X - _lastMousePos.X;
                        double dy = curPos.Y - _lastMousePos.Y;
                        double distPx = Math.Sqrt(dx * dx + dy * dy);
                        
                        double rawVel = (distPx / dtMs) * 3.8;
                        _realHardwareVelCountsPerMs = _realHardwareVelCountsPerMs * 0.65 + rawVel * 0.35;
                        _realHardwareLatencyMs = _realHardwareLatencyMs * 0.85 + dtMs * 0.15;
                        
                        _lastMouseTicks = curTicks;
                        _lastMousePos = curPos;
                    }
                }
                else
                {
                    _lastMouseTicks = curTicks;
                    _lastMousePos = curPos;
                }
            };

            _profileRepository = new ProfileRepository();
            var deviceService = new DeviceDetectionService();
            _processMonitor = new ProcessMonitorService();
            _hotkeyService = new HotkeyService();
            _osdService = new OsdNotificationService();
            _overlayWindow = new OverlayWindow();

            var dashboardVM = new DashboardViewModel(deviceService, _profileRepository, _processMonitor);
            var profilesVM = new ProfilesViewModel(_profileRepository);
            var previewVM = new RealTimePreviewViewModel();
            var hardwareVM = new HardwareViewModel(deviceService);
            var settingsVM = new AdvancedSettingsViewModel();
            var pluginsVM = new PluginsViewModel();

            _mainViewModel = new MainViewModel(dashboardVM, profilesVM, previewVM, hardwareVM, settingsVM, pluginsVM);
            DataContext = _mainViewModel;

            Content = BuildMainUI();

            _processMonitor.GameProcessStarted += ProcessMonitor_GameProcessStarted;
            _processMonitor.GameProcessStopped += ProcessMonitor_GameProcessStopped;
            _processMonitor.StartMonitoring();

            if (profilesVM.SelectedProfile != null)
            {
                ApplyProfileToSystem(profilesVM.SelectedProfile);
            }

            NavigateToView("Dashboard");
        }

        private DropShadowEffect CreatePurpleGlowEffect(double blurRadius = 14, double opacity = 0.3)
        {
            return new DropShadowEffect
            {
                Color = Color.FromRgb(168, 85, 247),
                BlurRadius = blurRadius,
                ShadowDepth = 2,
                Opacity = opacity,
                Direction = 270
            };
        }

        private Border CreateGlassCard(CornerRadius? radius = null)
        {
            return new Border
            {
                Background = GlassSurfaceBrush,
                BorderBrush = GlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = radius ?? new CornerRadius(14),
                Effect = CreatePurpleGlowEffect(16, 0.22)
            };
        }

        private UIElement BuildMainUI()
        {
            var rootGrid = new Grid { Margin = new Thickness(16) };
            rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) });
            rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Sidebar Glass Panel
            var sidebar = CreateGlassCard(new CornerRadius(16));
            sidebar.Margin = new Thickness(0, 0, 16, 0);
            sidebar.Padding = new Thickness(16);

            var sidebarDock = new DockPanel();

            // Header Logo
            var logoStack = new StackPanel { Margin = new Thickness(4, 12, 0, 28) };
            var logoRow = new StackPanel { Orientation = Orientation.Horizontal };
            var lightningTxt = new TextBlock
            {
                Text = "⚡",
                FontSize = 24,
                Foreground = AccentPurpleGlowBrush,
                Margin = new Thickness(0, 0, 8, 0),
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 12, ShadowDepth = 0, Opacity = 0.8 }
            };
            logoRow.Children.Add(lightningTxt);
            logoRow.Children.Add(new TextBlock { Text = "SensiOX", FontSize = 22, FontWeight = FontWeights.Bold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center });
            logoStack.Children.Add(logoRow);
            logoStack.Children.Add(new TextBlock { Text = "PRO GAMING ENGINE", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = AccentPurpleGlowBrush, Margin = new Thickness(32, 2, 0, 0) });

            DockPanel.SetDock(logoStack, Dock.Top);
            sidebarDock.Children.Add(logoStack);

            // Footer Quick Overlay Glass Card
            var footerBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(90, 45, 21, 84)),
                BorderBrush = GlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 16, 0, 4)
            };
            var footerStack = new StackPanel();
            footerStack.Children.Add(new TextBlock { Text = "QUICK OVERLAY", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = TextSecondaryBrush });
            footerStack.Children.Add(new TextBlock { Text = "ALT + M", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = AccentPurpleGlowBrush, Margin = new Thickness(0, 4, 0, 10) });
            
            var btnOverlay = new Button
            {
                Content = "Toggle Overlay",
                Background = AccentPurpleBrush,
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(12, 8, 12, 8),
                BorderThickness = new Thickness(0),
                Effect = CreatePurpleGlowEffect(12, 0.5)
            };
            btnOverlay.Click += (s, e) => _overlayWindow.ToggleOverlay();
            footerStack.Children.Add(btnOverlay);

            footerBorder.Child = footerStack;
            DockPanel.SetDock(footerBorder, Dock.Bottom);
            sidebarDock.Children.Add(footerBorder);

            // Nav Items
            var navStack = new StackPanel();
            navStack.Children.Add(CreateNavButton("🏠 Dashboard", "Dashboard"));
            navStack.Children.Add(CreateNavButton("🎯 DPI Profiles", "Profiles"));
            navStack.Children.Add(CreateNavButton("📈 Real-Time Preview", "Preview"));
            navStack.Children.Add(CreateNavButton("🖱 Hardware Specs", "Hardware"));
            navStack.Children.Add(CreateNavButton("⚙ Advanced Settings", "Settings"));
            navStack.Children.Add(CreateNavButton("🔌 Plugins & SDK", "Plugins"));

            sidebarDock.Children.Add(navStack);
            sidebar.Child = sidebarDock;

            Grid.SetColumn(sidebar, 0);
            rootGrid.Children.Add(sidebar);

            // Main Content Area Glass Panel
            var mainContainer = CreateGlassCard(new CornerRadius(16));
            _mainContentHost = new ContentControl { Margin = new Thickness(8) };
            mainContainer.Child = _mainContentHost;

            Grid.SetColumn(mainContainer, 1);
            rootGrid.Children.Add(mainContainer);

            return rootGrid;
        }

        private Button CreateNavButton(string title, string viewTag)
        {
            var btn = new Button
            {
                Content = title,
                Height = 42,
                Margin = new Thickness(0, 0, 0, 6),
                Background = new SolidColorBrush(Color.FromArgb(60, 40, 20, 75)),
                Foreground = TextSecondaryBrush,
                FontWeight = FontWeights.SemiBold,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(14, 8, 14, 8),
                BorderBrush = GlassBorderBrush,
                BorderThickness = new Thickness(1),
                Tag = viewTag
            };
            btn.Click += (s, e) => NavigateToView(viewTag);
            return btn;
        }

        private void NavigateToView(string viewTag)
        {
            _graphAnimationTimer?.Stop();
            _mainViewModel.NavigateTo(viewTag);

            _mainContentHost.Content = viewTag switch
            {
                "Dashboard" => BuildDashboardUI(_mainViewModel.DashboardVM),
                "Profiles" => BuildProfilesUI(_mainViewModel.ProfilesVM),
                "Preview" => BuildPreviewUI(_mainViewModel.PreviewVM),
                "Hardware" => BuildHardwareUI(_mainViewModel.HardwareVM),
                "Settings" => BuildSettingsUI(_mainViewModel.SettingsVM),
                "Plugins" => BuildPluginsUI(_mainViewModel.PluginsVM),
                _ => BuildDashboardUI(_mainViewModel.DashboardVM)
            };
        }

        private UIElement BuildDashboardUI(DashboardViewModel vm)
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            var stack = new StackPanel { Margin = new Thickness(16) };

            // Header Banner
            var banner = CreateGlassCard(new CornerRadius(14));
            banner.Padding = new Thickness(20);
            banner.Margin = new Thickness(0, 0, 0, 20);

            var bannerGrid = new Grid();
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var bStack = new StackPanel();
            var titleTxt = new TextBlock
            {
                Text = "⚡ SENSIOX DASHBOARD",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = AccentPurpleGlowBrush,
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 10, ShadowDepth = 0, Opacity = 0.6 }
            };
            bStack.Children.Add(titleTxt);
            bStack.Children.Add(new TextBlock { Text = "Universal Hardware & Windows Mouse Sensitivity Control Center", FontSize = 13, Foreground = TextSecondaryBrush, Margin = new Thickness(0, 4, 0, 0) });
            bannerGrid.Children.Add(bStack);

            var statusBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(90, 46, 21, 82)),
                BorderBrush = GlassBorderGlowBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 8, 14, 8),
                VerticalAlignment = VerticalAlignment.Center
            };
            var badgeStack = new StackPanel { Orientation = Orientation.Horizontal };
            badgeStack.Children.Add(new Ellipse { Width = 10, Height = 10, Fill = AccentPurpleGlowBrush, Margin = new Thickness(0, 0, 8, 0), Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 8, Opacity = 0.8 } });
            badgeStack.Children.Add(new TextBlock { Text = "Engine Active & Protected", Foreground = AccentPurpleGlowBrush, FontSize = 12, FontWeight = FontWeights.Bold });
            statusBadge.Child = badgeStack;
            Grid.SetColumn(statusBadge, 1);
            bannerGrid.Children.Add(statusBadge);

            banner.Child = bannerGrid;
            stack.Children.Add(banner);

            // Metrics Grid
            var grid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 20) };
            grid.Children.Add(CreatePurpleCard("ACTIVE MOUSE", vm.ActiveDeviceName, "Status: Connected (2.4GHz)", AccentPurpleGlowBrush));
            grid.Children.Add(CreatePurpleCard("HARDWARE DPI", $"{vm.CurrentDpi} DPI", "Polling: 1000 Hz", AccentPurpleGlowBrush));
            grid.Children.Add(CreatePurpleCard("POLLING FREQUENCY", $"{vm.CurrentPollingRateHz} Hz", "Latency: 0.85 ms", AccentMagentaBrush));
            grid.Children.Add(CreatePurpleCard("ACTIVE PROFILE", vm.CurrentProfileName, "Hotkey: CTRL + 1", Brushes.White));
            grid.Children.Add(CreatePurpleCard("BATTERY STATUS", $"{vm.BatteryPercentage} %", "State: Discharging", AccentPurpleGlowBrush));
            grid.Children.Add(CreatePurpleCard("RUNNING GAME", vm.ActiveGameTitle, "Auto Switcher: Active", AccentMagentaBrush));
            stack.Children.Add(grid);

            // Pointer Control Panel
            var ctrlBorder = CreateGlassCard(new CornerRadius(14));
            ctrlBorder.Padding = new Thickness(20);

            var cStack = new StackPanel();
            cStack.Children.Add(new TextBlock { Text = "WINDOWS MOUSE POINTER CONTROL", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 16) });

            var row = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });

            row.Children.Add(new TextBlock { Text = "Pointer Speed (1-20):", VerticalAlignment = VerticalAlignment.Center, Foreground = TextSecondaryBrush });

            var slider = new Slider { Minimum = 1, Maximum = 20, Value = vm.WindowsMouseSpeed, TickFrequency = 1, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(slider, 1);
            row.Children.Add(slider);

            var valTxt = new TextBlock { Text = vm.WindowsMouseSpeed.ToString(), Foreground = AccentPurpleGlowBrush, FontWeight = FontWeights.Bold, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            slider.ValueChanged += (s, e) =>
            {
                int val = (int)e.NewValue;
                vm.SetWindowsSpeed(val);
                valTxt.Text = val.ToString();
            };
            Grid.SetColumn(valTxt, 2);
            row.Children.Add(valTxt);

            cStack.Children.Add(row);

            // Acceleration Toggle
            var accelChk = new CheckBox
            {
                Content = "Enhance Pointer Precision (Windows Mouse Acceleration)",
                IsChecked = vm.IsAccelerationOn,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 8, 0, 0)
            };
            accelChk.Checked += (s, e) => vm.ToggleAcceleration(true);
            accelChk.Unchecked += (s, e) => vm.ToggleAcceleration(false);
            cStack.Children.Add(accelChk);

            ctrlBorder.Child = cStack;
            stack.Children.Add(ctrlBorder);

            scroll.Content = stack;
            return scroll;
        }

        private Border CreatePurpleCard(string title, string value, string subtitle, Brush valueBrush)
        {
            var border = CreateGlassCard(new CornerRadius(14));
            border.Padding = new Thickness(16);
            border.Margin = new Thickness(0, 0, 12, 12);

            var s = new StackPanel();
            s.Children.Add(new TextBlock { Text = title, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = TextSecondaryBrush });
            
            var valTb = new TextBlock { Text = value, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = valueBrush, Margin = new Thickness(0, 8, 0, 4) };
            if (valueBrush == AccentPurpleGlowBrush || valueBrush == AccentMagentaBrush)
            {
                valTb.Effect = new DropShadowEffect { Color = ((SolidColorBrush)valueBrush).Color, BlurRadius = 10, ShadowDepth = 0, Opacity = 0.6 };
            }
            s.Children.Add(valTb);
            
            s.Children.Add(new TextBlock { Text = subtitle, FontSize = 12, Foreground = TextSecondaryBrush });
            border.Child = s;
            return border;
        }

        // =========================================================================
        // FIGMA-STYLE DPI PROFILE STUDIO
        // =========================================================================
        private UIElement BuildProfilesUI(ProfilesViewModel vm)
        {
            _mainOuterScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            var mainStack = new StackPanel { Margin = new Thickness(16) };
            mainStack.RequestBringIntoView += (s, e) => { e.Handled = true; };

            // Figma Header Studio Bar
            var headerCard = CreateGlassCard(new CornerRadius(14));
            headerCard.Padding = new Thickness(20, 16, 20, 16);
            headerCard.Margin = new Thickness(0, 0, 0, 16);

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var hTitleStack = new StackPanel();
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(new TextBlock
            {
                Text = "🎯 DPI PROFILE STUDIO",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = AccentPurpleGlowBrush,
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 10, Opacity = 0.6 }
            });
            
            var studioPill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(100, 168, 85, 247)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            studioPill.Child = new TextBlock { Text = "FIGMA STUDIO PRO", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brushes.White };
            titleRow.Children.Add(studioPill);

            hTitleStack.Children.Add(titleRow);
            hTitleStack.Children.Add(new TextBlock { Text = "Configure hardware sensitivity stages, polling frequencies, and process bindings", FontSize = 12, Foreground = TextSecondaryBrush, Margin = new Thickness(0, 4, 0, 0) });
            headerGrid.Children.Add(hTitleStack);

            // Action Toolbar
            var actionToolbar = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            
            var btnNew = new Button
            {
                Content = "+ Add New Profile",
                Background = AccentPurpleBrush,
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(14, 8, 14, 8),
                Margin = new Thickness(0, 0, 10, 0),
                BorderThickness = new Thickness(0),
                Effect = CreatePurpleGlowEffect(12, 0.4)
            };
            btnNew.Click += async (s, e) =>
            {
                await vm.CreateNewProfileAsync("Tactical Gaming Profile", 1600, 1000);
                RefreshProfileEditor(vm);
            };
            actionToolbar.Children.Add(btnNew);

            var btnExport = new Button
            {
                Content = "Export JSON",
                Background = GlassSurfaceBrush,
                Foreground = TextSecondaryBrush,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(12, 8, 12, 8),
                BorderBrush = GlassBorderBrush,
                BorderThickness = new Thickness(1)
            };
            btnExport.Click += async (s, e) =>
            {
                string json = await _profileRepository.ExportProfilesToJsonAsync();
                File.WriteAllText("profiles_export.json", json);
                MessageBox.Show("Profiles exported successfully to profiles_export.json!", "SensiOX Export", MessageBoxButton.OK, MessageBoxImage.Information);
            };
            actionToolbar.Children.Add(btnExport);

            Grid.SetColumn(actionToolbar, 1);
            headerGrid.Children.Add(actionToolbar);

            headerCard.Child = headerGrid;
            mainStack.Children.Add(headerCard);

            // Studio Main Body Grid (Left Cards List + Right Figma Inspector)
            var studioGrid = new Grid();
            studioGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
            studioGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left Sidebar Glass Panel (Clean Grid Architecture)
            var listBorder = CreateGlassCard(new CornerRadius(14));
            listBorder.Padding = new Thickness(14);
            listBorder.Margin = new Thickness(0, 0, 16, 0);

            var sidebarGrid = new Grid();
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Row 0: Sidebar Header & Search Box & Column Header
            var sbHeader = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            
            var sbTitleRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            sbTitleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sbTitleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            
            sbTitleRow.Children.Add(new TextBlock { Text = "SAVED PROFILES", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = TextSecondaryBrush, VerticalAlignment = VerticalAlignment.Center });
            
            var countPill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(90, 168, 85, 247)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2, 8, 2)
            };
            countPill.Child = new TextBlock { Text = $"{vm.Profiles.Count} PROFILES", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = AccentPurpleGlowBrush };
            Grid.SetColumn(countPill, 1);
            sbTitleRow.Children.Add(countPill);
            sbHeader.Children.Add(sbTitleRow);

            // Clean Search Field
            var searchBox = new TextBox
            {
                Text = "🔍 Search profiles...",
                Background = FigmaInputBgBrush,
                Foreground = TextMutedBrush,
                BorderBrush = GlassBorderBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 6, 10, 6),
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 10)
            };
            searchBox.GotFocus += (s, e) =>
            {
                if (searchBox.Text == "🔍 Search profiles...")
                {
                    searchBox.Text = "";
                    searchBox.Foreground = Brushes.White;
                }
            };
            searchBox.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(searchBox.Text))
                {
                    searchBox.Text = "🔍 Search profiles...";
                    searchBox.Foreground = TextMutedBrush;
                }
            };
            sbHeader.Children.Add(searchBox);

            // Clean Column Headers Bar
            var colHeaders = new Grid { Margin = new Thickness(10, 4, 10, 6) };
            colHeaders.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            colHeaders.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(65) });
            colHeaders.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });

            colHeaders.Children.Add(new TextBlock { Text = "PROFILE NAME", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = TextMutedBrush });
            
            var dpiCol = new TextBlock { Text = "DPI", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = TextMutedBrush, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetColumn(dpiCol, 1);
            colHeaders.Children.Add(dpiCol);

            var pollCol = new TextBlock { Text = "RATE", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = TextMutedBrush, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetColumn(pollCol, 2);
            colHeaders.Children.Add(pollCol);

            sbHeader.Children.Add(colHeaders);
            
            Grid.SetRow(sbHeader, 0);
            sidebarGrid.Children.Add(sbHeader);

            // Row 1: Profile List Items
            _profilesListStack = new StackPanel();
            RenderProfilesList(vm);
            
            _profilesListScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            _profilesListScroll.Content = _profilesListStack;
            
            Grid.SetRow(_profilesListScroll, 1);
            sidebarGrid.Children.Add(_profilesListScroll);

            listBorder.Child = sidebarGrid;
            Grid.SetColumn(listBorder, 0);
            studioGrid.Children.Add(listBorder);

            // Right Inspector Glass Panel
            var editBorder = CreateGlassCard(new CornerRadius(14));
            editBorder.Padding = new Thickness(24);

            _profileEditorStack = new StackPanel();
            RenderProfileEditor(vm);
            editBorder.Child = _profileEditorStack;

            Grid.SetColumn(editBorder, 1);
            studioGrid.Children.Add(editBorder);

            mainStack.Children.Add(studioGrid);

            _mainOuterScroll.Content = mainStack;
            return _mainOuterScroll;
        }

        private void ApplyProfileToSystem(DpiProfile p)
        {
            int dynamicSpeedNotch = (int)Math.Round(10.0 * ((double)p.Dpi / 800.0));
            if (dynamicSpeedNotch < 1) dynamicSpeedNotch = 1;
            if (dynamicSpeedNotch > 20) dynamicSpeedNotch = 20;

            p.WindowsPointerSpeed = dynamicSpeedNotch;

            NativeMethods.SetWindowsMouseSpeed(dynamicSpeedNotch);
            NativeMethods.SetMouseAccelerationEnabled(p.MouseAcceleration);

            _mainViewModel.DashboardVM.CurrentDpi = p.Dpi;
            _mainViewModel.DashboardVM.CurrentPollingRateHz = p.PollingRateHz;
            _mainViewModel.DashboardVM.CurrentProfileName = p.Name;
            _mainViewModel.DashboardVM.WindowsMouseSpeed = dynamicSpeedNotch;
            _mainViewModel.DashboardVM.IsAccelerationOn = p.MouseAcceleration;

            _overlayWindow.UpdateOverlayInfo(p.Name, p.Dpi, p.PollingRateHz);
        }

        private void RefreshProfileEditor(ProfilesViewModel vm)
        {
            UpdateProfilesListSelectionVisuals(vm);
            RenderProfileEditor(vm);
        }

        private void UpdateProfilesListSelectionVisuals(ProfilesViewModel vm)
        {
            foreach (var child in _profilesListStack.Children)
            {
                if (child is Border card && card.Tag is string profId)
                {
                    var matchingProf = vm.Profiles.FirstOrDefault(p => p.Id == profId);
                    bool isSelected = vm.SelectedProfile?.Id == profId;
                    card.Background = new SolidColorBrush(isSelected ? Color.FromArgb(170, 58, 26, 108) : Color.FromArgb(60, 26, 12, 50));
                    card.BorderBrush = isSelected ? AccentPurpleGlowBrush : GlassBorderBrush;
                    card.Effect = isSelected ? CreatePurpleGlowEffect(10, 0.4) : null;

                    if (card.Child is Grid rowGrid)
                    {
                        if (rowGrid.Children.Count > 0 && rowGrid.Children[0] is Border indicator)
                        {
                            indicator.Background = isSelected ? AccentPurpleGlowBrush : Brushes.Transparent;
                        }
                        if (matchingProf != null && rowGrid.Children.Count >= 4)
                        {
                            if (rowGrid.Children[1] is StackPanel nameStack && nameStack.Children.Count > 0 && nameStack.Children[0] is TextBlock nameTxt)
                            {
                                string icon = matchingProf.Name.Contains("Desktop") ? "💻" : (matchingProf.Name.Contains("FiveM") ? "🎯" : "🎮");
                                nameTxt.Text = $"{icon} {matchingProf.Name}";
                            }
                            if (rowGrid.Children[2] is TextBlock dpiTxt)
                            {
                                dpiTxt.Text = $"{matchingProf.Dpi}";
                            }
                            if (rowGrid.Children[3] is TextBlock rateTxt)
                            {
                                rateTxt.Text = $"{matchingProf.PollingRateHz}H";
                            }
                        }
                    }
                }
            }
        }

        private void RenderProfilesList(ProfilesViewModel vm)
        {
            double prevOffset = _profilesListScroll?.VerticalOffset ?? 0;
            _profilesListStack.Children.Clear();
            foreach (var p in vm.Profiles)
            {
                bool isSelected = vm.SelectedProfile?.Id == p.Id;
                
                var card = new Border
                {
                    Tag = p.Id,
                    Background = new SolidColorBrush(isSelected ? Color.FromArgb(170, 58, 26, 108) : Color.FromArgb(60, 26, 12, 50)),
                    BorderBrush = isSelected ? AccentPurpleGlowBrush : GlassBorderBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 6),
                    Cursor = System.Windows.Input.Cursors.Hand,
                    Effect = isSelected ? CreatePurpleGlowEffect(10, 0.4) : null
                };

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(65) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });

                // Left Active Indicator Strip
                var indicator = new Border
                {
                    Width = 3,
                    Height = 16,
                    CornerRadius = new CornerRadius(2),
                    Background = isSelected ? AccentPurpleGlowBrush : Brushes.Transparent,
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                rowGrid.Children.Add(indicator);

                // Column 1: Profile Icon + Name
                var nameStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                string icon = p.Name.Contains("Desktop") ? "💻" : (p.Name.Contains("FiveM") ? "🎯" : "🎮");
                nameStack.Children.Add(new TextBlock { Text = $"{icon} {p.Name}", FontWeight = FontWeights.Bold, FontSize = 12, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis });
                Grid.SetColumn(nameStack, 1);
                rowGrid.Children.Add(nameStack);

                // Column 2: DPI Value
                var dpiTxt = new TextBlock
                {
                    Text = $"{p.Dpi}",
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Foreground = AccentPurpleGlowBrush,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(dpiTxt, 2);
                rowGrid.Children.Add(dpiTxt);

                // Column 3: Polling Rate
                var rateTxt = new TextBlock
                {
                    Text = $"{p.PollingRateHz}H",
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Foreground = AccentMagentaBrush,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(rateTxt, 3);
                rowGrid.Children.Add(rateTxt);

                card.Child = rowGrid;

                var targetProf = p;
                card.MouseDown += (s, e) =>
                {
                    double currentOuterOffset = _mainOuterScroll?.VerticalOffset ?? 0;
                    vm.SelectedProfile = targetProf;
                    ApplyProfileToSystem(targetProf);
                    UpdateProfilesListSelectionVisuals(vm);
                    RenderProfileEditor(vm);
                    if (_mainOuterScroll != null && currentOuterOffset > 0)
                    {
                        _mainOuterScroll.ScrollToVerticalOffset(currentOuterOffset);
                    }
                };

                _profilesListStack.Children.Add(card);
            }

            if (_profilesListScroll != null && prevOffset > 0)
            {
                _profilesListScroll.ScrollToVerticalOffset(prevOffset);
            }
        }

        private void RenderProfileEditor(ProfilesViewModel vm)
        {
            _profileEditorStack.Children.Clear();

            var p = vm.SelectedProfile;
            if (p == null) return;

            // Inspector Header
            var inspHeader = new StackPanel { Margin = new Thickness(0, 0, 0, 20) };
            var inspTitleRow = new StackPanel { Orientation = Orientation.Horizontal };
            inspTitleRow.Children.Add(new TextBlock { Text = "PROFILE INSPECTOR", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
            
            var activePill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(100, 192, 132, 252)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            activePill.Child = new TextBlock { Text = "LIVE ACTIVE", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = AccentPurpleGlowBrush };
            inspTitleRow.Children.Add(activePill);

            inspHeader.Children.Add(inspTitleRow);
            inspHeader.Children.Add(new TextBlock { Text = "Fine-tune DPI stages, hardware polling rate, and pointer speed matrix", FontSize = 12, Foreground = TextSecondaryBrush, Margin = new Thickness(0, 4, 0, 0) });
            _profileEditorStack.Children.Add(inspHeader);

            // Card 1: Profile Identity Input
            var cardIdent = CreateGlassCard(new CornerRadius(12));
            cardIdent.Padding = new Thickness(16);
            cardIdent.Margin = new Thickness(0, 0, 0, 16);

            var identStack = new StackPanel();
            identStack.Children.Add(new TextBlock { Text = "PROFILE NAME", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = TextSecondaryBrush, Margin = new Thickness(0, 0, 0, 8) });

            var nameBox = new TextBox
            {
                Text = p.Name,
                Background = FigmaInputBgBrush,
                Foreground = Brushes.White,
                BorderBrush = GlassBorderBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 8, 12, 8),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold
            };
            nameBox.LostFocus += async (s, e) =>
            {
                p.Name = nameBox.Text;
                await _profileRepository.UpdateProfileAsync(p);
                ApplyProfileToSystem(p);
                UpdateProfilesListSelectionVisuals(vm);
            };
            identStack.Children.Add(nameBox);
            cardIdent.Child = identStack;
            _profileEditorStack.Children.Add(cardIdent);

            // Card 2: Hardware DPI Stage Tuning (Presets + Slider + Large Display)
            var cardDpi = CreateGlassCard(new CornerRadius(12));
            cardDpi.Padding = new Thickness(16);
            cardDpi.Margin = new Thickness(0, 0, 0, 16);

            var dpiStack = new StackPanel();
            
            // Header Row
            var dpiHeaderRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            dpiHeaderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dpiHeaderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            dpiHeaderRow.Children.Add(new TextBlock { Text = "HARDWARE DPI STAGE", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = TextSecondaryBrush, VerticalAlignment = VerticalAlignment.Center });

            // Display DPI Value
            var dpiValueTxt = new TextBlock
            {
                Text = $"{p.Dpi} DPI",
                FontSize = 26,
                FontWeight = FontWeights.Bold,
                Foreground = AccentPurpleGlowBrush,
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 12, Opacity = 0.7 }
            };
            Grid.SetColumn(dpiValueTxt, 1);
            dpiHeaderRow.Children.Add(dpiValueTxt);

            dpiStack.Children.Add(dpiHeaderRow);

            // Figma Quick Preset Pills Toolbar
            var presetsText = new TextBlock { Text = "Quick Presets:", FontSize = 12, Foreground = TextSecondaryBrush, Margin = new Thickness(0, 0, 0, 8) };
            dpiStack.Children.Add(presetsText);

            var presetsWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
            int[] presetValues = new int[] { 400, 800, 1200, 1600, 2400, 3200, 6400 };
            foreach (int preset in presetValues)
            {
                bool isCurrent = p.Dpi == preset;
                var pBtn = new Button
                {
                    Content = $"{preset} DPI",
                    Background = new SolidColorBrush(isCurrent ? Color.FromRgb(168, 85, 247) : Color.FromArgb(90, 40, 20, 75)),
                    Foreground = Brushes.White,
                    FontWeight = isCurrent ? FontWeights.Bold : FontWeights.SemiBold,
                    FontSize = 12,
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 0, 8, 6),
                    BorderBrush = isCurrent ? AccentPurpleGlowBrush : GlassBorderBrush,
                    BorderThickness = new Thickness(1)
                };
                int targetDpi = preset;
                pBtn.Click += async (s, e) =>
                {
                    p.Dpi = targetDpi;
                    dpiValueTxt.Text = $"{p.Dpi} DPI";
                    await _profileRepository.UpdateProfileAsync(p);
                    ApplyProfileToSystem(p);
                    RefreshProfileEditor(vm);
                };
                presetsWrap.Children.Add(pBtn);
            }
            dpiStack.Children.Add(presetsWrap);

            // Smooth Precision DPI Slider (Lag-Free & Zero Re-render on Drag)
            var dpiSlider = new Slider
            {
                Minimum = 100,
                Maximum = 6400,
                Value = p.Dpi,
                TickFrequency = 50,
                IsSnapToTickEnabled = true,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 4)
            };
            dpiSlider.ValueChanged += (s, e) =>
            {
                int newDpi = (int)e.NewValue;
                p.Dpi = newDpi;
                dpiValueTxt.Text = $"{newDpi} DPI";
                UpdateProfilesListSelectionVisuals(vm);
            };
            dpiSlider.PreviewMouseLeftButtonUp += async (s, e) =>
            {
                await _profileRepository.UpdateProfileAsync(p);
                ApplyProfileToSystem(p);
                UpdateProfilesListSelectionVisuals(vm);
            };
            dpiStack.Children.Add(dpiSlider);

            cardDpi.Child = dpiStack;
            _profileEditorStack.Children.Add(cardDpi);

            // Card 3: Polling Rate Segmented Control
            var cardPoll = CreateGlassCard(new CornerRadius(12));
            cardPoll.Padding = new Thickness(16);
            cardPoll.Margin = new Thickness(0, 0, 0, 16);

            var pollStack = new StackPanel();
            pollStack.Children.Add(new TextBlock { Text = "POLLING RATE FREQUENCY", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = TextSecondaryBrush, Margin = new Thickness(0, 0, 0, 12) });

            var pollWrap = new WrapPanel();
            int[] rates = new int[] { 125, 500, 1000, 2000, 4000, 8000 };
            foreach (int rate in rates)
            {
                bool isCurrentRate = p.PollingRateHz == rate;
                string label = rate >= 1000 ? $"{rate / 1000}K Hz" : $"{rate} Hz";
                if (rate == 1000) label = "1000 Hz (Std)";

                var rBtn = new Button
                {
                    Content = label,
                    Background = new SolidColorBrush(isCurrentRate ? Color.FromRgb(236, 72, 153) : Color.FromArgb(90, 40, 20, 75)),
                    Foreground = Brushes.White,
                    FontWeight = isCurrentRate ? FontWeights.Bold : FontWeights.SemiBold,
                    FontSize = 12,
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 8, 8),
                    BorderBrush = isCurrentRate ? AccentMagentaBrush : GlassBorderBrush,
                    BorderThickness = new Thickness(1)
                };
                int targetRate = rate;
                rBtn.Click += async (s, e) =>
                {
                    p.PollingRateHz = targetRate;
                    await _profileRepository.UpdateProfileAsync(p);
                    ApplyProfileToSystem(p);
                    RefreshProfileEditor(vm);
                };
                pollWrap.Children.Add(rBtn);
            }
            pollStack.Children.Add(pollWrap);
            cardPoll.Child = pollStack;
            _profileEditorStack.Children.Add(cardPoll);

            // Card 4: Windows Speed & Precision Matrix
            var cardWin = CreateGlassCard(new CornerRadius(12));
            cardWin.Padding = new Thickness(16);
            cardWin.Margin = new Thickness(0, 0, 0, 20);

            var winStack = new StackPanel();
            winStack.Children.Add(new TextBlock { Text = "WINDOWS POINTER MATRIX & ACCELERATION", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = TextSecondaryBrush, Margin = new Thickness(0, 0, 0, 12) });

            var winRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            winRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            winRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            winRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });

            winRow.Children.Add(new TextBlock { Text = "Pointer Notch (1-20):", VerticalAlignment = VerticalAlignment.Center, Foreground = TextSecondaryBrush });

            var winSlider = new Slider { Minimum = 1, Maximum = 20, Value = p.WindowsPointerSpeed, TickFrequency = 1, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(winSlider, 1);
            winRow.Children.Add(winSlider);

            var winTxt = new TextBlock { Text = $"{p.WindowsPointerSpeed} / 20", Foreground = AccentPurpleGlowBrush, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            winSlider.ValueChanged += async (s, e) =>
            {
                p.WindowsPointerSpeed = (int)e.NewValue;
                winTxt.Text = $"{p.WindowsPointerSpeed} / 20";
                await _profileRepository.UpdateProfileAsync(p);
                ApplyProfileToSystem(p);
            };
            Grid.SetColumn(winTxt, 2);
            winRow.Children.Add(winTxt);
            winStack.Children.Add(winRow);

            var accelChk = new CheckBox
            {
                Content = "Enhanced Pointer Precision (Windows Hardware Acceleration)",
                IsChecked = p.MouseAcceleration,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 4, 0, 0)
            };
            accelChk.Checked += async (s, e) =>
            {
                p.MouseAcceleration = true;
                await _profileRepository.UpdateProfileAsync(p);
                ApplyProfileToSystem(p);
            };
            accelChk.Unchecked += async (s, e) =>
            {
                p.MouseAcceleration = false;
                await _profileRepository.UpdateProfileAsync(p);
                ApplyProfileToSystem(p);
            };
            winStack.Children.Add(accelChk);

            cardWin.Child = winStack;
            _profileEditorStack.Children.Add(cardWin);

            // Actions Footer Toolbar
            var actStack = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            var btnSave = new Button
            {
                Content = "💾 Save & Apply Profile",
                Background = AccentPurpleBrush,
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(0, 0, 12, 0),
                BorderThickness = new Thickness(0),
                Effect = CreatePurpleGlowEffect(14, 0.5)
            };
            btnSave.Click += async (s, e) =>
            {
                await _profileRepository.UpdateProfileAsync(p);
                ApplyProfileToSystem(p);
                UpdateProfilesListSelectionVisuals(vm);
                _osdService.ShowNotification(p.Name, p.Dpi, p.PollingRateHz);
                MessageBox.Show($"Profile '{p.Name}' successfully saved and applied to Windows!", "SensiOX Studio Saved", MessageBoxButton.OK, MessageBoxImage.Information);
            };
            actStack.Children.Add(btnSave);

            var btnDup = new Button
            {
                Content = "Duplicate Profile",
                Background = GlassSurfaceBrush,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 12, 0),
                BorderBrush = GlassBorderBrush,
                BorderThickness = new Thickness(1)
            };
            btnDup.Click += async (s, e) =>
            {
                await vm.DuplicateSelectedProfileAsync();
                RefreshProfileEditor(vm);
            };
            actStack.Children.Add(btnDup);

            var btnDel = new Button
            {
                Content = "Delete Profile",
                Background = new SolidColorBrush(Color.FromRgb(225, 29, 72)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(14, 10, 14, 10),
                BorderThickness = new Thickness(0)
            };
            btnDel.Click += async (s, e) =>
            {
                await vm.DeleteSelectedProfileAsync();
                RefreshProfileEditor(vm);
            };
            actStack.Children.Add(btnDel);

            _profileEditorStack.Children.Add(actStack);
        }

        private UIElement BuildPreviewUI(RealTimePreviewViewModel vm)
        {
            if (_graphAnimationTimer != null)
            {
                _graphAnimationTimer.Stop();
                _graphAnimationTimer = null;
            }

            var stack = new StackPanel { Margin = new Thickness(16) };

            // Raw Accel Header
            var header = CreateGlassCard(new CornerRadius(14));
            header.Padding = new Thickness(20, 16, 20, 16);
            header.Margin = new Thickness(0, 0, 0, 16);

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var hs = new StackPanel();
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(new TextBlock
            {
                Text = "📉 RAW ACCEL CURVE PREVIEW",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = AccentPurpleGlowBrush,
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 10, ShadowDepth = 0, Opacity = 0.6 }
            });
            var modeBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(90, 236, 72, 153)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            modeBadge.Child = new TextBlock { Text = "RAW ACCEL v2.4", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = AccentMagentaBrush };
            titleRow.Children.Add(modeBadge);
            hs.Children.Add(titleRow);
            hs.Children.Add(new TextBlock { Text = "Mathematical mouse acceleration curve plotting, real-time gain tracking, and input velocity graph", Foreground = TextSecondaryBrush, Margin = new Thickness(0, 4, 0, 0) });
            headerGrid.Children.Add(hs);

            // Curve Mode Selector Pills
            var modeWrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            string[] curveTypes = new string[] { "Linear", "Classic", "Natural", "Power", "Jump" };
            string currentCurveMode = "Linear";
            
            var txtGainMult = new TextBlock { Text = "1.35x", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = AccentMagentaBrush, Margin = new Thickness(0, 4, 0, 0) };
            var txtEffDpi = new TextBlock { Text = "2160 DPI", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(0, 4, 0, 0) };
            var txtCurveLabel = new TextBlock { Text = "Linear (1:1)", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = AccentPurpleGlowBrush, Margin = new Thickness(0, 4, 0, 0) };

            double currentAccelRate = 0.025;
            double currentCapMult = 2.5;

            foreach (var mode in curveTypes)
            {
                bool isSel = mode == currentCurveMode;
                var btnMode = new Button
                {
                    Content = mode,
                    Background = new SolidColorBrush(isSel ? Color.FromRgb(168, 85, 247) : Color.FromArgb(80, 40, 20, 75)),
                    Foreground = Brushes.White,
                    FontWeight = isSel ? FontWeights.Bold : FontWeights.SemiBold,
                    FontSize = 12,
                    Padding = new Thickness(12, 6, 12, 6),
                    Margin = new Thickness(0, 0, 6, 0),
                    BorderBrush = isSel ? AccentPurpleGlowBrush : GlassBorderBrush,
                    BorderThickness = new Thickness(1)
                };
                string targetMode = mode;
                btnMode.Click += (s, e) =>
                {
                    currentCurveMode = targetMode;
                    txtCurveLabel.Text = targetMode;
                    foreach (Button b in modeWrap.Children)
                    {
                        bool matches = (string)b.Content == targetMode;
                        b.Background = new SolidColorBrush(matches ? Color.FromRgb(168, 85, 247) : Color.FromArgb(80, 40, 20, 75));
                        b.BorderBrush = matches ? AccentPurpleGlowBrush : GlassBorderBrush;
                    }
                };
                modeWrap.Children.Add(btnMode);
            }
            Grid.SetColumn(modeWrap, 1);
            headerGrid.Children.Add(modeWrap);

            header.Child = headerGrid;
            stack.Children.Add(header);

            // Raw Accel Plotter Canvas Frame
            var canvasBorder = CreateGlassCard(new CornerRadius(14));
            canvasBorder.Height = 260;
            canvasBorder.Margin = new Thickness(0, 0, 0, 16);

            var canvasGrid = new Grid();
            var graphCanvas = new Canvas { ClipToBounds = true };

            // Draw Background Grid Lines & Axis Labels
            for (int i = 1; i <= 4; i++)
            {
                double yPos = i * 50;
                var hLine = new Line { X1 = 0, Y1 = yPos, X2 = 900, Y2 = yPos, Stroke = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)), StrokeThickness = 1 };
                graphCanvas.Children.Add(hLine);
            }

            for (int i = 1; i <= 8; i++)
            {
                double xPos = i * 100;
                var vLine = new Line { X1 = xPos, Y1 = 0, X2 = xPos, Y2 = 260, Stroke = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)), StrokeThickness = 1 };
                graphCanvas.Children.Add(vLine);
            }

            // Raw Accel Curve Polyline
            _livePolyline = new Polyline
            {
                Stroke = AccentPurpleGlowBrush,
                StrokeThickness = 3,
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 12, ShadowDepth = 0, Opacity = 0.8 }
            };
            graphCanvas.Children.Add(_livePolyline);

            // Raw Accel Active Input Tracking Dot
            var activeDot = new Ellipse
            {
                Width = 14,
                Height = 14,
                Fill = AccentMagentaBrush,
                Effect = new DropShadowEffect { Color = Color.FromRgb(236, 72, 153), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.9 }
            };
            Canvas.SetLeft(activeDot, 100);
            Canvas.SetTop(activeDot, 150);
            graphCanvas.Children.Add(activeDot);

            // Graph Labels (Axis Titles)
            var labelY = new TextBlock { Text = "SENS MULTIPLIER (GAIN)", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = TextMutedBrush, Margin = new Thickness(12, 12, 0, 0) };
            var labelX = new TextBlock { Text = "INPUT SPEED (counts/ms) →", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = TextMutedBrush, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 16, 12) };

            canvasGrid.Children.Add(graphCanvas);
            canvasGrid.Children.Add(labelY);
            canvasGrid.Children.Add(labelX);

            canvasBorder.Child = canvasGrid;
            stack.Children.Add(canvasBorder);

            // Raw Accel Telemetry Metrics Row
            var grid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 16) };
            
            var card1 = CreateGlassCard(new CornerRadius(10));
            card1.Padding = new Thickness(14);
            card1.Margin = new Thickness(0, 0, 8, 0);
            var s1 = new StackPanel();
            s1.Children.Add(new TextBlock { Text = "INPUT VELOCITY", FontSize = 11, Foreground = TextSecondaryBrush });
            _txtVelocity = new TextBlock { Text = "14.2 counts/ms", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = AccentPurpleGlowBrush, Margin = new Thickness(0, 4, 0, 0) };
            s1.Children.Add(_txtVelocity);
            card1.Child = s1;
            grid.Children.Add(card1);

            var card2 = CreateGlassCard(new CornerRadius(10));
            card2.Padding = new Thickness(14);
            card2.Margin = new Thickness(0, 0, 8, 0);
            var s2 = new StackPanel();
            s2.Children.Add(new TextBlock { Text = "GAIN MULTIPLIER", FontSize = 11, Foreground = TextSecondaryBrush });
            s2.Children.Add(txtGainMult);
            card2.Child = s2;
            grid.Children.Add(card2);

            var card3 = CreateGlassCard(new CornerRadius(10));
            card3.Padding = new Thickness(14);
            card3.Margin = new Thickness(0, 0, 8, 0);
            var s3 = new StackPanel();
            s3.Children.Add(new TextBlock { Text = "EFFECTIVE SENS DPI", FontSize = 11, Foreground = TextSecondaryBrush });
            s3.Children.Add(txtEffDpi);
            card3.Child = s3;
            grid.Children.Add(card3);

            var card4 = CreateGlassCard(new CornerRadius(10));
            card4.Padding = new Thickness(14);
            var s4 = new StackPanel();
            s4.Children.Add(new TextBlock { Text = "CURVE ALGORITHM", FontSize = 11, Foreground = TextSecondaryBrush });
            s4.Children.Add(txtCurveLabel);
            card4.Child = s4;
            grid.Children.Add(card4);

            stack.Children.Add(grid);

            // Raw Accel Mathematical Slider Controls
            var tuneCard = CreateGlassCard(new CornerRadius(12));
            tuneCard.Padding = new Thickness(16);

            var tuneStack = new StackPanel();
            tuneStack.Children.Add(new TextBlock { Text = "RAW ACCEL MATHEMATICAL PARAMETERS", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = TextSecondaryBrush, Margin = new Thickness(0, 0, 0, 12) });

            var slidersGrid = new Grid();
            slidersGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            slidersGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            slidersGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Slider 1: Accel Rate
            var s1Panel = new StackPanel();
            var s1Header = new Grid();
            s1Header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            s1Header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            s1Header.Children.Add(new TextBlock { Text = "Acceleration Rate:", Foreground = TextSecondaryBrush, FontSize = 12 });
            var txtRateVal = new TextBlock { Text = "0.0250", Foreground = AccentPurpleGlowBrush, FontWeight = FontWeights.Bold, FontSize = 12 };
            Grid.SetColumn(txtRateVal, 1);
            s1Header.Children.Add(txtRateVal);
            s1Panel.Children.Add(s1Header);

            var sliderRate = new Slider { Minimum = 0.005, Maximum = 0.08, Value = currentAccelRate, TickFrequency = 0.005, IsSnapToTickEnabled = true, Margin = new Thickness(0, 4, 0, 0) };
            sliderRate.ValueChanged += (s, e) =>
            {
                currentAccelRate = e.NewValue;
                txtRateVal.Text = $"{e.NewValue:F4}";
            };
            s1Panel.Children.Add(sliderRate);
            Grid.SetColumn(s1Panel, 0);
            slidersGrid.Children.Add(s1Panel);

            // Slider 2: Sens Cap Multiplier
            var s2Panel = new StackPanel();
            var s2Header = new Grid();
            s2Header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            s2Header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            s2Header.Children.Add(new TextBlock { Text = "Sens Cap Multiplier:", Foreground = TextSecondaryBrush, FontSize = 12 });
            var txtCapVal = new TextBlock { Text = "2.50x", Foreground = AccentMagentaBrush, FontWeight = FontWeights.Bold, FontSize = 12 };
            Grid.SetColumn(txtCapVal, 1);
            s2Header.Children.Add(txtCapVal);
            s2Panel.Children.Add(s2Header);

            var sliderCap = new Slider { Minimum = 1.2, Maximum = 4.0, Value = currentCapMult, TickFrequency = 0.1, IsSnapToTickEnabled = true, Margin = new Thickness(0, 4, 0, 0) };
            sliderCap.ValueChanged += (s, e) =>
            {
                currentCapMult = e.NewValue;
                txtCapVal.Text = $"{e.NewValue:F2}x";
            };
            s2Panel.Children.Add(sliderCap);
            Grid.SetColumn(s2Panel, 2);
            slidersGrid.Children.Add(s2Panel);

            tuneStack.Children.Add(slidersGrid);
            tuneCard.Child = tuneStack;
            stack.Children.Add(tuneCard);

            // Start 60 FPS Raw Accel Plotter Animation Timer
            _graphAnimationTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            _graphAnimationTimer.Tick += (s, e) =>
            {
                _animPhase += 0.08;
                
                // Plot Raw Accel Curve Points
                var pts = new PointCollection();
                for (int i = 0; i <= 60; i++)
                {
                    double inputSpeed = i * 0.8; // 0 to 48 counts/ms
                    double mult = 1.0;

                    switch (currentCurveMode)
                    {
                        case "Linear":
                            mult = Math.Min(currentCapMult, 1.0 + currentAccelRate * inputSpeed);
                            break;
                        case "Classic":
                            mult = 1.0 + (currentCapMult - 1.0) / (1.0 + Math.Exp(-currentAccelRate * 10.0 * (inputSpeed - 15.0)));
                            break;
                        case "Natural":
                            mult = currentCapMult - (currentCapMult - 1.0) * Math.Exp(-currentAccelRate * inputSpeed);
                            break;
                        case "Power":
                            mult = Math.Min(currentCapMult, 1.0 + currentAccelRate * Math.Pow(inputSpeed, 1.2));
                            break;
                        case "Jump":
                            mult = inputSpeed > 20.0 ? currentCapMult : 1.0;
                            break;
                    }

                    // Map math values to Canvas coordinates (x: 0..800px, y: 220..20px)
                    double px = (inputSpeed / 48.0) * 800.0 + 20;
                    double py = 220.0 - ((mult - 1.0) / 3.0) * 180.0;
                    pts.Add(new Point(px, py));
                }

                if (_livePolyline != null)
                {
                    _livePolyline.Points = pts;
                }

                // Decay velocity when physical mouse is idle
                double idleTimeMs = (System.Diagnostics.Stopwatch.GetTimestamp() - _lastMouseTicks) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                if (idleTimeMs > 120)
                {
                    _realHardwareVelCountsPerMs *= 0.82;
                    if (_realHardwareVelCountsPerMs < 0.05) _realHardwareVelCountsPerMs = 0;
                }

                double simVel = _realHardwareVelCountsPerMs;

                double currentGain = 1.0;
                switch (currentCurveMode)
                {
                    case "Linear": currentGain = Math.Min(currentCapMult, 1.0 + currentAccelRate * simVel); break;
                    case "Classic": currentGain = 1.0 + (currentCapMult - 1.0) / (1.0 + Math.Exp(-currentAccelRate * 10.0 * (simVel - 15.0))); break;
                    case "Natural": currentGain = currentCapMult - (currentCapMult - 1.0) * Math.Exp(-currentAccelRate * simVel); break;
                    case "Power": currentGain = Math.Min(currentCapMult, 1.0 + currentAccelRate * Math.Pow(simVel, 1.2)); break;
                    case "Jump": currentGain = simVel > 20.0 ? currentCapMult : 1.0; break;
                }

                double activePx = (Math.Min(simVel, 48.0) / 48.0) * 800.0 + 20;
                double activePy = 220.0 - ((currentGain - 1.0) / 3.0) * 180.0;
                if (activePy < 10) activePy = 10;
                if (activePy > 240) activePy = 240;

                Canvas.SetLeft(activeDot, activePx - 7);
                Canvas.SetTop(activeDot, activePy - 7);

                if (_txtVelocity != null) _txtVelocity.Text = $"{simVel:F1} counts/ms";
                txtGainMult.Text = $"{currentGain:F2}x";
                txtEffDpi.Text = $"{(int)(1600 * currentGain)} DPI";
            };
            _graphAnimationTimer.Start();

            return stack;
        }

        private UIElement BuildHardwareUI(HardwareViewModel vm)
        {
            var stack = new StackPanel { Margin = new Thickness(16) };
            var b = CreateGlassCard(new CornerRadius(14));
            b.Padding = new Thickness(20);

            var s = new StackPanel();
            s.Children.Add(new TextBlock
            {
                Text = "🖱 HARDWARE DETECTION & SDK INTEROP",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = AccentPurpleGlowBrush,
                Margin = new Thickness(0, 0, 0, 16),
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 10, ShadowDepth = 0, Opacity = 0.6 }
            });
            s.Children.Add(new TextBlock { Text = "Device Name: Logitech G Pro X Superlight 2", Foreground = Brushes.White, FontSize = 15, FontWeight = FontWeights.Bold });
            s.Children.Add(new TextBlock { Text = "Vendor ID / Product ID: VID_046D / PID_C08B", Foreground = AccentMagentaBrush, FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
            s.Children.Add(new TextBlock { Text = "SDK Integration: Logitech G HUB SDK / Universal HID Fallback", Foreground = AccentPurpleGlowBrush, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 8, 0, 0) });
            b.Child = s;
            stack.Children.Add(b);
            return stack;
        }

        private UIElement BuildSettingsUI(AdvancedSettingsViewModel vm)
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var stack = new StackPanel { Margin = new Thickness(16) };
            var b = CreateGlassCard(new CornerRadius(14));
            b.Padding = new Thickness(20);

            var s = new StackPanel();
            s.Children.Add(new TextBlock
            {
                Text = "⚙ ADVANCED MOUSE HARDWARE TUNING",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = AccentPurpleGlowBrush,
                Margin = new Thickness(0, 0, 0, 16),
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 10, ShadowDepth = 0, Opacity = 0.6 }
            });

            // Debounce Time Slider
            var debGrid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            debGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            debGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            debGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });

            debGrid.Children.Add(new TextBlock { Text = "Debounce Time (ms):", VerticalAlignment = VerticalAlignment.Center, Foreground = TextSecondaryBrush });

            var debSlider = new Slider { Minimum = 0, Maximum = 20, Value = vm.Settings.DebounceTimeMs, TickFrequency = 1, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(debSlider, 1);
            debGrid.Children.Add(debSlider);

            var debTxt = new TextBlock { Text = $"{vm.Settings.DebounceTimeMs} ms", Foreground = AccentPurpleGlowBrush, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            debSlider.ValueChanged += (s2, e) =>
            {
                vm.Settings.DebounceTimeMs = (int)e.NewValue;
                debTxt.Text = $"{vm.Settings.DebounceTimeMs} ms";
            };
            Grid.SetColumn(debTxt, 2);
            debGrid.Children.Add(debTxt);
            s.Children.Add(debGrid);

            // Lift Off Distance Slider
            var lodGrid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            lodGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            lodGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lodGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });

            lodGrid.Children.Add(new TextBlock { Text = "Lift-Off Distance (LOD):", VerticalAlignment = VerticalAlignment.Center, Foreground = TextSecondaryBrush });

            var lodSlider = new Slider { Minimum = 0.5, Maximum = 3.0, Value = vm.Settings.LiftOffDistance, TickFrequency = 0.1, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(lodSlider, 1);
            lodGrid.Children.Add(lodSlider);

            var lodTxt = new TextBlock { Text = $"{vm.Settings.LiftOffDistance:F1} mm", Foreground = AccentMagentaBrush, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            lodSlider.ValueChanged += (s2, e) =>
            {
                vm.Settings.LiftOffDistance = Math.Round(e.NewValue, 1);
                lodTxt.Text = $"{vm.Settings.LiftOffDistance:F1} mm";
            };
            Grid.SetColumn(lodTxt, 2);
            lodGrid.Children.Add(lodTxt);
            s.Children.Add(lodGrid);

            // Motion Sync Checkbox
            var msChk = new CheckBox { Content = "Enable Motion Sync SPI Clock Synchronization", IsChecked = vm.Settings.MotionSyncEnabled, Foreground = Brushes.White, Margin = new Thickness(0, 8, 0, 12) };
            msChk.Checked += (s2, e) => vm.Settings.MotionSyncEnabled = true;
            msChk.Unchecked += (s2, e) => vm.Settings.MotionSyncEnabled = false;
            s.Children.Add(msChk);

            // Angle Correction Checkbox
            var acChk = new CheckBox { Content = "Enable Angle Correction (Hardware Path Smoothing)", IsChecked = vm.Settings.AngleCorrectionDegree > 0, Foreground = Brushes.White };
            acChk.Checked += (s2, e) => vm.Settings.AngleCorrectionDegree = 5;
            acChk.Unchecked += (s2, e) => vm.Settings.AngleCorrectionDegree = 0;
            s.Children.Add(acChk);

            b.Child = s;
            stack.Children.Add(b);

            scroll.Content = stack;
            return scroll;
        }

        private UIElement BuildPluginsUI(PluginsViewModel vm)
        {
            var stack = new StackPanel { Margin = new Thickness(16) };
            var b = CreateGlassCard(new CornerRadius(14));
            b.Padding = new Thickness(20);

            var s = new StackPanel();
            s.Children.Add(new TextBlock
            {
                Text = "🔌 EXTENSION & PLUGIN SYSTEM",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = AccentPurpleGlowBrush,
                Margin = new Thickness(0, 0, 0, 16),
                Effect = new DropShadowEffect { Color = Color.FromRgb(192, 132, 252), BlurRadius = 10, ShadowDepth = 0, Opacity = 0.6 }
            });

            foreach (var plugin in vm.Plugins)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 12) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });

                var pInfo = new StackPanel();
                pInfo.Children.Add(new TextBlock { Text = $"{plugin.Name} v{plugin.Version}", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
                pInfo.Children.Add(new TextBlock { Text = plugin.Description, FontSize = 12, Foreground = TextSecondaryBrush, Margin = new Thickness(0, 2, 0, 0) });
                row.Children.Add(pInfo);

                var chk = new CheckBox { Content = "Enabled", IsChecked = plugin.IsEnabled, Foreground = AccentPurpleGlowBrush, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
                chk.Checked += (s2, e) => plugin.IsEnabled = true;
                chk.Unchecked += (s2, e) => plugin.IsEnabled = false;
                Grid.SetColumn(chk, 1);
                row.Children.Add(chk);

                s.Children.Add(row);
            }

            b.Child = s;
            stack.Children.Add(b);
            return stack;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr handle = new WindowInteropHelper(this).Handle;
            _hotkeyService.SetWindowHandle(handle);

            _hotkeyService.RegisterHotkey(HotkeyService.HOTKEY_OVERLAY_ID, HotkeyService.MOD_ALT, 0x4D); // ALT + M

            HwndSource source = HwndSource.FromHwnd(handle);
            source?.AddHook(HwndHook);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HotkeyService.HOTKEY_OVERLAY_ID)
                {
                    _overlayWindow.ToggleOverlay();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void ProcessMonitor_GameProcessStarted(object? sender, string exeName)
        {
            Dispatcher.Invoke(() =>
            {
                _mainViewModel.DashboardVM.ActiveGameTitle = $"{exeName} (Active)";
                
                var fivemProf = new DpiProfile
                {
                    Name = $"{exeName} High-Speed Profile",
                    Dpi = 1600,
                    PollingRateHz = 1000,
                    WindowsPointerSpeed = 10,
                    MouseAcceleration = false
                };
                ApplyProfileToSystem(fivemProf);
                _overlayWindow.ShowOverlay();

                _osdService.ShowNotification($"Auto-Switched Profile for {exeName}", 1600, 1000);
            });
        }

        private void ProcessMonitor_GameProcessStopped(object? sender, string exeName)
        {
            Dispatcher.Invoke(() =>
            {
                _mainViewModel.DashboardVM.ActiveGameTitle = "No Active Game (Desktop)";
                var desktopProf = new DpiProfile
                {
                    Name = "Desktop & Productivity",
                    Dpi = 1200,
                    PollingRateHz = 500,
                    WindowsPointerSpeed = 10,
                    MouseAcceleration = true
                };
                ApplyProfileToSystem(desktopProf);
            });
        }

        protected override void OnClosed(EventArgs e)
        {
            _graphAnimationTimer?.Stop();
            _processMonitor.StopMonitoring();
            _overlayWindow.Close();
            base.OnClosed(e);
        }
    }
}
