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
        private const int MA_NOACTIVATE = 3;

        private readonly MainViewModel _viewModel;
        private readonly AppSettings _settings;
        private readonly FullscreenDetectionService _fullscreenDetector;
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
        private int _seekTooltipGeneration;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong", SetLastError = true)]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong", SetLastError = true)]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            _settings = viewModel.Settings;
            DataContext = _viewModel;

            _fullscreenDetector = new FullscreenDetectionService(() => _hwnd);
            _fullscreenDetector.FullscreenChanged += FullscreenDetector_FullscreenChanged;

            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            _viewModel.RequestResetPosition += OnRequestResetPosition;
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
            return IntPtr.Zero;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _animController = new IslandAnimationController(new IslandAnimationTargets
            {
                Window = this,
                IslandBorder = IslandBorder,
                IslandContentClip = IslandContentClip,
                CompactContentGrid = CompactContentGrid,
                ExpandedContentGrid = ExpandedContentGrid,
                CompactScale = CompactScale,
                ExpandedScale = ExpandedScale,
                ExpandedTranslate = ExpandedTranslate,
                CompactAmbientBackground = CompactAmbientBackground,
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
                VolumeFillStop1 = VolumeFillStop1,
                VolumeFillStop2 = VolumeFillStop2,
                SeekThumbHaloBrush = SeekThumbHaloBrush,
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
                VolumeHudBorder = VolumeHudBorder
            });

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
            _viewModel.IsCursorInsideIsland = IsCursorInsideIsland;
            _fullscreenDetector.Start();
            _fullscreenDetector.SetEnabled(_viewModel.IsMasterEnabled);

            _animController.ApplyPerformanceMode(_viewModel.EffectivePerformanceMode);
            _animController.UpdateAmbientColors(_viewModel.PrimaryColor, _viewModel.SecondaryColor, 0);

            if (_viewModel.IsExpanded)
            {
                _animController.AnimateIslandState(true, _viewModel.HasMedia, _viewModel.PrimaryColor, _viewModel.SecondaryColor, _isExpandingDownwards);
            }
            else
            {
                _animController.AnimateCompactWidth(false, _viewModel.HasMedia);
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

            _animController.SyncActiveAnimations(
                _viewModel.IsVisible,
                _isHiddenByFullscreen,
                _viewModel.IsExpanded,
                _viewModel.IsPlaying);
        }

        private void MainWindow_Closed(object? sender, EventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            _fullscreenDetector.FullscreenChanged -= FullscreenDetector_FullscreenChanged;
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            _viewModel.RequestResetPosition -= OnRequestResetPosition;
            _viewModel.IsCursorInsideIsland = null;

            _hwndSource?.RemoveHook(WndProc);
            _hwndSource = null;

            _animController?.StopAll();
            _fullscreenDetector.Dispose();
        }

        private void OnRequestResetPosition()
        {
            Dispatcher.BeginInvoke(RepositionWindow);
        }

        public void RepositionWindow()
        {
            _hasCustomPosition = false;
            bool expandDown = WindowPositioningHelper.RepositionToDefault(
                this, _viewModel.IslandPosition, _viewModel.EdgeDistance);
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
            double width = IslandBorder.ActualWidth > 0
                ? IslandBorder.ActualWidth
                : (_viewModel.IsExpanded
                    ? WindowPositioningHelper.ExpandedWidth
                    : (_viewModel.HasMedia ? WindowPositioningHelper.CompactMediaWidth : WindowPositioningHelper.CompactIdleWidth));

            double height = IslandBorder.ActualHeight > 0
                ? IslandBorder.ActualHeight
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
                    bool expandDown = WindowPositioningHelper.AutoDetectAndClamp(this, _isExpandingDownwards, w, h);
                    ApplyExpandDirection(expandDown);
                }
            });
        }

        private void FullscreenDetector_FullscreenChanged(object? sender, bool isFullscreen)
        {
            Dispatcher.BeginInvoke(() =>
            {
                _isHiddenByFullscreen = isFullscreen;
                _viewModel.SetHiddenByFullscreen(isFullscreen);
                _animController?.AnimateVisibility(_viewModel.IsVisible, _isHiddenByFullscreen);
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
                        UpdateProgressFill();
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
                        if (_viewModel.IsMasterEnabled && !_viewModel.IsPinned && _hasCustomPosition)
                        {
                            RepositionWindow();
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
                        if (_viewModel.IsLiveStream)
                        {
                            HideSeekHoverVisuals();
                        }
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
                        if (!_viewModel.IsExpanded)
                        {
                            _animController?.AnimateCompactWidth(false, _viewModel.HasMedia);
                        }
                        break;

                    case nameof(MainViewModel.IsVolumeHudVisible):
                        _animController?.AnimateVolumeHud(_viewModel.IsVolumeHudVisible);
                        break;
                }
            });
        }

        private void ProgressTrackBorder_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateProgressFill();
        }

        private void UpdateProgressFill()
        {
            if (ProgressFillBorder != null && ProgressTrackBorder != null && ProgressTrackBorder.ActualWidth > 0.0)
            {
                double fillWidth = Math.Max(0.0, ProgressTrackBorder.ActualWidth * _viewModel.ProgressRatio);
                ProgressFillBorder.Width = fillWidth;
                if (SeekThumbTranslate != null)
                {
                    SeekThumbTranslate.X = fillWidth;
                }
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
            bool expandDown = WindowPositioningHelper.AutoDetectAndClamp(this, _isExpandingDownwards, cardW, cardH);
            ApplyExpandDirection(expandDown);

            ResumeHoverAfterCapture();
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

            AnimateSeekThumbScale(1.0, 140);
            UpdateSeekTooltip(GetSeekRatioFromMouse(e), show: true);
        }

        private void SeekBarHitArea_MouseLeave(object sender, MouseEventArgs e)
        {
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
            _viewModel.BeginSeekScrub();
            SeekBarHitArea.CaptureMouse();

            double ratio = GetSeekRatioFromMouse(e);
            _viewModel.UpdateSeekPreview(ratio);
            UpdateProgressFill();
            AnimateSeekThumbScale(1.18, 100);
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
                AnimateSeekThumbScale(1.0, 120);
            }
            else
            {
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

        private void AnimateSeekThumbScale(double targetScale, int durationMs)
        {
            if (SeekThumbScale == null) return;

            int fps = _animController?.MorphFps ?? 60;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var dur = TimeSpan.FromMilliseconds(durationMs);

            var sx = new DoubleAnimation(targetScale, dur) { EasingFunction = ease };
            var sy = new DoubleAnimation(targetScale, dur) { EasingFunction = ease };
            Timeline.SetDesiredFrameRate(sx, fps);
            Timeline.SetDesiredFrameRate(sy, fps);

            SeekThumbScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
            SeekThumbScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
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
            AnimateSeekThumbScale(0.0, 140);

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
