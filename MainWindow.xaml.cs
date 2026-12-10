using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using DynamicIslandMedia.Helpers;
using DynamicIslandMedia.Models;
using DynamicIslandMedia.Services;
using DynamicIslandMedia.ViewModels;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Point = System.Windows.Point;

namespace DynamicIslandMedia
{
    public partial class MainWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int WM_WINDOWPOSCHANGED = 0x0047;
        private const uint SWP_NOZORDER = 0x0004;
        private const int MA_NOACTIVATE = 3;

        private static readonly uint WM_TASKBARCREATED = RegisterWindowMessage("TaskbarCreated");

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        private readonly MainViewModel _viewModel;
        private readonly AppSettings _settings;
        private readonly FullscreenDetectionService _fullscreenDetector;
        private readonly TaskbarOverlayGuardService _taskbarGuard;
        private readonly WindowsThemeService _themeService;
        private readonly VolumeKeyHookService _volumeKeyHook;
        private IslandAnimationController? _animController;

        private IntPtr _hwnd;
        private HwndSource? _hwndSource;
        private bool _isHiddenByFullscreen;
        private bool _hasCustomPosition;
        private bool _isExpandingDownwards;

        private bool _isDragging;
        private Point _dragStartCursorDip;
        private double _dragStartWindowLeft;
        private double _dragStartWindowTop;
        private bool _isScrubbingUi;
        private bool _isScrubbingVolume;
        private bool _isSeekHovered;
        private double _lastSquigglyTrackWidth;
        private int _seekTooltipGeneration;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong", SetLastError = true)]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong", SetLastError = true)]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern uint RegisterWindowMessage(string lpString);

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            _settings = viewModel.Settings;
            DataContext = _viewModel;

            _fullscreenDetector = new FullscreenDetectionService(() => _hwnd);
            _fullscreenDetector.FullscreenChanged += FullscreenDetector_FullscreenChanged;
            _taskbarGuard = new TaskbarOverlayGuardService(() => _hwnd, Dispatcher);
            _themeService = new WindowsThemeService();
            _themeService.LightThemeChanged += ThemeService_LightThemeChanged;
            _volumeKeyHook = new VolumeKeyHookService();
            _volumeKeyHook.VolumeStepRequested += VolumeKeyHook_VolumeStepRequested;
            _volumeKeyHook.MuteToggleRequested += VolumeKeyHook_MuteToggleRequested;

            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            _viewModel.RequestResetPosition += OnRequestResetPosition;
            _viewModel.VolumeBoundaryNudge += OnVolumeBoundaryNudge;
        }

        private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
            IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : (IntPtr)GetWindowLong32(hWnd, nIndex);

        private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
            IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : (IntPtr)SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32());

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            _hwnd = new WindowInteropHelper(this).Handle;
            if (_hwnd != IntPtr.Zero)
            {
                long exStyle = GetWindowLongPtr(_hwnd, GWL_EXSTYLE).ToInt64();
                SetWindowLongPtr(_hwnd, GWL_EXSTYLE, new IntPtr(exStyle | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE));

                _hwndSource = HwndSource.FromHwnd(_hwnd);
                _hwndSource?.AddHook(WndProc);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_MOUSEACTIVATE)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }

            if (msg == WM_WINDOWPOSCHANGED && lParam != IntPtr.Zero &&
                _taskbarGuard.IsActive && !_taskbarGuard.IsAssertingTopmost)
            {
                var pos = Marshal.PtrToStructure<WINDOWPOS>(lParam);
                if ((pos.flags & SWP_NOZORDER) == 0)
                {
                    _taskbarGuard.NotifyZOrderPossiblyChanged(immediate: true, deferToDispatcher: true);
                }
            }
            else if (WM_TASKBARCREATED != 0 && (uint)msg == WM_TASKBARCREATED && _taskbarGuard.IsActive)
            {
                if (_viewModel.AllowTaskbarOverlay && !_viewModel.IsPinned && !_hasCustomPosition)
                {
                    RepositionWindow();
                }
                _taskbarGuard.NotifyZOrderPossiblyChanged(immediate: true);
            }

            return IntPtr.Zero;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (LiquidGlowOuterPath != null && LiquidGlowBloomPath != null)
            {
                LiquidGlowOuterPath.Stroke = LiquidGlowBloomPath.Stroke;
            }

            if (NotchShellStrokePath != null && IslandBorder != null)
            {
                NotchShellStrokePath.Stroke = IslandBorder.BorderBrush;
            }

            _animController = new IslandAnimationController(new IslandAnimationTargets
            {
                Window = this,
                IslandBorder = IslandBorder,
                IslandContentGrid = IslandContentGrid,
                NotchShellFillPath = NotchShellFillPath,
                NotchShellStrokePath = NotchShellStrokePath,
                BottomHoverBuffer = BottomHoverBuffer,
                IslandContentClip = IslandContentClip,
                CompactContentGrid = CompactContentGrid,
                IdlePillContent = IdlePillContent,
                IdleContentScale = IdleContentScale,
                DormantPillContent = DormantPillContent,
                DormantContentScale = DormantContentScale,
                DormantWeekdayBrush = DormantWeekdayBrush,
                DormantDividerBrush = DormantDividerBrush,
                DormantDateBrush = DormantDateBrush,
                DormantSurfaceBrush = DormantSurfaceBrush,
                DormantCardBorderBrush = DormantCardBorderBrush,
                DormantSleeveBrush = DormantSleeveBrush,
                ExpandedContentGrid = ExpandedContentGrid,
                CompactScale = CompactScale,
                CompactCenterTranslate = CompactCenterTranslate,
                ExpandedScale = ExpandedScale,
                ExpandedTranslate = ExpandedTranslate,
                ExpandedCenterTranslate = ExpandedCenterTranslate,
                CompactAmbientBackground = CompactAmbientBackground,
                CompactAmbientSheen = CompactAmbientSheen,
                ExpandedBackground = ExpandedBackground,
                ExpandedBackgroundOffset = ExpandedBackgroundOffset,
                AlbumArtBorder = AlbumArtBorder,
                CompactColorStop1 = CompactColorStop1,
                CompactColorStopMid = CompactColorStopMid,
                CompactColorStop2 = CompactColorStop2,
                IslandBorderStop1 = IslandBorderStop1,
                IslandBorderStopMid = IslandBorderStopMid,
                IslandBorderStop2 = IslandBorderStop2,
                SeekFillStop1 = SeekFillStop1,
                SeekFillStop2 = SeekFillStop2,
                SeekFillStop3 = SeekFillStop3,
                SeekFillStop4 = SeekFillStop4,
                SeekFillStop5 = SeekFillStop5,
                SeekFillStop6 = SeekFillStop6,
                SeekFillStop7 = SeekFillStop7,
                SeekBackStop1 = SeekBackStop1,
                SeekBackStop2 = SeekBackStop2,
                SeekBackStop3 = SeekBackStop3,
                SeekBackStop4 = SeekBackStop4,
                SeekBackStop5 = SeekBackStop5,
                SeekHaloStop1 = SeekHaloStop1,
                SeekHaloStop2 = SeekHaloStop2,
                SeekHaloStop3 = SeekHaloStop3,
                SeekHaloStop4 = SeekHaloStop4,
                SeekHaloStop5 = SeekHaloStop5,
                SeekRimStop1 = SeekRimStop1,
                SeekRimStop2 = SeekRimStop2,
                SeekRimStop3 = SeekRimStop3,
                SeekRimStop4 = SeekRimStop4,
                SeekRimStop5 = SeekRimStop5,
                FlatSeekFillStop1 = FlatSeekFillStop1,
                FlatSeekFillStop2 = FlatSeekFillStop2,
                FlatSeekFillStop3 = FlatSeekFillStop3,
                FlatSeekFillStop4 = FlatSeekFillStop4,
                FlatSeekFillStop5 = FlatSeekFillStop5,
                FlatGlowStop1 = FlatGlowStop1,
                FlatGlowStop2 = FlatGlowStop2,
                FlatRimStop1 = FlatRimStop1,
                FlatRimStop2 = FlatRimStop2,
                PlayGlowStop1 = PlayGlowStop1,
                PlayGlowStop2 = PlayGlowStop2,
                VolumeFillStop1 = VolumeFillStop1,
                VolumeFillStop2 = VolumeFillStop2,
                SeekThumbHaloStop1 = SeekThumbHaloStop1,
                SeekThumbHaloStop2 = SeekThumbHaloStop2,
                SeekThumbHaloStop3 = SeekThumbHaloStop3,
                LiquidWaveHost = LiquidWaveHost,
                SquigglyAmplitudeScale = SquigglyAmplitudeScale,
                SquigglyPhaseTranslate = SquigglyPhaseTranslate,
                LiquidBackPhaseTranslate = LiquidBackPhaseTranslate,
                FlatPlayedBar = FlatPlayedBar,
                FlatPlayedGlow = FlatPlayedGlow,
                ExpandedColorStop1 = ExpandedColorStop1,
                ExpandedColorStopMid1 = ExpandedColorStopMid1,
                ExpandedColorStopMid2 = ExpandedColorStopMid2,
                ExpandedColorStop2 = ExpandedColorStop2,
                RadialColorStop1 = RadialColorStop1,
                RadialColorStop2 = RadialColorStop2,
                GradientRotate = GradientRotate,
                GradientTranslate = GradientTranslate,
                GradientScale = GradientScale,
                RadialTranslate = RadialTranslate,
                RadialScale = RadialScale,
                WaveScale1 = WaveScale1,
                WaveScale2 = WaveScale2,
                WaveScale3 = WaveScale3,
                WaveScale4 = WaveScale4,
                WaveBar1 = WaveBar1,
                WaveBar2 = WaveBar2,
                WaveBar3 = WaveBar3,
                WaveBar4 = WaveBar4,
                VolumeHudBorder = VolumeHudBorder,
                VolumeHudScale = VolumeHudScale,
                VolumeForegroundBrush = VolumeForegroundBrush,
                VolumeTrackBrush = VolumeTrackBrush,
                VolumeHudNudgeTranslate = VolumeHudNudgeTranslate,
                MediaAppBadge = MediaAppBadge,
                MediaAppBadgeScale = MediaAppBadgeScale,
                NoMediaBadge = NoMediaBadge,
                NoMediaBadgeScale = NoMediaBadgeScale,
                DormantDateBadge = DormantDateBadge,
                DormantDateBadgeScale = DormantDateBadgeScale,
                MediaExpandedGrid = MediaExpandedGrid,
                MediaExpandedScale = MediaExpandedScale,
                NoMediaExpandedGrid = NoMediaExpandedGrid,
                NoMediaExpandedScale = NoMediaExpandedScale,
                DormantExpandedGrid = DormantExpandedGrid,
                DormantExpandedScale = DormantExpandedScale,
                NoMediaDotStop1 = NoMediaDotStop1,
                NoMediaDotStop2 = NoMediaDotStop2,
                NoMediaVinylStop1 = NoMediaVinylStop1,
                NoMediaVinylStop2 = NoMediaVinylStop2,
                NoMediaSleeveStop1 = NoMediaSleeveStop1,
                NoMediaSleeveStop2 = NoMediaSleeveStop2,
                NoMediaEbbStop1 = NoMediaEbbStop1,
                NoMediaEbbStop2 = NoMediaEbbStop2
            });
            SyncVolumeKeyHook();

            if (_viewModel.IsPinned && _settings.PinnedLeft.HasValue && _settings.PinnedTop.HasValue)
            {
                _hasCustomPosition = true;
                bool expandDown = WindowPositioningHelper.RestorePinnedPosition(
                    this, _settings, _viewModel.IslandPosition, _viewModel.EdgeDistance);
                ApplyExpandDirection(expandDown);
            }
            else
            {
                RepositionWindow();
            }

            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
            SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
            _viewModel.IsCursorInsideIsland = IsCursorInsideIsland;
            _fullscreenDetector.Start();
            _fullscreenDetector.SetEnabled(_viewModel.IsMasterEnabled);

            _animController.ApplyPerformanceMode(_viewModel.EffectivePerformanceMode);
            _animController.SetSeekInteractionState(false, _viewModel.IsLiveStream);
            _animController.UpdateAmbientColors(_viewModel.PrimaryColor, _viewModel.SecondaryColor, 0);
            _animController.SetCompactPresenceState(_viewModel.HasMedia, _viewModel.IsDormant, _themeService.IsLightTheme, animate: false);

            if (_viewModel.IsExpanded)
            {
                _animController.AnimateIslandState(true, _viewModel.HasMedia, _viewModel.PrimaryColor, _viewModel.SecondaryColor, _isExpandingDownwards);
            }
            else
            {
                _animController.SetCompactWidthImmediate(_viewModel.HasMedia, _viewModel.IsDormant);
            }

            UpdateProgressFill();

            if (!_viewModel.IsVisible || _isHiddenByFullscreen)
            {
                Visibility = Visibility.Collapsed;
                Opacity = 0.0;
            }
            else
            {
                Visibility = Visibility.Visible;
                Opacity = 1.0;
            }

            // Sync Z-order guard AFTER Visibility is set so IsWindowVisible(_hwnd) is already true
            SyncTaskbarOverlayGuard();

            _animController.SyncActiveAnimations(
                _viewModel.IsVisible,
                _isHiddenByFullscreen,
                _viewModel.IsExpanded,
                _viewModel.IsPlaying);
        }

        private void MainWindow_Closed(object? sender, EventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;
            _fullscreenDetector.FullscreenChanged -= FullscreenDetector_FullscreenChanged;
            _themeService.LightThemeChanged -= ThemeService_LightThemeChanged;
            _volumeKeyHook.VolumeStepRequested -= VolumeKeyHook_VolumeStepRequested;
            _volumeKeyHook.MuteToggleRequested -= VolumeKeyHook_MuteToggleRequested;
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            _viewModel.RequestResetPosition -= OnRequestResetPosition;
            _viewModel.VolumeBoundaryNudge -= OnVolumeBoundaryNudge;
            _viewModel.IsCursorInsideIsland = null;

            _hwndSource?.RemoveHook(WndProc);
            _hwndSource = null;

            _animController?.StopAll();
            _volumeKeyHook.Dispose();
            _taskbarGuard.Dispose();
            _themeService.Dispose();
            _fullscreenDetector.Dispose();
        }

        private void ThemeService_LightThemeChanged(object? sender, bool isLightTheme)
        {
            Dispatcher.BeginInvoke(() => _animController?.UpdateDormantTheme(isLightTheme, animate: true));
        }

        private void SyncTaskbarOverlayGuard()
        {
            bool active = _viewModel.IsMasterEnabled &&
                          _viewModel.IsVisible &&
                          !_isHiddenByFullscreen;
            _taskbarGuard.SetActive(active, includeTaskbar: _viewModel.AllowTaskbarOverlay);
        }

        private void SyncVolumeKeyHook(bool forceReinstall = false)
        {
            // Only intercept hardware volume keys when the Island is actively enabled AND not hidden by fullscreen.
            // Whenever temporarily disabled (Tray toggle or Fullscreen), unhook completely so Windows' native OSD returns!
            bool shouldIntercept = _viewModel.IsMasterEnabled && !_isHiddenByFullscreen;
            _volumeKeyHook.SetEnabled(shouldIntercept, forceReinstall);
        }

        private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                Dispatcher.BeginInvoke(() =>
                {
                    SyncVolumeKeyHook(forceReinstall: true);
                    if (_taskbarGuard.IsActive)
                    {
                        _taskbarGuard.NotifyZOrderPossiblyChanged(immediate: true);
                    }
                });
            }
        }

        private void OnRequestResetPosition()
        {
            Dispatcher.BeginInvoke(RepositionWindow);
        }

        public void RepositionWindow()
        {
            _hasCustomPosition = false;
            bool expandDown = WindowPositioningHelper.RepositionToDefault(
                this, _viewModel.IslandPosition, _viewModel.EdgeDistance, _viewModel.AllowTaskbarOverlay);
            ApplyExpandDirection(expandDown);
        }

        private void ApplyExpandDirection(bool expandDownwards)
        {
            _isExpandingDownwards = expandDownwards;
            var verticalAlign = expandDownwards ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            var hitBoxMargin = expandDownwards
                ? new Thickness(0, WindowPositioningHelper.RootEdgeMargin, 0, 0)
                : new Thickness(0, 0, 0, WindowPositioningHelper.RootEdgeMargin);
            var cardMargin = expandDownwards
                ? new Thickness(0, WindowPositioningHelper.CardEdgeMargin, 0, 0)
                : new Thickness(0, 0, 0, WindowPositioningHelper.CardEdgeMargin);
            double hoverMargin = WindowPositioningHelper.CardEdgeMargin - WindowPositioningHelper.HoverOffsetHeight;

            IslandRootGrid.VerticalAlignment = verticalAlign;
            IslandHitBox.VerticalAlignment = verticalAlign;
            IslandHitBox.Margin = hitBoxMargin;

            BottomHoverBuffer.Height = WindowPositioningHelper.HoverOffsetHeight;
            BottomHoverBuffer.VerticalAlignment = verticalAlign;
            BottomHoverBuffer.Margin = expandDownwards
                ? new Thickness(0, hoverMargin, 0, 0)
                : new Thickness(0, 0, 0, hoverMargin);

            IslandBorder.VerticalAlignment = verticalAlign;
            IslandBorder.Margin = cardMargin;

            _animController?.SetNotchEdge(ResolveNotchEdge());
        }

        private NotchEdge ResolveNotchEdge()
        {
            if (!_hasCustomPosition)
            {
                if (_viewModel.EdgeDistance <= 0.01)
                {
                    return _isExpandingDownwards ? NotchEdge.Top : NotchEdge.Bottom;
                }

                return NotchEdge.None;
            }

            Rect bounds = WindowPositioningHelper.GetMonitorBoundsInDips(this, _viewModel.AllowTaskbarOverlay);
            double winHeight = Height > 0.0 ? Height : WindowPositioningHelper.WindowHeight;
            if (_isExpandingDownwards)
            {
                double cardTop = Top + WindowPositioningHelper.IslandEdgeOffset;
                return cardTop <= bounds.Top + 0.5 ? NotchEdge.Top : NotchEdge.None;
            }
            else
            {
                double cardBottom = Top + (winHeight - WindowPositioningHelper.IslandEdgeOffset);
                return cardBottom >= bounds.Bottom - 0.5 ? NotchEdge.Bottom : NotchEdge.None;
            }
        }

        private bool IsCursorInsideIsland()
        {
            if (Visibility != Visibility.Visible || _isHiddenByFullscreen)
            {
                return false;
            }

            Point cursorDip = WindowPositioningHelper.GetCursorPositionInDips(this);
            const double tolerance = 2.0;

            return IsPointInsideElement(cursorDip, IslandBorder, tolerance) ||
                   IsPointInsideElement(cursorDip, BottomHoverBuffer, tolerance);
        }

        private bool IsPointInsideElement(Point cursorScreenDip, FrameworkElement? element, double tolerance)
        {
            if (element == null || element.Visibility != Visibility.Visible ||
                element.ActualWidth <= 0.0 || element.ActualHeight <= 0.0)
            {
                return false;
            }

            try
            {
                Point topLeft = element.TransformToAncestor(this).Transform(new Point(0.0, 0.0));
                double left = Left + topLeft.X - tolerance;
                double top = Top + topLeft.Y - tolerance;
                double right = Left + topLeft.X + element.ActualWidth + tolerance;
                double bottom = Top + topLeft.Y + element.ActualHeight + tolerance;

                return cursorScreenDip.X >= left && cursorScreenDip.X <= right &&
                       cursorScreenDip.Y >= top && cursorScreenDip.Y <= bottom;
            }
            catch
            {
                return false;
            }
        }

        private (double Width, double Height) GetCurrentCardDimensions()
        {
            double width = _animController != null && _animController.CurrentLogicalWidth > 0.0
                ? _animController.CurrentLogicalWidth
                : (_viewModel.IsExpanded
                    ? WindowPositioningHelper.ExpandedWidth
                    : (_viewModel.HasMedia
                        ? WindowPositioningHelper.CompactMediaWidth
                        : (_viewModel.IsDormant
                            ? WindowPositioningHelper.CompactDormantWidth
                            : WindowPositioningHelper.CompactIdleWidth)));

            double height = _animController != null && _animController.CurrentLogicalHeight > 0.0
                ? _animController.CurrentLogicalHeight
                : (_viewModel.IsExpanded ? WindowPositioningHelper.ExpandedHeight : WindowPositioningHelper.CompactHeight);

            return (width, height);
        }

        private void SystemEvents_DisplaySettingsChanged(object? sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (_viewModel.IsPinned)
                {
                    bool expandDown = WindowPositioningHelper.RestorePinnedPosition(
                        this, _settings, _viewModel.IslandPosition, _viewModel.EdgeDistance);
                    ApplyExpandDirection(expandDown);
                }
                else if (!_hasCustomPosition)
                {
                    RepositionWindow();
                }
                else
                {
                    var (w, h) = GetCurrentCardDimensions();
                    bool expandDown = WindowPositioningHelper.AutoDetectAndClamp(
                        this, _isExpandingDownwards, w, h, _viewModel.AllowTaskbarOverlay);
                    ApplyExpandDirection(expandDown);
                }

                if (_taskbarGuard.IsActive)
                {
                    _taskbarGuard.NotifyZOrderPossiblyChanged(immediate: true);
                }
            });
        }

        private void FullscreenDetector_FullscreenChanged(object? sender, bool isFullscreen)
        {
            Dispatcher.BeginInvoke(() =>
            {
                _isHiddenByFullscreen = isFullscreen;
                _viewModel.SetHiddenByFullscreen(isFullscreen);
                SyncVolumeKeyHook();
                _animController?.AnimateVisibility(_viewModel.IsVisible, _isHiddenByFullscreen);
                SyncTaskbarOverlayGuard();
                _animController?.SyncActiveAnimations(
                    _viewModel.IsVisible,
                    _isHiddenByFullscreen,
                    _viewModel.IsExpanded,
                    _viewModel.IsPlaying);
            });
        }

        private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(() =>
            {
                switch (e.PropertyName)
                {
                    case nameof(MainViewModel.IsExpanded):
                        if (!_viewModel.IsExpanded)
                        {
                            HideSeekHoverVisuals();
                        }
                        else
                        {
                            UpdateProgressFill();
                            _taskbarGuard.NotifyZOrderPossiblyChanged(immediate: true);
                        }
                        _animController?.AnimateIslandState(
                            _viewModel.IsExpanded,
                            _viewModel.HasMedia,
                            _viewModel.PrimaryColor,
                            _viewModel.SecondaryColor,
                            _isExpandingDownwards);
                        _animController?.SyncActiveAnimations(
                            _viewModel.IsVisible,
                            _isHiddenByFullscreen,
                            _viewModel.IsExpanded,
                            _viewModel.IsPlaying);
                        if (_viewModel.IsVolumeHudVisible)
                        {
                            _animController?.AnimateVolumeHud(
                                true,
                                _viewModel.EffectiveVolumePercent,
                                _viewModel.IsExpanded,
                                _viewModel.HasMedia,
                                _viewModel.IsDormant,
                                _themeService.IsLightTheme);
                        }
                        break;

                    case nameof(MainViewModel.IsPlaying):
                        _animController?.SyncActiveAnimations(
                            _viewModel.IsVisible,
                            _isHiddenByFullscreen,
                            _viewModel.IsExpanded,
                            _viewModel.IsPlaying);
                        break;

                    case nameof(MainViewModel.IsVisible):
                        _animController?.AnimateVisibility(_viewModel.IsVisible, _isHiddenByFullscreen);
                        SyncTaskbarOverlayGuard();
                        _animController?.SyncActiveAnimations(
                            _viewModel.IsVisible,
                            _isHiddenByFullscreen,
                            _viewModel.IsExpanded,
                            _viewModel.IsPlaying);
                        break;

                    case nameof(MainViewModel.EffectivePerformanceMode):
                        _animController?.ApplyPerformanceMode(_viewModel.EffectivePerformanceMode);
                        _animController?.SyncActiveAnimations(
                            _viewModel.IsVisible,
                            _isHiddenByFullscreen,
                            _viewModel.IsExpanded,
                            _viewModel.IsPlaying);
                        break;

                    case nameof(MainViewModel.IsPinned):
                        if (_viewModel.IsPinned)
                        {
                            _settings.PinnedLeft = Left;
                            _settings.PinnedTop = Top;
                            _settings.PinnedExpandDirection = _isExpandingDownwards ? AppSettings.PositionTop : AppSettings.PositionBottom;
                            _settings.IsPositionPinned = true;
                            _settings.Save();
                        }
                        else
                        {
                            _settings.IsPositionPinned = false;
                            _settings.PinnedLeft = null;
                            _settings.PinnedTop = null;
                            _settings.PinnedExpandDirection = null;
                            _settings.Save();
                        }
                        break;

                    case nameof(MainViewModel.IsMasterEnabled):
                        _fullscreenDetector.SetEnabled(_viewModel.IsMasterEnabled);
                        SyncVolumeKeyHook();
                        SyncTaskbarOverlayGuard();
                        if (_viewModel.IsMasterEnabled && !_viewModel.IsPinned && _hasCustomPosition)
                        {
                            RepositionWindow();
                        }
                        break;

                    case nameof(MainViewModel.AllowTaskbarOverlay):
                        SyncTaskbarOverlayGuard();
                        if (_viewModel.IsPinned)
                        {
                            var (w, h) = GetCurrentCardDimensions();
                            bool expandDown = WindowPositioningHelper.AutoDetectAndClamp(
                                this, _isExpandingDownwards, w, h, _viewModel.AllowTaskbarOverlay);
                            ApplyExpandDirection(expandDown);

                            _settings.PinnedLeft = Left;
                            _settings.PinnedTop = Top;
                            _settings.PinnedExpandDirection = expandDown ? AppSettings.PositionTop : AppSettings.PositionBottom;
                            _settings.Save();
                        }
                        else
                        {
                            RepositionWindow();
                        }
                        if (_viewModel.AllowTaskbarOverlay)
                        {
                            _taskbarGuard.NotifyZOrderPossiblyChanged(immediate: true);
                        }
                        break;

                    case nameof(MainViewModel.EdgeDistance):
                    case nameof(MainViewModel.IslandPosition):
                        RepositionWindow();
                        break;

                    case nameof(MainViewModel.ProgressRatio):
                        UpdateProgressFill();
                        break;

                    case nameof(MainViewModel.IsLiveStream):
                        _animController?.SetSeekInteractionState(_isSeekHovered || _isScrubbingUi, _viewModel.IsLiveStream);
                        if (_viewModel.IsLiveStream)
                        {
                            HideSeekHoverVisuals();
                        }
                        UpdateProgressFill();
                        break;

                    case nameof(MainViewModel.PrimaryColor):
                    case nameof(MainViewModel.SecondaryColor):
                    case nameof(MainViewModel.CurrentMedia):
                    case nameof(MainViewModel.AlbumArt):
                        _animController?.UpdateAmbientColors(
                            _viewModel.PrimaryColor,
                            _viewModel.SecondaryColor,
                            650);
                        break;

                    case nameof(MainViewModel.HasMedia):
                        _animController?.SetCompactPresenceState(
                            _viewModel.HasMedia,
                            _viewModel.IsDormant,
                            _themeService.IsLightTheme,
                            animate: true);
                        if (!_viewModel.IsExpanded)
                        {
                            _animController?.AnimateCompactWidth(false, _viewModel.HasMedia, _viewModel.IsDormant);
                        }
                        break;

                    case nameof(MainViewModel.IsDormant):
                        _animController?.SetCompactPresenceState(
                            _viewModel.HasMedia,
                            _viewModel.IsDormant,
                            _themeService.IsLightTheme,
                            animate: true);
                        if (!_viewModel.IsExpanded)
                        {
                            _animController?.AnimateCompactWidth(
                                false,
                                _viewModel.HasMedia,
                                _viewModel.IsDormant,
                                slowDormantGlide: _viewModel.IsDormant);
                        }
                        break;

                    case nameof(MainViewModel.IsVolumeHudVisible):
                        _animController?.AnimateVolumeHud(
                            _viewModel.IsVolumeHudVisible,
                            _viewModel.EffectiveVolumePercent,
                            _viewModel.IsExpanded,
                            _viewModel.HasMedia,
                            _viewModel.IsDormant,
                            _themeService.IsLightTheme);
                        break;

                    case nameof(MainViewModel.EffectiveVolumePercent):
                        if (_viewModel.IsVolumeHudVisible)
                        {
                            _animController?.UpdateElasticVolumeWidth(
                                _viewModel.EffectiveVolumePercent,
                                _viewModel.IsExpanded,
                                _viewModel.HasMedia,
                                _viewModel.IsDormant);
                        }
                        break;
                }
            });
        }

        private void ProgressTrackBorder_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double w = ProgressTrackBorder.ActualWidth;
            if (w > 0.0)
            {
                if (SquigglyPlayedCanvas != null) SquigglyPlayedCanvas.Width = w;
                if (LiquidWaveHost != null) LiquidWaveHost.Width = w;
                if (LiquidBodyClipHost != null) LiquidBodyClipHost.Width = w;
            }
            EnsureSquigglyWaveGeometry();
            UpdateProgressFill();
        }

        private void EnsureSquigglyWaveGeometry()
        {
            if (SquigglyWavePath == null || ProgressTrackBorder == null)
            {
                return;
            }

            double trackWidth = ProgressTrackBorder.ActualWidth > 0.0 ? ProgressTrackBorder.ActualWidth : 282.0;
            if (Math.Abs(trackWidth - _lastSquigglyTrackWidth) < 0.5 && SquigglyWavePath.Data != null)
            {
                return;
            }

            _lastSquigglyTrackWidth = trackWidth;

            if (SquigglyPlayedCanvas != null) SquigglyPlayedCanvas.Width = trackWidth;
            if (LiquidWaveHost != null) LiquidWaveHost.Width = trackWidth;
            if (LiquidBodyClipHost != null) LiquidBodyClipHost.Width = trackWidth;

            const double baselineY = 12.5;
            const double stepX = 1.5;
            const double frontPeriod = IslandAnimationController.SquigglyWavelength;
            const double backPeriod = IslandAnimationController.BackWaveWavelength;
            double frontTotalWidth = trackWidth + frontPeriod + 8.0;

            static double EvalFrontTopY(double x)
            {
                double t = (x / frontPeriod) * (2.0 * Math.PI);
                double raw = (0.50 * Math.Sin(t + 0.25))
                    + (0.30 * Math.Sin((2.0 * t) + 1.45))
                    + (0.20 * Math.Sin((3.0 * t) + 2.85));
                double norm = Math.Clamp((raw + 1.0) * 0.5, 0.0, 1.0);
                double crest = Math.Pow(norm, 1.15);
                return baselineY - (2.85 + (crest * 3.15));
            }

            static double EvalBackTopY(double x)
            {
                double t = (x / backPeriod) * (2.0 * Math.PI);
                double raw = (0.52 * Math.Sin(t + 1.95))
                    + (0.28 * Math.Sin((2.0 * t) + 0.45))
                    + (0.20 * Math.Sin((3.0 * t) + 4.15));
                double norm = Math.Clamp((raw + 1.0) * 0.5, 0.0, 1.0);
                double crest = Math.Pow(norm, 1.12);
                return baselineY - (3.05 + (crest * 3.85));
            }

            // 1) Front flat-bottom filled organic body
            var frontBody = new StreamGeometry();
            using (StreamGeometryContext ctx = frontBody.Open())
            {
                ctx.BeginFigure(new Point(0.0, baselineY), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(0.0, EvalFrontTopY(0.0)), isStroked: false, isSmoothJoin: false);
                for (double x = stepX; x <= frontTotalWidth; x += stepX)
                {
                    ctx.LineTo(new Point(x, EvalFrontTopY(x)), isStroked: false, isSmoothJoin: true);
                }
                ctx.LineTo(new Point(frontTotalWidth, baselineY), isStroked: false, isSmoothJoin: false);
            }
            frontBody.Freeze();
            SquigglyWavePath.Data = frontBody;

            // 2) Open top-ridge curve shared by the outer blurred halo and the crisp specular rim
            var frontTopEdge = new StreamGeometry();
            using (StreamGeometryContext ctx = frontTopEdge.Open())
            {
                ctx.BeginFigure(new Point(0.0, EvalFrontTopY(0.0)), isFilled: false, isClosed: false);
                for (double x = stepX; x <= frontTotalWidth; x += stepX)
                {
                    ctx.LineTo(new Point(x, EvalFrontTopY(x)), isStroked: true, isSmoothJoin: true);
                }
            }
            frontTopEdge.Freeze();
            if (LiquidGlowOuterPath != null)
            {
                LiquidGlowOuterPath.Data = frontTopEdge;
            }
            if (LiquidGlowBloomPath != null)
            {
                LiquidGlowBloomPath.Data = frontTopEdge;
            }
            if (LiquidRimPath != null)
            {
                LiquidRimPath.Data = frontTopEdge;
            }

            // 3) Secondary counter-drifting aurora layer (moves RIGHT, so pre-populate [-backPeriod .. trackWidth + 8])
            if (LiquidWaveBackPath != null)
            {
                double backStart = -backPeriod;
                double backEnd = trackWidth + 8.0;
                var backBody = new StreamGeometry();
                using (StreamGeometryContext ctx = backBody.Open())
                {
                    ctx.BeginFigure(new Point(backStart, baselineY), isFilled: true, isClosed: true);
                    ctx.LineTo(new Point(backStart, EvalBackTopY(backStart)), isStroked: false, isSmoothJoin: false);
                    for (double x = backStart + stepX; x <= backEnd; x += stepX)
                    {
                        ctx.LineTo(new Point(x, EvalBackTopY(x)), isStroked: false, isSmoothJoin: true);
                    }
                    ctx.LineTo(new Point(backEnd, baselineY), isStroked: false, isSmoothJoin: false);
                }
                backBody.Freeze();
                LiquidWaveBackPath.Data = backBody;
            }
        }

        private void UpdateProgressFill()
        {
            if (ProgressTrackBorder == null || ProgressTrackBorder.ActualWidth <= 0.0)
            {
                return;
            }

            EnsureSquigglyWaveGeometry();

            double trackWidth = ProgressTrackBorder.ActualWidth;
            double fillWidth = Math.Clamp(trackWidth * _viewModel.ProgressRatio, 0.0, trackWidth);
            double playedGap = _viewModel.IsLiveStream ? 0.0 : 2.6;
            double unplayedGap = _viewModel.IsLiveStream ? 0.0 : 4.5;
            double playedVisualWidth = _viewModel.IsLiveStream
                ? fillWidth
                : Math.Max(0.0, fillWidth - playedGap);
            double unplayedWidth = _viewModel.IsLiveStream
                ? Math.Max(0.0, trackWidth - fillWidth)
                : Math.Max(0.0, trackWidth - fillWidth - unplayedGap);

            if (FlatPlayedBar != null)
            {
                FlatPlayedBar.Width = playedVisualWidth;
            }

            if (FlatPlayedGlow != null)
            {
                FlatPlayedGlow.Width = playedVisualWidth;
            }

            if (SquigglyPlayedClip != null)
            {
                SquigglyPlayedClip.Rect = new Rect(0.0, 0.0, playedVisualWidth, 18.0);
            }

            if (LiquidBodyRoundedClip != null)
            {
                double corner = Math.Min(2.6, playedVisualWidth * 0.5);
                LiquidBodyRoundedClip.RadiusX = corner;
                LiquidBodyRoundedClip.RadiusY = corner;
                LiquidBodyRoundedClip.Rect = new Rect(0.0, 0.0, playedVisualWidth, 12.5);
            }

            if (SeekEdgeFeatherBrush != null)
            {
                double w = Math.Max(1.0, playedVisualWidth);
                SeekEdgeFeatherBrush.EndPoint = new Point(w, 0.0);

                if (playedVisualWidth <= 0.5)
                {
                    if (SeekFeatherStop1 != null) SeekFeatherStop1.Offset = 0.25;
                    if (SeekFeatherStop2 != null) SeekFeatherStop2.Offset = 0.50;
                    if (SeekFeatherStop3 != null) SeekFeatherStop3.Offset = 0.75;
                    if (SeekFeatherStop4 != null) SeekFeatherStop4.Offset = 0.90;
                }
                else
                {
                    double leftFade = Math.Min(15.0, w * 0.35);
                    double rightFade = _viewModel.IsLiveStream ? 0.0 : Math.Min(4.5, w * 0.15);

                    double o1 = Math.Clamp((leftFade * 0.38) / w, 0.0, 1.0);
                    double o2 = Math.Clamp(leftFade / w, o1, 1.0);
                    double o3 = Math.Clamp((w - rightFade) / w, o2, 1.0);
                    double o4 = Math.Clamp((w - (rightFade * 0.32)) / w, o3, 1.0);

                    if (SeekFeatherStop1 != null) SeekFeatherStop1.Offset = o1;
                    if (SeekFeatherStop2 != null) SeekFeatherStop2.Offset = o2;
                    if (SeekFeatherStop3 != null) SeekFeatherStop3.Offset = o3;
                    if (SeekFeatherStop4 != null) SeekFeatherStop4.Offset = o4;
                }

                if (SeekFeatherStop5 != null)
                {
                    SeekFeatherStop5.Color = _viewModel.IsLiveStream
                        ? Colors.White
                        : Colors.Transparent;
                }
            }

            if (ProgressUnplayedTrack != null)
            {
                ProgressUnplayedTrack.Width = unplayedWidth;
            }

            if (SeekThumbTranslate != null)
            {
                SeekThumbTranslate.X = fillWidth;
            }
        }

        private void Window_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            _viewModel.AdjustVolumeByWheel(e.Delta);
            e.Handled = true;
        }

        private void IslandHitBox_MouseEnter(object sender, MouseEventArgs e)
        {
            if (_viewModel.IsVisible && !_isHiddenByFullscreen)
            {
                _viewModel.OnMouseEnterIsland();
            }
        }

        private void IslandHitBox_MouseLeave(object sender, MouseEventArgs e)
        {
            _viewModel.OnMouseLeaveIsland();
        }

        private void IslandHitBox_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // While the compact Elastic Volume HUD is active, keep it strictly in pill mode
            // (never expand or drag-move the island while the user is adjusting volume)
            if (_viewModel.IsVolumeHudVisible && !_viewModel.IsExpanded)
            {
                e.Handled = true;
                return;
            }

            if (!_viewModel.IsExpanded)
            {
                _viewModel.IsExpanded = true;
                e.Handled = true;
                return;
            }

            _viewModel.CancelCollapseTimer();
            if (_viewModel.IsPinned)
            {
                // When Pin is ON, do not allow cursor dragging
                return;
            }

            if (e.ButtonState == MouseButtonState.Pressed)
            {
                _dragStartCursorDip = WindowPositioningHelper.GetCursorPositionInDips(this);
                _dragStartWindowLeft = Left;
                _dragStartWindowTop = Top;
                _isDragging = true;
                _viewModel.IsDraggingWindow = true;
                IslandHitBox.CaptureMouse();
                e.Handled = true;
            }
        }

        private void IslandHitBox_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                EndWindowDrag();
                return;
            }

            Point cursorDip = WindowPositioningHelper.GetCursorPositionInDips(this);
            Left = _dragStartWindowLeft + (cursorDip.X - _dragStartCursorDip.X);
            Top = _dragStartWindowTop + (cursorDip.Y - _dragStartCursorDip.Y);
        }

        private void IslandHitBox_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                EndWindowDrag();
                e.Handled = true;
            }
        }

        private void IslandHitBox_LostMouseCapture(object sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                EndWindowDrag();
            }
        }

        private void EndWindowDrag()
        {
            if (!_isDragging) return;

            _isDragging = false;
            if (IslandHitBox.IsMouseCaptured)
            {
                IslandHitBox.ReleaseMouseCapture();
            }

            _viewModel.IsDraggingWindow = false;
            _hasCustomPosition = true;

            var (cardW, cardH) = GetCurrentCardDimensions();
            bool expandDown = WindowPositioningHelper.AutoDetectAndClamp(
                this, _isExpandingDownwards, cardW, cardH, _viewModel.AllowTaskbarOverlay);
            ApplyExpandDirection(expandDown);

            ResumeHoverAfterCapture();
        }

        private void AlbumArtBorder_MouseEnter(object sender, MouseEventArgs e)
        {
            if (!_viewModel.IsExpanded || !_viewModel.HasMedia) return;
            AnimateAlbumArtScale(1.035, 140);
        }

        private void AlbumArtBorder_MouseLeave(object sender, MouseEventArgs e)
        {
            AnimateAlbumArtScale(1.0, 160);
        }

        private void AlbumArtBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!_viewModel.IsExpanded || !_viewModel.HasMedia) return;

            e.Handled = true;
            _viewModel.CancelCollapseTimer();
            AnimateAlbumArtScale(0.94, 70, bounceBackTo: AlbumArtBorder.IsMouseOver ? 1.035 : 1.0);
            _viewModel.ActivateMediaSource();
        }

        private void VolumeKeyHook_VolumeStepRequested(float delta)
        {
            Dispatcher.BeginInvoke(() => _viewModel.AdjustVolumeByStep(delta));
        }

        private void VolumeKeyHook_MuteToggleRequested()
        {
            Dispatcher.BeginInvoke(() => _viewModel.ToggleMute());
        }

        private void OnVolumeBoundaryNudge(int direction)
        {
            Dispatcher.BeginInvoke(() => _animController?.PlayVolumeBoundaryNudge(direction));
        }

        private void VolumeMuteHitArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            _viewModel.ToggleMute();
        }

        private void VolumeHudBorder_MouseEnter(object sender, MouseEventArgs e)
        {
            if (_viewModel.IsVolumeHudVisible)
            {
                _viewModel.SetVolumeHudScrubbing(true);
            }
        }

        private void VolumeHudBorder_MouseLeave(object sender, MouseEventArgs e)
        {
            if (!_isScrubbingVolume)
            {
                _viewModel.SetVolumeHudScrubbing(false);
            }
        }

        private void VolumeTrackHitArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            _isScrubbingVolume = true;
            _viewModel.SetVolumeHudScrubbing(true);
            VolumeTrackHitArea.CaptureMouse();
            ApplyVolumeFromTrackPointer(e);
        }

        private void VolumeTrackHitArea_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isScrubbingVolume) return;
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                EndVolumeScrub();
                return;
            }
            ApplyVolumeFromTrackPointer(e);
        }

        private void VolumeTrackHitArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isScrubbingVolume) return;
            e.Handled = true;
            ApplyVolumeFromTrackPointer(e);
            EndVolumeScrub();
        }

        private void VolumeTrackHitArea_LostMouseCapture(object sender, MouseEventArgs e)
        {
            if (_isScrubbingVolume)
            {
                EndVolumeScrub();
            }
        }

        private void ApplyVolumeFromTrackPointer(MouseEventArgs e)
        {
            double width = VolumeTrackHitArea.ActualWidth;
            if (width <= 1.0) return;
            double x = e.GetPosition(VolumeTrackHitArea).X;
            double ratio = Math.Clamp(x / width, 0.0, 1.0);
            _viewModel.SetVolumeByRatio(ratio);
        }

        private void EndVolumeScrub()
        {
            if (!_isScrubbingVolume) return;
            _isScrubbingVolume = false;
            if (VolumeTrackHitArea.IsMouseCaptured)
            {
                VolumeTrackHitArea.ReleaseMouseCapture();
            }
            _viewModel.SetVolumeHudScrubbing(false);
        }

        private void AnimateAlbumArtScale(double target, int durationMs, double? bounceBackTo = null)
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var dur = TimeSpan.FromMilliseconds(durationMs);
            var sx = new DoubleAnimation(target, dur) { EasingFunction = ease };
            var sy = new DoubleAnimation(target, dur) { EasingFunction = ease };

            if (bounceBackTo.HasValue)
            {
                double next = bounceBackTo.Value;
                sx.Completed += (_, _) => AnimateAlbumArtScale(next, 140);
            }

            AlbumArtClickScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
            AlbumArtClickScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
        }

        private void IslandBorder_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            _viewModel.IsExpanded = !_viewModel.IsExpanded;
            e.Handled = true;
        }

        private void SeekBarHitArea_MouseEnter(object sender, MouseEventArgs e)
        {
            if (_viewModel.IsLiveStream)
            {
                HideSeekHoverVisuals();
                return;
            }

            _isSeekHovered = true;
            _animController?.SetSeekInteractionState(true, _viewModel.IsLiveStream);
            AnimateSeekThumbState(targetScale: 1.22, targetHaloOpacity: 0.72, durationMs: 140);
            UpdateSeekTooltip(GetSeekRatioFromMouse(e), show: true);
        }

        private void SeekBarHitArea_MouseLeave(object sender, MouseEventArgs e)
        {
            _isSeekHovered = false;
            if (!_isScrubbingUi)
            {
                HideSeekHoverVisuals();
            }
        }

        private void SeekBarHitArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_viewModel.IsLiveStream || ProgressTrackBorder == null || ProgressTrackBorder.ActualWidth <= 0.0)
            {
                return;
            }

            _isScrubbingUi = true;
            _animController?.SetSeekInteractionState(true, _viewModel.IsLiveStream);
            _viewModel.BeginSeekScrub();
            SeekBarHitArea.CaptureMouse();

            double ratio = GetSeekRatioFromMouse(e);
            _viewModel.UpdateSeekPreview(ratio);
            UpdateProgressFill();
            AnimateSeekThumbState(targetScale: 1.32, targetHaloOpacity: 0.85, durationMs: 100);
            UpdateSeekTooltip(ratio, show: true);
            e.Handled = true;
        }

        private void SeekBarHitArea_MouseMove(object sender, MouseEventArgs e)
        {
            if (_viewModel.IsLiveStream)
            {
                HideSeekHoverVisuals();
                return;
            }

            double ratio = GetSeekRatioFromMouse(e);
            UpdateSeekTooltip(ratio, show: true);

            if (!_isScrubbingUi)
            {
                return;
            }

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                _ = FinishSeekScrubAsync(ratio);
                return;
            }

            _viewModel.UpdateSeekPreview(ratio);
            UpdateProgressFill();
        }

        private async void SeekBarHitArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isScrubbingUi) return;

            double ratio = GetSeekRatioFromMouse(e);
            e.Handled = true;
            await FinishSeekScrubAsync(ratio);
        }

        private async void SeekBarHitArea_LostMouseCapture(object sender, MouseEventArgs e)
        {
            if (_isScrubbingUi)
            {
                await FinishSeekScrubAsync(_viewModel.ProgressRatio);
            }
        }

        private async System.Threading.Tasks.Task FinishSeekScrubAsync(double ratio)
        {
            if (!_isScrubbingUi) return;

            _isScrubbingUi = false;
            if (SeekBarHitArea.IsMouseCaptured)
            {
                SeekBarHitArea.ReleaseMouseCapture();
            }

            await _viewModel.CommitSeekScrubAsync(ratio);
            UpdateProgressFill();

            if (SeekBarHitArea.IsMouseOver && !_viewModel.IsLiveStream)
            {
                _isSeekHovered = true;
                _animController?.SetSeekInteractionState(true, _viewModel.IsLiveStream);
                AnimateSeekThumbState(targetScale: 1.22, targetHaloOpacity: 0.72, durationMs: 120);
            }
            else
            {
                _isSeekHovered = false;
                HideSeekHoverVisuals();
            }

            ResumeHoverAfterCapture();
        }

        private void ResumeHoverAfterCapture()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                if (!IslandHitBox.IsMouseOver)
                {
                    _viewModel.OnMouseLeaveIsland();
                }
            });
        }

        private double GetSeekRatioFromMouse(MouseEventArgs e)
        {
            if (ProgressTrackBorder == null || ProgressTrackBorder.ActualWidth <= 0.0)
            {
                return 0.0;
            }
            Point pos = e.GetPosition(ProgressTrackBorder);
            return Math.Clamp(pos.X / ProgressTrackBorder.ActualWidth, 0.0, 1.0);
        }

        private void AnimateSeekThumbState(double targetScale, double targetHaloOpacity, int durationMs)
        {
            int fps = _animController?.MorphFps ?? 60;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var dur = TimeSpan.FromMilliseconds(durationMs);

            if (SeekThumbScale != null)
            {
                var sx = new DoubleAnimation(targetScale, dur) { EasingFunction = ease };
                var sy = new DoubleAnimation(targetScale, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(sx, fps);
                Timeline.SetDesiredFrameRate(sy, fps);

                SeekThumbScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                SeekThumbScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
            }

            if (SeekThumbHalo != null)
            {
                var haloOp = new DoubleAnimation(targetHaloOpacity, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(haloOp, fps);
                SeekThumbHalo.BeginAnimation(UIElement.OpacityProperty, haloOp);
            }
        }

        private void UpdateSeekTooltip(double ratio, bool show)
        {
            if (SeekTooltipBorder == null || SeekTooltipText == null || SeekTooltipTranslate == null ||
                ProgressTrackBorder == null || ProgressTrackBorder.ActualWidth <= 0.0)
            {
                return;
            }

            SeekTooltipText.Text = _viewModel.FormatTimeForRatio(ratio);

            double trackWidth = ProgressTrackBorder.ActualWidth;
            double tipWidth = SeekTooltipBorder.ActualWidth > 0.0 ? SeekTooltipBorder.ActualWidth : 38.0;
            double hoverX = Math.Clamp(ratio * trackWidth, 0.0, trackWidth);
            SeekTooltipTranslate.X = Math.Clamp(hoverX - (tipWidth / 2.0), 0.0, Math.Max(0.0, trackWidth - tipWidth));

            if (show)
            {
                int gen = ++_seekTooltipGeneration;
                int fps = _animController?.MorphFps ?? 60;
                if (SeekTooltipBorder.Visibility != Visibility.Visible)
                {
                    SeekTooltipBorder.Visibility = Visibility.Visible;
                    var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(120))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    Timeline.SetDesiredFrameRate(fadeIn, fps);
                    SeekTooltipBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                }
                else if (SeekTooltipBorder.Opacity < 0.99)
                {
                    var fadeIn = new DoubleAnimation(SeekTooltipBorder.Opacity, 1.0, TimeSpan.FromMilliseconds(100))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    Timeline.SetDesiredFrameRate(fadeIn, fps);
                    SeekTooltipBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                }
                _ = gen;
            }
        }

        private void HideSeekHoverVisuals()
        {
            _isSeekHovered = false;
            _animController?.SetSeekInteractionState(_isScrubbingUi, _viewModel.IsLiveStream);
            AnimateSeekThumbState(targetScale: 1.0, targetHaloOpacity: 0.48, durationMs: 140);

            if (SeekTooltipBorder == null || SeekTooltipBorder.Visibility != Visibility.Visible)
            {
                return;
            }

            int gen = ++_seekTooltipGeneration;
            int fps = _animController?.MorphFps ?? 60;
            var fadeOut = new DoubleAnimation(SeekTooltipBorder.Opacity, 0.0, TimeSpan.FromMilliseconds(120))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            Timeline.SetDesiredFrameRate(fadeOut, fps);
            fadeOut.Completed += (_, _) =>
            {
                if (gen == _seekTooltipGeneration && SeekTooltipBorder != null)
                {
                    SeekTooltipBorder.Visibility = Visibility.Collapsed;
                    SeekTooltipBorder.BeginAnimation(UIElement.OpacityProperty, null);
                    SeekTooltipBorder.Opacity = 0.0;
                }
            };
            SeekTooltipBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }
    }
}
