using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using DynamicIslandMedia.Models;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace DynamicIslandMedia.Helpers
{
    public enum NotchEdge
    {
        None,
        Top,
        Bottom
    }

    public sealed class IslandAnimationTargets
    {
        public Window? Window { get; init; }
        public Border? IslandBorder { get; init; }
        public Grid? IslandContentGrid { get; init; }
        public Path? NotchShellFillPath { get; init; }
        public Path? NotchShellStrokePath { get; init; }
        public Border? BottomHoverBuffer { get; init; }
        public RectangleGeometry? IslandContentClip { get; init; }
        public FrameworkElement? CompactContentGrid { get; init; }
        public FrameworkElement? MediaPillContent { get; init; }
        public ScaleTransform? MediaPillScale { get; init; }
        public FrameworkElement? IdlePillContent { get; init; }
        public ScaleTransform? IdleContentScale { get; init; }
        public FrameworkElement? DormantPillContent { get; init; }
        public ScaleTransform? DormantContentScale { get; init; }
        public SolidColorBrush? DormantWeekdayBrush { get; init; }
        public SolidColorBrush? DormantDividerBrush { get; init; }
        public SolidColorBrush? DormantDateBrush { get; init; }
        public SolidColorBrush? DormantSurfaceBrush { get; init; }
        public SolidColorBrush? DormantCardBorderBrush { get; init; }
        public SolidColorBrush? DormantSleeveBrush { get; init; }
        public FrameworkElement? ExpandedContentGrid { get; init; }
        public ScaleTransform? CompactScale { get; init; }
        public TranslateTransform? CompactCenterTranslate { get; init; }
        public ScaleTransform? ExpandedScale { get; init; }
        public TranslateTransform? ExpandedTranslate { get; init; }
        public TranslateTransform? ExpandedCenterTranslate { get; init; }
        public Border? CompactAmbientBackground { get; init; }
        public Border? CompactAmbientSheen { get; init; }
        public FrameworkElement? ExpandedBackground { get; init; }
        public TranslateTransform? ExpandedBackgroundOffset { get; init; }
        public Border? AlbumArtBorder { get; init; }
        public GradientStop? CompactColorStop1 { get; init; }
        public GradientStop? CompactColorStopMid { get; init; }
        public GradientStop? CompactColorStop2 { get; init; }
        public GradientStop? IslandBorderStop1 { get; init; }
        public GradientStop? IslandBorderStopMid { get; init; }
        public GradientStop? IslandBorderStop2 { get; init; }
        public GradientStop? ExpandedColorStop1 { get; init; }
        public GradientStop? ExpandedColorStopMid1 { get; init; }
        public GradientStop? ExpandedColorStopMid2 { get; init; }
        public GradientStop? ExpandedColorStop2 { get; init; }
        public GradientStop? RadialColorStop1 { get; init; }
        public GradientStop? RadialColorStop2 { get; init; }
        public GradientStop? SeekFillStop1 { get; init; }
        public GradientStop? SeekFillStop2 { get; init; }
        public GradientStop? SeekFillStop3 { get; init; }
        public GradientStop? SeekBackStop1 { get; init; }
        public GradientStop? SeekBackStop2 { get; init; }
        public GradientStop? SeekBackStop3 { get; init; }
        public GradientStop? SeekBackRimStop1 { get; init; }
        public GradientStop? SeekBackRimStop2 { get; init; }
        public GradientStop? SeekBackRimStop3 { get; init; }
        public GradientStop? SeekFloorStop1 { get; init; }
        public GradientStop? SeekFloorStop2 { get; init; }
        public GradientStop? FlatSeekFillStop1 { get; init; }
        public GradientStop? FlatSeekFillStop2 { get; init; }
        public GradientStop? FlatSeekFillStop3 { get; init; }
        public GradientStop? FlatSeekFillStop4 { get; init; }
        public GradientStop? FlatSeekFillStop5 { get; init; }
        public GradientStop? FlatGlowStop1 { get; init; }
        public GradientStop? FlatGlowStop2 { get; init; }
        public GradientStop? FlatRimStop1 { get; init; }
        public GradientStop? FlatRimStop2 { get; init; }
        public GradientStop? PlayGlowStop1 { get; init; }
        public GradientStop? PlayGlowStop2 { get; init; }
        public GradientStop? VolumeFillStop1 { get; init; }
        public GradientStop? VolumeFillStop2 { get; init; }
        public GradientStop? IdleBadgeStop1 { get; init; }
        public GradientStop? IdleBadgeStop2 { get; init; }
        public SolidColorBrush? IdleBadgeBorderBrush { get; init; }
        public SolidColorBrush? IdleNoteEchoBrush { get; init; }
        public GradientStop? IdleNoteStop1 { get; init; }
        public GradientStop? IdleNoteStop2 { get; init; }
        public SolidColorBrush? IdleNoteHeadLeftBrush { get; init; }
        public SolidColorBrush? IdleNoteHeadRightBrush { get; init; }
        public SolidColorBrush? IdleMiniBar1Brush { get; init; }
        public SolidColorBrush? IdleMiniBar2Brush { get; init; }
        public SolidColorBrush? IdleMiniBar3Brush { get; init; }
        public GradientStop? SeekThumbHaloStop1 { get; init; }
        public GradientStop? SeekThumbHaloStop2 { get; init; }
        public GradientStop? SeekThumbHaloStop3 { get; init; }
        public FrameworkElement? LiquidWaveHost { get; init; }
        public ScaleTransform? SquigglyAmplitudeScale { get; init; }
        public TranslateTransform? SquigglyPhaseTranslate { get; init; }
        public TranslateTransform? LiquidBackPhaseTranslate { get; init; }
        public FrameworkElement? FlatPlayedBar { get; init; }
        public FrameworkElement? FlatPlayedGlow { get; init; }
        public FrameworkElement? CompactAlbumArtHost { get; init; }
        public ScaleTransform? CompactArtSwitchScale { get; init; }
        public TranslateTransform? CompactArtSwitchTranslate { get; init; }
        public FrameworkElement? CompactTrackTitleText { get; init; }
        public TranslateTransform? CompactTitleSwitchTranslate { get; init; }
        public FrameworkElement? CompactArtistText { get; init; }
        public TranslateTransform? CompactArtistSwitchTranslate { get; init; }
        public FrameworkElement? ExpandedAlbumArtInner { get; init; }
        public ScaleTransform? ExpandedArtSwitchScale { get; init; }
        public TranslateTransform? ExpandedArtSwitchTranslate { get; init; }
        public FrameworkElement? ExpandedTrackTitleText { get; init; }
        public TranslateTransform? ExpandedTitleSwitchTranslate { get; init; }
        public FrameworkElement? ExpandedArtistText { get; init; }
        public TranslateTransform? ExpandedArtistSwitchTranslate { get; init; }
        public RotateTransform? GradientRotate { get; init; }
        public TranslateTransform? GradientTranslate { get; init; }
        public ScaleTransform? GradientScale { get; init; }
        public TranslateTransform? RadialTranslate { get; init; }
        public ScaleTransform? RadialScale { get; init; }
        public ScaleTransform? WaveScale1 { get; init; }
        public ScaleTransform? WaveScale2 { get; init; }
        public ScaleTransform? WaveScale3 { get; init; }
        public ScaleTransform? WaveScale4 { get; init; }
        public Border? WaveBar1 { get; init; }
        public Border? WaveBar2 { get; init; }
        public Border? WaveBar3 { get; init; }
        public Border? WaveBar4 { get; init; }
        public Border? VolumeHudBorder { get; init; }
        public ScaleTransform? VolumeHudScale { get; init; }
        public SolidColorBrush? VolumeForegroundBrush { get; init; }
        public SolidColorBrush? VolumeTrackBrush { get; init; }
        public TranslateTransform? VolumeHudNudgeTranslate { get; init; }
        public FrameworkElement? MediaAppBadge { get; init; }
        public ScaleTransform? MediaAppBadgeScale { get; init; }
        public FrameworkElement? NoMediaBadge { get; init; }
        public ScaleTransform? NoMediaBadgeScale { get; init; }
        public FrameworkElement? DormantDateBadge { get; init; }
        public ScaleTransform? DormantDateBadgeScale { get; init; }
        public FrameworkElement? MediaExpandedGrid { get; init; }
        public ScaleTransform? MediaExpandedScale { get; init; }
        public FrameworkElement? NoMediaExpandedGrid { get; init; }
        public ScaleTransform? NoMediaExpandedScale { get; init; }
        public FrameworkElement? DormantExpandedGrid { get; init; }
        public ScaleTransform? DormantExpandedScale { get; init; }
        public SolidColorBrush? PinActiveForegroundBrush { get; init; }
        public SolidColorBrush? PinActiveBackgroundBrush { get; init; }
        public SolidColorBrush? PinActiveBorderBrush { get; init; }
    }

    public sealed class IslandAnimationController
    {
        private enum MorphKind
        {
            None,
            Expand,
            Collapse,
            CompactWidth
        }

        private enum ExpandedStage
        {
            Media,
            NoMedia,
            Dormant
        }

        private ExpandedStage _expandedStage = ExpandedStage.Media;
        private int _expandedStageGeneration;

        private const double BackgroundOvershootBleed = 6.0;
        private const double BackgroundHorizontalBleed = 54.0;
        public const double SquigglyWavelength = 336.0;
        public const double BackWaveWavelength = 418.0;

        private static readonly Color ActiveShellColor = Color.FromArgb(0xFF, 0x0B, 0x0B, 0x10);
        private static readonly Color DormantDarkShellColor = Color.FromArgb(0xFF, 0x0A, 0x0A, 0x0A);
        private static readonly Color DormantLightShellColor = Color.FromArgb(0xFF, 0xF5, 0xF5, 0xF7);
        private static readonly DropShadowEffect BalancedArtShadow = CreateFrozenShadow(10.0, 2.0, 0.35);
        private static readonly DropShadowEffect HighArtShadow = CreateFrozenShadow(14.0, 2.0, 0.45);
        private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;

        private readonly IslandAnimationTargets _targets;
        private readonly SolidColorBrush _shellFillBrush = new(ActiveShellColor);
        private ClockGroup? _waterClock;
        private int _waterClockFps;

        private PerformanceMode _performanceMode = PerformanceMode.Balanced;
        private int _waterFps = 24;
        private int _waveFps = 24;
        private int _morphFps = 60;

        private int _visibilityGeneration;
        private int _volumeHudGeneration;
        private int _seekWaveGeneration;
        private int _dormantGeneration;

        private NotchEdge _notchEdge = NotchEdge.None;
        private bool _isDormant;
        private bool _isLightTheme;
        private const double CompactOuterRadius = 14.0;
        private const double ExpandedOuterRadius = 23.0;
        private double _currentLogicalWidth = WindowPositioningHelper.CompactMediaWidth;
        private double _currentLogicalHeight = WindowPositioningHelper.CompactHeight;
        private double _currentLogicalRadius = CompactOuterRadius;

        private bool _isMorphing;
        private bool _isRenderingHooked;
        private bool _hasHighResTimer;
        private bool _isWaterRunning;
        private bool _isWaveRunning;
        private bool _isSquigglyRunning;
        private bool _isSquigglyWaving;
        private bool _isSeekInteracting;
        private bool _isLiveStream;
        private bool _isVolumeHudActive;

        private MorphKind _morphKind = MorphKind.None;
        private long _morphStartTimestamp;
        private long _lastMorphFrameTimestamp;
        private double _morphDurationMs;
        private double _morphDamping;
        private double _morphOmega;
        private bool _morphExpandDownwards;
        private bool _isRetargeting;
        private double _morphTargetCompactWidth;
        private double _morphTargetCompactHeight = WindowPositioningHelper.CompactHeight;

        private double _startWidth;
        private double _startHeight;
        private double _startOuterRadius;
        private double _startCompactOpacity;
        private double _startCompactScale;
        private double _startCompactBgOpacity;
        private double _startExpandedOpacity;
        private double _startExpandedScale;
        private double _startExpandedTranslateY;
        private double _startExpandedBackgroundOpacity;

        private bool _lastIsVisible;
        private bool _lastIsHiddenByFullscreen;
        private bool _lastIsExpanded;
        private bool _lastIsPlaying;

        private bool _hasAmbientColors;
        private Color _lastColor1;
        private Color _lastColor2;

        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
        private static extern uint TimeBeginPeriod(uint uMilliseconds);

        [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
        private static extern uint TimeEndPeriod(uint uMilliseconds);

        public int MorphFps => _morphFps;
        public double CurrentLogicalWidth => _currentLogicalWidth;
        public double CurrentLogicalHeight => _currentLogicalHeight;

        public IslandAnimationController(IslandAnimationTargets targets)
        {
            _targets = targets ?? throw new ArgumentNullException(nameof(targets));

            if (targets.IslandBorder is { } border)
            {
                border.Background = _shellFillBrush;
                if (targets.ExpandedBackground is { } background)
                {
                    background.Width = WindowPositioningHelper.ExpandedWidth + BackgroundHorizontalBleed;
                    background.Height = WindowPositioningHelper.ExpandedHeight + BackgroundOvershootBleed;
                }
            }

            if (targets.NotchShellFillPath is { } notchFill)
            {
                notchFill.Fill = _shellFillBrush;
            }
        }

        public void SetNotchEdge(NotchEdge edge)
        {
            if (_notchEdge == edge) return;
            _notchEdge = edge;

            if (!_isMorphing && !_lastIsExpanded)
            {
                _currentLogicalHeight = ResolveCompactHeight(_lastHasMedia, _isDormant, edge);
            }

            SetIslandShape(_currentLogicalWidth, _currentLogicalHeight, _currentLogicalRadius);
        }

        private bool _lastHasMedia = true;

        private static double ResolveCompactHeight(bool hasMedia, bool isDormant, NotchEdge edge) =>
            edge == NotchEdge.None
                ? WindowPositioningHelper.CompactHeight
                : (!hasMedia && isDormant
                    ? WindowPositioningHelper.CompactDormantNotchHeight
                    : WindowPositioningHelper.CompactNotchHeight);

        ~IslandAnimationController()
        {
            ReleaseHighResTimer();
        }

        public void ApplyPerformanceMode(PerformanceMode mode)
        {
            _performanceMode = mode;

            switch (mode)
            {
                case PerformanceMode.Eco:
                    _waterFps = 0;
                    _waveFps = 18;
                    _morphFps = 45;
                    if (_targets.AlbumArtBorder != null)
                    {
                        _targets.AlbumArtBorder.Effect = null;
                    }
                    break;

                case PerformanceMode.High:
                    _waterFps = 45; // Thermal safety cap
                    _waveFps = 40;
                    _morphFps = 120;
                    if (_targets.AlbumArtBorder != null)
                    {
                        _targets.AlbumArtBorder.Effect = HighArtShadow;
                    }
                    break;

                case PerformanceMode.Balanced:
                default:
                    _waterFps = 24;
                    _waveFps = 24;
                    _morphFps = 60;
                    if (_targets.AlbumArtBorder != null)
                    {
                        _targets.AlbumArtBorder.Effect = BalancedArtShadow;
                    }
                    break;
            }

            if (_isWaveRunning && !_isMorphing)
            {
                StartWaveMotion();
            }

            if (_performanceMode == PerformanceMode.Eco)
            {
                PauseWaterMotion();
            }
            else if (_lastIsVisible && !_lastIsHiddenByFullscreen && _lastIsExpanded && !_isMorphing)
            {
                StartWaterMotion();
            }
            else
            {
                EnsureWaterClockPrewarmed();
            }

            SyncSquigglySeekWave();
        }

        public void AnimateVisibility(bool isVisible, bool isHiddenByFullscreen)
        {
            Window? window = _targets.Window;
            if (window == null) return;

            int gen = ++_visibilityGeneration;
            bool shouldShow = isVisible && !isHiddenByFullscreen;

            if (shouldShow)
            {
                double fromOpacity = window.Visibility == Visibility.Visible ? window.Opacity : 0.0;
                window.Visibility = Visibility.Visible;

                var fadeIn = new DoubleAnimation(fromOpacity, 1.0, TimeSpan.FromMilliseconds(260))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                Timeline.SetDesiredFrameRate(fadeIn, _morphFps);
                window.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                return;
            }

            if (window.Visibility != Visibility.Visible)
            {
                window.BeginAnimation(UIElement.OpacityProperty, null);
                window.Opacity = 0.0;
                return;
            }

            var fadeOut = new DoubleAnimation(window.Opacity, 0.0, TimeSpan.FromMilliseconds(isHiddenByFullscreen ? 150 : 240))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            Timeline.SetDesiredFrameRate(fadeOut, _morphFps);
            fadeOut.Completed += (_, _) =>
            {
                if (gen == _visibilityGeneration && _targets.Window != null)
                {
                    _targets.Window.Visibility = Visibility.Collapsed;
                    _targets.Window.BeginAnimation(UIElement.OpacityProperty, null);
                    _targets.Window.Opacity = 0.0;
                }
            };
            window.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        public void AnimateIslandState(
            bool expand,
            bool hasMedia,
            Color c1,
            Color c2,
            bool expandDownwards = false)
        {
            Border? islandBorder = _targets.IslandBorder;
            FrameworkElement? compactGrid = _targets.CompactContentGrid;
            FrameworkElement? expandedGrid = _targets.ExpandedContentGrid;
            Border? compactBg = _targets.CompactAmbientBackground;
            FrameworkElement? expandedBackground = _targets.ExpandedBackground;

            double targetCompactWidth = hasMedia
                ? WindowPositioningHelper.CompactMediaWidth
                : WindowPositioningHelper.CompactIdleWidth;

            if ((expand && _morphKind == MorphKind.Expand) ||
                (!expand && _morphKind == MorphKind.Collapse && _morphTargetCompactWidth == targetCompactWidth))
            {
                return;
            }

            _isRetargeting = _morphKind is MorphKind.Expand or MorphKind.Collapse;
            _startWidth = _currentLogicalWidth > 0.0
                ? _currentLogicalWidth
                : (expand ? targetCompactWidth : WindowPositioningHelper.ExpandedWidth);
            _startHeight = _currentLogicalHeight > 0.0
                ? _currentLogicalHeight
                : (expand ? ResolveCompactHeight(hasMedia, _isDormant, _notchEdge) : WindowPositioningHelper.ExpandedHeight);
            _startOuterRadius = _currentLogicalRadius > 0.0
                ? _currentLogicalRadius
                : (expand ? CompactOuterRadius : ExpandedOuterRadius);

            _startCompactBgOpacity = compactBg != null && compactBg.Visibility == Visibility.Visible
                ? compactBg.Opacity
                : 0.0;
            _startExpandedBackgroundOpacity = expandedBackground != null && expandedBackground.Visibility == Visibility.Visible
                ? expandedBackground.Opacity
                : 0.0;

            _morphExpandDownwards = expandDownwards;
            _morphTargetCompactWidth = targetCompactWidth;

            if (expand)
            {
                UpdateAmbientColors(c1, c2, 0);
                SetIslandShape(_startWidth, _startHeight, _startOuterRadius);

                bool compactWasVisible = compactGrid?.Visibility == Visibility.Visible;
                _startCompactOpacity = compactWasVisible ? compactGrid!.Opacity : 0.0;
                _startCompactScale = compactWasVisible && _targets.CompactScale != null ? _targets.CompactScale.ScaleX : 1.0;

                bool expandedWasVisible = expandedGrid?.Visibility == Visibility.Visible;
                _startExpandedOpacity = expandedWasVisible ? expandedGrid!.Opacity : 0.0;
                _startExpandedScale = expandedWasVisible && _targets.ExpandedScale != null ? _targets.ExpandedScale.ScaleX : 0.92;
                _startExpandedTranslateY = expandedWasVisible && _targets.ExpandedTranslate != null
                    ? _targets.ExpandedTranslate.Y
                    : (expandDownwards ? -8.0 : 8.0);

                if (compactBg != null && _startCompactBgOpacity > 0.0)
                {
                    compactBg.BeginAnimation(UIElement.OpacityProperty, null);
                    compactBg.Visibility = Visibility.Visible;
                }

                if (expandedBackground != null)
                {
                    expandedBackground.BeginAnimation(UIElement.OpacityProperty, null);
                    expandedBackground.Opacity = _startExpandedBackgroundOpacity;
                    expandedBackground.Visibility = Visibility.Visible;
                }

                if (expandedGrid != null)
                {
                    expandedGrid.Opacity = _startExpandedOpacity;
                    expandedGrid.Visibility = Visibility.Visible;
                }

                if (_targets.ExpandedScale != null)
                {
                    _targets.ExpandedScale.ScaleX = _startExpandedScale;
                    _targets.ExpandedScale.ScaleY = _startExpandedScale;
                }

                if (_targets.ExpandedTranslate != null)
                {
                    _targets.ExpandedTranslate.Y = _startExpandedTranslateY;
                }

                _morphKind = MorphKind.Expand;
                _morphDurationMs = 520.0;
                _morphDamping = 1.0;
                _morphOmega = 7.4;
            }
            else
            {
                bool expandedWasVisible = expandedGrid?.Visibility == Visibility.Visible;
                _startExpandedOpacity = expandedWasVisible ? expandedGrid!.Opacity : 0.0;
                _startExpandedScale = expandedWasVisible && _targets.ExpandedScale != null ? _targets.ExpandedScale.ScaleX : 1.0;
                _startExpandedTranslateY = expandedWasVisible && _targets.ExpandedTranslate != null ? _targets.ExpandedTranslate.Y : 0.0;

                bool compactWasVisible = compactGrid?.Visibility == Visibility.Visible;
                _startCompactOpacity = compactWasVisible ? compactGrid!.Opacity : 0.0;
                _startCompactScale = compactWasVisible && _targets.CompactScale != null ? _targets.CompactScale.ScaleX : 0.94;

                if (expandedBackground != null)
                {
                    expandedBackground.BeginAnimation(UIElement.OpacityProperty, null);
                    expandedBackground.Opacity = _startExpandedBackgroundOpacity;
                }

                if (compactBg != null)
                {
                    compactBg.BeginAnimation(UIElement.OpacityProperty, null);
                    compactBg.Opacity = _startCompactBgOpacity;
                    if (!_isDormant || _startCompactBgOpacity > 0.0)
                    {
                        compactBg.Visibility = Visibility.Visible;
                    }
                }

                if (compactGrid != null)
                {
                    compactGrid.Opacity = _startCompactOpacity;
                    compactGrid.Visibility = Visibility.Visible;
                }

                if (_targets.CompactScale != null)
                {
                    _targets.CompactScale.ScaleX = _startCompactScale;
                    _targets.CompactScale.ScaleY = _startCompactScale;
                }

                _morphKind = MorphKind.Collapse;
                _morphDurationMs = 440.0;
                _morphDamping = 1.0;
                _morphOmega = 6.5;
            }

            StartMorphLoop();
        }

        public void AnimateCompactWidth(bool isExpanded, bool hasMedia, bool isDormant = false, bool slowDormantGlide = false)
        {
            _lastHasMedia = hasMedia;
            if (isExpanded || _isVolumeHudActive || _targets.IslandBorder == null) return;

            double targetWidth = hasMedia
                ? WindowPositioningHelper.CompactMediaWidth
                : (isDormant
                    ? WindowPositioningHelper.CompactDormantWidth
                    : WindowPositioningHelper.CompactIdleWidth);
            double targetHeight = ResolveCompactHeight(hasMedia, isDormant, _notchEdge);

            if (_isMorphing && _morphKind == MorphKind.Collapse)
            {
                AnimateIslandState(false, hasMedia, _lastColor1, _lastColor2, _morphExpandDownwards);
                return;
            }

            if (_morphKind == MorphKind.Expand ||
                (_morphKind == MorphKind.CompactWidth &&
                 Math.Abs(_morphTargetCompactWidth - targetWidth) < 0.1 &&
                 Math.Abs(_morphTargetCompactHeight - targetHeight) < 0.1))
            {
                return;
            }

            _startWidth = _currentLogicalWidth > 0.0 ? _currentLogicalWidth : targetWidth;
            _startHeight = _currentLogicalHeight > 0.0 ? _currentLogicalHeight : targetHeight;
            if (Math.Abs(_startWidth - targetWidth) < 0.1 &&
                Math.Abs(_startHeight - targetHeight) < 0.1 &&
                !_isMorphing)
            {
                return;
            }

            _morphTargetCompactWidth = targetWidth;
            _morphTargetCompactHeight = targetHeight;
            _morphKind = MorphKind.CompactWidth;
            _morphDurationMs = slowDormantGlide ? 1900.0 : 340.0;
            _morphDamping = 1.0;
            _morphOmega = slowDormantGlide ? 3.6 : 6.5;

            StartMorphLoop();
        }

        public void SetCompactWidthImmediate(bool hasMedia, bool isDormant)
        {
            _lastHasMedia = hasMedia;
            double targetWidth = hasMedia
                ? WindowPositioningHelper.CompactMediaWidth
                : (isDormant
                    ? WindowPositioningHelper.CompactDormantWidth
                    : WindowPositioningHelper.CompactIdleWidth);
            double targetHeight = ResolveCompactHeight(hasMedia, isDormant, _notchEdge);
            SetIslandShape(targetWidth, targetHeight, CompactOuterRadius);
        }

        public void SetCompactPresenceState(bool hasMedia, bool isDormant, bool isLightTheme, bool animate)
        {
            _lastHasMedia = hasMedia;
            bool enteringDormant = !hasMedia && isDormant;
            bool wasDormant = _isDormant;
            _isDormant = enteringDormant;
            _isLightTheme = isLightTheme;
            int gen = ++_dormantGeneration;

            FrameworkElement? mediaPill = _targets.MediaPillContent;
            FrameworkElement? idleContent = _targets.IdlePillContent;
            FrameworkElement? dormantContent = _targets.DormantPillContent;
            Border? compactBg = _targets.CompactAmbientBackground;

            ApplyDormantTypographyColors(isLightTheme, durationMs: animate && enteringDormant && wasDormant ? 450 : 0);
            ApplyVolumeHudColors(enteringDormant, isLightTheme, animate ? 320 : 0);
            SyncExpandedPresenceState(hasMedia, enteringDormant, animate);

            if (hasMedia)
            {
                // Stage 1: Active media — smoothly crossfade out idle/dormant and bloom MediaPillContent in
                if (!animate)
                {
                    SetCompactLayerImmediate(idleContent, _targets.IdleContentScale, visible: false);
                    SetCompactLayerImmediate(dormantContent, _targets.DormantContentScale, visible: false);
                    SetCompactLayerImmediate(mediaPill, _targets.MediaPillScale, visible: true);
                }
                else
                {
                    var outEase = new CubicEase { EasingMode = EasingMode.EaseOut };
                    FadeOutCompactLayer(idleContent, _targets.IdleContentScale, gen, 200, 0.93, outEase);
                    FadeOutCompactLayer(dormantContent, _targets.DormantContentScale, gen, 200, 0.93, outEase);

                    if (mediaPill != null && (mediaPill.Visibility != Visibility.Visible || mediaPill.Opacity < 0.99))
                    {
                        FadeInCompactLayer(mediaPill, _targets.MediaPillScale, delayMs: 110, durationMs: 320, fromScale: 0.94, ease: outEase);
                    }
                    else
                    {
                        SetCompactLayerImmediate(mediaPill, _targets.MediaPillScale, visible: true);
                    }
                }

                int wakeMs = animate && wasDormant ? 580 : 0;
                RestoreVibrantPillColors(wakeMs);
                return;
            }

            if (!enteringDormant)
            {
                // Stage 2: Colorful "No media playing" 15-second grace period — smooth Media -> NoMedia crossfade!
                if (!animate)
                {
                    SetCompactLayerImmediate(mediaPill, _targets.MediaPillScale, visible: false);
                    SetCompactLayerImmediate(dormantContent, _targets.DormantContentScale, visible: false);
                    SetCompactLayerImmediate(idleContent, _targets.IdleContentScale, visible: true);
                }
                else
                {
                    var idleOutEase = new SineEase { EasingMode = EasingMode.EaseInOut };
                    var idleInEase = new SineEase { EasingMode = EasingMode.EaseOut };
                    FadeOutCompactLayer(mediaPill, _targets.MediaPillScale, gen, 220, 0.94, idleOutEase);
                    FadeOutCompactLayer(dormantContent, _targets.DormantContentScale, gen, 200, 0.94, idleOutEase);

                    if (idleContent != null && (idleContent.Visibility != Visibility.Visible || idleContent.Opacity < 0.99))
                    {
                        FadeInCompactLayer(idleContent, _targets.IdleContentScale, delayMs: 140, durationMs: 300, fromScale: 0.94, ease: idleInEase);
                    }
                    else
                    {
                        SetCompactLayerImmediate(idleContent, _targets.IdleContentScale, visible: true);
                    }
                }

                RestoreVibrantPillColors(animate && wasDormant ? 480 : 0);
                return;
            }

            // Stage 3: Dormant Monochrome Editorial Date
            // Text transition stays unchanged; color fades smoothly in one continuous 4.0s curve straight into black/white
            int drainMs = animate ? 4000 : 0;
            ApplyMonochromeShellColors(isLightTheme, drainMs);

            if (!animate)
            {
                SetCompactLayerImmediate(mediaPill, _targets.MediaPillScale, visible: false);
                SetCompactLayerImmediate(idleContent, _targets.IdleContentScale, visible: false);
                if (compactBg != null)
                {
                    compactBg.BeginAnimation(UIElement.OpacityProperty, null);
                    compactBg.Opacity = 0.0;
                    compactBg.Visibility = Visibility.Hidden;
                }
                SetCompactLayerImmediate(dormantContent, _targets.DormantContentScale, visible: true);
                return;
            }

            SetCompactLayerImmediate(mediaPill, _targets.MediaPillScale, visible: false);

            var sineInOut = new SineEase { EasingMode = EasingMode.EaseInOut };
            var sineOut = new SineEase { EasingMode = EasingMode.EaseOut };

            // Single continuous 4.0s fade of CompactAmbientBackground.Opacity straight into the shell
            // (leaving CompactColorStop hues pure so there is zero double-fade and zero muddy gray step)
            if (compactBg != null)
            {
                var bgOut = new DoubleAnimation(compactBg.Opacity, 0.0, TimeSpan.FromMilliseconds(drainMs))
                {
                    EasingFunction = sineInOut
                };
                Timeline.SetDesiredFrameRate(bgOut, _morphFps);
                bgOut.Completed += (_, _) =>
                {
                    if (gen == _dormantGeneration && _isDormant && compactBg != null)
                    {
                        compactBg.Visibility = Visibility.Hidden;
                    }
                };
                compactBg.BeginAnimation(UIElement.OpacityProperty, bgOut);
            }

            // Mirror the exact same single-curve 4.0s color drain on ExpandedBackground when Expanded!
            if (_targets.ExpandedBackground is { } expBg)
            {
                if (_lastIsExpanded && expBg.Visibility == Visibility.Visible)
                {
                    var expBgOut = new DoubleAnimation(expBg.Opacity, 0.0, TimeSpan.FromMilliseconds(drainMs))
                    {
                        EasingFunction = sineInOut
                    };
                    Timeline.SetDesiredFrameRate(expBgOut, _morphFps);
                    expBgOut.Completed += (_, _) =>
                    {
                        if (gen == _dormantGeneration && _isDormant && expBg != null)
                        {
                            expBg.Visibility = Visibility.Hidden;
                        }
                    };
                    expBg.BeginAnimation(UIElement.OpacityProperty, expBgOut);
                }
                else
                {
                    expBg.BeginAnimation(UIElement.OpacityProperty, null);
                    expBg.Opacity = 0.0;
                    expBg.Visibility = Visibility.Hidden;
                }
            }

            // Gently fade "No media playing" out over 0..650ms
            if (idleContent != null && idleContent.Visibility == Visibility.Visible)
            {
                var idleOut = new DoubleAnimation(idleContent.Opacity, 0.0, TimeSpan.FromMilliseconds(650))
                {
                    EasingFunction = sineInOut
                };
                Timeline.SetDesiredFrameRate(idleOut, _morphFps);
                idleOut.Completed += (_, _) =>
                {
                    if (gen == _dormantGeneration && _isDormant && idleContent != null)
                    {
                        idleContent.Visibility = Visibility.Collapsed;
                        idleContent.BeginAnimation(UIElement.OpacityProperty, null);
                        idleContent.Opacity = 0.0;
                    }
                };
                idleContent.BeginAnimation(UIElement.OpacityProperty, idleOut);

                if (_targets.IdleContentScale != null)
                {
                    var sx = new DoubleAnimation(1.0, 0.92, TimeSpan.FromMilliseconds(650)) { EasingFunction = sineInOut };
                    var sy = new DoubleAnimation(1.0, 0.92, TimeSpan.FromMilliseconds(650)) { EasingFunction = sineInOut };
                    Timeline.SetDesiredFrameRate(sx, _morphFps);
                    Timeline.SetDesiredFrameRate(sy, _morphFps);
                    _targets.IdleContentScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                    _targets.IdleContentScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
                }
            }

            // Settle editorial date smoothly by 1.5s (580..1500ms) well before the 4.0s color fade finishes
            if (dormantContent != null)
            {
                dormantContent.BeginAnimation(UIElement.OpacityProperty, null);
                dormantContent.Opacity = 0.0;
                dormantContent.Visibility = Visibility.Visible;

                var dateIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(920))
                {
                    BeginTime = TimeSpan.FromMilliseconds(580),
                    EasingFunction = sineOut
                };
                Timeline.SetDesiredFrameRate(dateIn, _morphFps);
                dormantContent.BeginAnimation(UIElement.OpacityProperty, dateIn);

                if (_targets.DormantContentScale != null)
                {
                    _targets.DormantContentScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    _targets.DormantContentScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _targets.DormantContentScale.ScaleX = 0.94;
                    _targets.DormantContentScale.ScaleY = 0.94;

                    var sx = new DoubleAnimation(0.94, 1.0, TimeSpan.FromMilliseconds(920))
                    {
                        BeginTime = TimeSpan.FromMilliseconds(580),
                        EasingFunction = sineOut
                    };
                    var sy = new DoubleAnimation(0.94, 1.0, TimeSpan.FromMilliseconds(920))
                    {
                        BeginTime = TimeSpan.FromMilliseconds(580),
                        EasingFunction = sineOut
                    };
                    Timeline.SetDesiredFrameRate(sx, _morphFps);
                    Timeline.SetDesiredFrameRate(sy, _morphFps);
                    _targets.DormantContentScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                    _targets.DormantContentScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
                }
            }
        }

        private void SyncExpandedPresenceState(bool hasMedia, bool isDormant, bool animate)
        {
            ExpandedStage nextStage = hasMedia
                ? ExpandedStage.Media
                : (isDormant ? ExpandedStage.Dormant : ExpandedStage.NoMedia);

            ExpandedStage prevStage = _expandedStage;
            _expandedStage = nextStage;
            int gen = ++_expandedStageGeneration;

            FrameworkElement? mediaGrid = _targets.MediaExpandedGrid;
            FrameworkElement? noMediaGrid = _targets.NoMediaExpandedGrid;
            FrameworkElement? dormantGrid = _targets.DormantExpandedGrid;

            // If collapsed or instant sync requested, snap layers cleanly so next Expand is crisp
            if (!animate || !_lastIsExpanded || prevStage == nextStage)
            {
                SetExpandedLayerImmediate(mediaGrid, _targets.MediaExpandedScale, nextStage == ExpandedStage.Media);
                SetExpandedLayerImmediate(noMediaGrid, _targets.NoMediaExpandedScale, nextStage == ExpandedStage.NoMedia);
                SetExpandedLayerImmediate(dormantGrid, _targets.DormantExpandedScale, nextStage == ExpandedStage.Dormant);
                return;
            }

            bool isNoMediaToDormant = prevStage == ExpandedStage.NoMedia && nextStage == ExpandedStage.Dormant;
            int outMs = isNoMediaToDormant ? 650 : 260;
            int inDelayMs = isNoMediaToDormant ? 520 : 150;
            int inMs = isNoMediaToDormant ? 980 : 360;
            IEasingFunction outEase = new SineEase { EasingMode = EasingMode.EaseInOut };
            IEasingFunction inEase = new SineEase { EasingMode = EasingMode.EaseOut };

            AnimateExpandedLayer(mediaGrid, _targets.MediaExpandedScale, nextStage == ExpandedStage.Media, gen, outMs, inDelayMs, inMs, outEase, inEase);
            AnimateExpandedLayer(noMediaGrid, _targets.NoMediaExpandedScale, nextStage == ExpandedStage.NoMedia, gen, outMs, inDelayMs, inMs, outEase, inEase);
            AnimateExpandedLayer(dormantGrid, _targets.DormantExpandedScale, nextStage == ExpandedStage.Dormant, gen, outMs, inDelayMs, inMs, outEase, inEase);
        }

        private static void SetCompactLayerImmediate(FrameworkElement? layer, ScaleTransform? scale, bool visible)
        {
            if (layer == null) return;
            layer.BeginAnimation(UIElement.OpacityProperty, null);
            layer.Opacity = visible ? 1.0 : 0.0;
            layer.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (scale != null)
            {
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                scale.ScaleX = 1.0;
                scale.ScaleY = 1.0;
            }
        }

        private void FadeOutCompactLayer(
            FrameworkElement? layer,
            ScaleTransform? scale,
            int gen,
            int durationMs,
            double toScale,
            IEasingFunction ease)
        {
            if (layer == null) return;
            if (layer.Visibility != Visibility.Visible || layer.Opacity <= 0.01)
            {
                SetCompactLayerImmediate(layer, scale, visible: false);
                return;
            }

            var fadeOut = new DoubleAnimation(layer.Opacity, 0.0, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = ease
            };
            Timeline.SetDesiredFrameRate(fadeOut, _morphFps);
            fadeOut.Completed += (_, _) =>
            {
                if (gen == _dormantGeneration)
                {
                    SetCompactLayerImmediate(layer, scale, visible: false);
                }
            };
            layer.BeginAnimation(UIElement.OpacityProperty, fadeOut);

            if (scale != null)
            {
                var sx = new DoubleAnimation(scale.ScaleX, toScale, TimeSpan.FromMilliseconds(durationMs)) { EasingFunction = ease };
                var sy = new DoubleAnimation(scale.ScaleY, toScale, TimeSpan.FromMilliseconds(durationMs)) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(sx, _morphFps);
                Timeline.SetDesiredFrameRate(sy, _morphFps);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
            }
        }

        private void FadeInCompactLayer(
            FrameworkElement layer,
            ScaleTransform? scale,
            int delayMs,
            int durationMs,
            double fromScale,
            IEasingFunction ease)
        {
            layer.BeginAnimation(UIElement.OpacityProperty, null);
            layer.Opacity = 0.0;
            layer.Visibility = Visibility.Visible;

            var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(durationMs))
            {
                BeginTime = TimeSpan.FromMilliseconds(delayMs),
                EasingFunction = ease
            };
            Timeline.SetDesiredFrameRate(fadeIn, _morphFps);
            layer.BeginAnimation(UIElement.OpacityProperty, fadeIn);

            if (scale != null)
            {
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                scale.ScaleX = fromScale;
                scale.ScaleY = fromScale;

                var sx = new DoubleAnimation(fromScale, 1.0, TimeSpan.FromMilliseconds(durationMs))
                {
                    BeginTime = TimeSpan.FromMilliseconds(delayMs),
                    EasingFunction = ease
                };
                var sy = new DoubleAnimation(fromScale, 1.0, TimeSpan.FromMilliseconds(durationMs))
                {
                    BeginTime = TimeSpan.FromMilliseconds(delayMs),
                    EasingFunction = ease
                };
                Timeline.SetDesiredFrameRate(sx, _morphFps);
                Timeline.SetDesiredFrameRate(sy, _morphFps);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
            }
        }

        private static void SetExpandedLayerImmediate(FrameworkElement? layer, ScaleTransform? scale, bool visible)
        {
            if (layer == null) return;
            layer.BeginAnimation(UIElement.OpacityProperty, null);
            layer.Opacity = visible ? 1.0 : 0.0;
            layer.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            layer.IsHitTestVisible = visible;
            if (scale != null)
            {
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                scale.ScaleX = 1.0;
                scale.ScaleY = 1.0;
            }
        }

        private void AnimateExpandedLayer(
            FrameworkElement? layer,
            ScaleTransform? scale,
            bool show,
            int gen,
            int outMs,
            int inDelayMs,
            int inMs,
            IEasingFunction outEase,
            IEasingFunction inEase)
        {
            if (layer == null) return;

            if (show)
            {
                layer.BeginAnimation(UIElement.OpacityProperty, null);
                layer.Opacity = 0.0;
                layer.Visibility = Visibility.Visible;
                layer.IsHitTestVisible = true;

                var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(inMs))
                {
                    BeginTime = TimeSpan.FromMilliseconds(inDelayMs),
                    EasingFunction = inEase
                };
                Timeline.SetDesiredFrameRate(fadeIn, _morphFps);
                layer.BeginAnimation(UIElement.OpacityProperty, fadeIn);

                if (scale != null)
                {
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    scale.ScaleX = 0.97;
                    scale.ScaleY = 0.97;

                    var sx = new DoubleAnimation(0.97, 1.0, TimeSpan.FromMilliseconds(inMs))
                    {
                        BeginTime = TimeSpan.FromMilliseconds(inDelayMs),
                        EasingFunction = inEase
                    };
                    var sy = new DoubleAnimation(0.97, 1.0, TimeSpan.FromMilliseconds(inMs))
                    {
                        BeginTime = TimeSpan.FromMilliseconds(inDelayMs),
                        EasingFunction = inEase
                    };
                    Timeline.SetDesiredFrameRate(sx, _morphFps);
                    Timeline.SetDesiredFrameRate(sy, _morphFps);
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
                }
                return;
            }

            layer.IsHitTestVisible = false;
            if (layer.Visibility != Visibility.Visible || layer.Opacity <= 0.01)
            {
                SetExpandedLayerImmediate(layer, scale, visible: false);
                return;
            }

            var fadeOut = new DoubleAnimation(layer.Opacity, 0.0, TimeSpan.FromMilliseconds(outMs))
            {
                EasingFunction = outEase
            };
            Timeline.SetDesiredFrameRate(fadeOut, _morphFps);
            fadeOut.Completed += (_, _) =>
            {
                if (gen == _expandedStageGeneration)
                {
                    SetExpandedLayerImmediate(layer, scale, visible: false);
                }
            };
            layer.BeginAnimation(UIElement.OpacityProperty, fadeOut);

            if (scale != null)
            {
                var sx = new DoubleAnimation(scale.ScaleX, 0.97, TimeSpan.FromMilliseconds(outMs)) { EasingFunction = outEase };
                var sy = new DoubleAnimation(scale.ScaleY, 0.97, TimeSpan.FromMilliseconds(outMs)) { EasingFunction = outEase };
                Timeline.SetDesiredFrameRate(sx, _morphFps);
                Timeline.SetDesiredFrameRate(sy, _morphFps);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
            }
        }

        public void UpdateDormantTheme(bool isLightTheme, bool animate)
        {
            _isLightTheme = isLightTheme;
            int durMs = animate ? 450 : 0;
            ApplyDormantTypographyColors(isLightTheme, durMs);
            ApplyVolumeHudColors(_isDormant, isLightTheme, durMs);

            if (_isDormant)
            {
                ApplyMonochromeShellColors(isLightTheme, durMs);
            }
        }

        private void ApplyVolumeHudColors(bool isDormant, bool isLightTheme, int durationMs)
        {
            Color fg = isDormant && isLightTheme
                ? Color.FromRgb(0x14, 0x14, 0x16)
                : Color.FromRgb(0xF5, 0xF5, 0xFA);
            Color track = isDormant && isLightTheme
                ? Color.FromArgb(0x22, 0x00, 0x00, 0x00)
                : (isDormant
                    ? Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF)
                    : Color.FromArgb(0x2B, 0xFF, 0xFF, 0xFF));
            Color fill1 = isDormant
                ? (isLightTheme ? Color.FromRgb(0x18, 0x18, 0x1B) : Color.FromRgb(0xE4, 0xE4, 0xE7))
                : (_hasAmbientColors ? LerpColor(_lastColor1, Colors.White, 0.28) : Color.FromRgb(0x7B, 0x93, 0xFF));
            Color fill2 = isDormant
                ? (isLightTheme ? Color.FromRgb(0x3F, 0x3F, 0x46) : Color.FromRgb(0xFF, 0xFF, 0xFF))
                : (_hasAmbientColors ? LerpColor(_lastColor2, Colors.White, 0.28) : Color.FromRgb(0xD8, 0x84, 0xFF));

            if (durationMs <= 0)
            {
                SetBrushColorImmediate(_targets.VolumeForegroundBrush, fg);
                SetBrushColorImmediate(_targets.VolumeTrackBrush, track);
                SetStopColorImmediate(_targets.VolumeFillStop1, fill1);
                SetStopColorImmediate(_targets.VolumeFillStop2, fill2);
                return;
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            TimeSpan dur = TimeSpan.FromMilliseconds(durationMs);
            AnimateBrushColor(_targets.VolumeForegroundBrush, fg, dur, ease, _morphFps);
            AnimateBrushColor(_targets.VolumeTrackBrush, track, dur, ease, _morphFps);
            AnimateStopColor(_targets.VolumeFillStop1, fill1, dur, ease, _morphFps);
            AnimateStopColor(_targets.VolumeFillStop2, fill2, dur, ease, _morphFps);
        }

        private void ApplyMonochromeShellColors(bool isLightTheme, int durationMs)
        {
            Color shellTarget = isLightTheme ? DormantLightShellColor : DormantDarkShellColor;
            Color b1 = isLightTheme ? Color.FromArgb(0x28, 0x00, 0x00, 0x00) : Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF);
            Color bMid = isLightTheme ? Color.FromArgb(0x12, 0x00, 0x00, 0x00) : Color.FromArgb(0x12, 0xFF, 0xFF, 0xFF);
            Color b2 = isLightTheme ? Color.FromArgb(0x1E, 0x00, 0x00, 0x00) : Color.FromArgb(0x1C, 0xFF, 0xFF, 0xFF);

            if (durationMs <= 0)
            {
                SetBrushColorImmediate(_shellFillBrush, shellTarget);
                SetStopColorImmediate(_targets.IslandBorderStop1, b1);
                SetStopColorImmediate(_targets.IslandBorderStopMid, bMid);
                SetStopColorImmediate(_targets.IslandBorderStop2, b2);
                return;
            }

            var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
            TimeSpan dur = TimeSpan.FromMilliseconds(durationMs);

            AnimateBrushColor(_shellFillBrush, shellTarget, dur, ease, _morphFps);
            AnimateStopColor(_targets.IslandBorderStop1, b1, dur, ease, _morphFps);
            AnimateStopColor(_targets.IslandBorderStopMid, bMid, dur, ease, _morphFps);
            AnimateStopColor(_targets.IslandBorderStop2, b2, dur, ease, _morphFps);
        }

        private void ApplyDormantTypographyColors(bool isLightTheme, int durationMs)
        {
            Color weekdayColor = isLightTheme ? Color.FromRgb(0x66, 0x66, 0x66) : Color.FromRgb(0x8A, 0x8A, 0x8A);
            Color dividerColor = isLightTheme ? Color.FromArgb(0x2E, 0x00, 0x00, 0x00) : Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF);
            Color dateColor = isLightTheme ? Color.FromRgb(0x14, 0x14, 0x14) : Color.FromRgb(0xF0, 0xF0, 0xF0);
            Color surfaceColor = isLightTheme ? Color.FromArgb(0x0E, 0x00, 0x00, 0x00) : Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF);
            Color cardBorderColor = isLightTheme ? Color.FromArgb(0x1E, 0x00, 0x00, 0x00) : Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF);
            Color sleeveColor = isLightTheme ? Color.FromRgb(0xFF, 0xFF, 0xFF) : Color.FromRgb(0x1C, 0x1C, 0x21);

            if (durationMs <= 0)
            {
                SetBrushColorImmediate(_targets.DormantWeekdayBrush, weekdayColor);
                SetBrushColorImmediate(_targets.DormantDividerBrush, dividerColor);
                SetBrushColorImmediate(_targets.DormantDateBrush, dateColor);
                SetBrushColorImmediate(_targets.DormantSurfaceBrush, surfaceColor);
                SetBrushColorImmediate(_targets.DormantCardBorderBrush, cardBorderColor);
                SetBrushColorImmediate(_targets.DormantSleeveBrush, sleeveColor);
                return;
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            TimeSpan dur = TimeSpan.FromMilliseconds(durationMs);
            AnimateBrushColor(_targets.DormantWeekdayBrush, weekdayColor, dur, ease, _morphFps);
            AnimateBrushColor(_targets.DormantDividerBrush, dividerColor, dur, ease, _morphFps);
            AnimateBrushColor(_targets.DormantDateBrush, dateColor, dur, ease, _morphFps);
            AnimateBrushColor(_targets.DormantSurfaceBrush, surfaceColor, dur, ease, _morphFps);
            AnimateBrushColor(_targets.DormantCardBorderBrush, cardBorderColor, dur, ease, _morphFps);
            AnimateBrushColor(_targets.DormantSleeveBrush, sleeveColor, dur, ease, _morphFps);
        }

        private void RestoreVibrantPillColors(int durationMs)
        {
            if (_targets.CompactAmbientBackground is { } compactBg)
            {
                compactBg.Visibility = Visibility.Visible;
                if (durationMs <= 0)
                {
                    compactBg.BeginAnimation(UIElement.OpacityProperty, null);
                    compactBg.Opacity = 1.0;
                }
                else
                {
                    var bgIn = new DoubleAnimation(compactBg.Opacity, 1.0, TimeSpan.FromMilliseconds(durationMs))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    Timeline.SetDesiredFrameRate(bgIn, _morphFps);
                    compactBg.BeginAnimation(UIElement.OpacityProperty, bgIn);
                }
            }

            if (durationMs <= 0)
            {
                SetBrushColorImmediate(_shellFillBrush, ActiveShellColor);
            }
            else
            {
                AnimateBrushColor(
                    _shellFillBrush,
                    ActiveShellColor,
                    TimeSpan.FromMilliseconds(durationMs),
                    new CubicEase { EasingMode = EasingMode.EaseOut },
                    _morphFps);
            }

            if (_targets.ExpandedBackground is { } expBg && _lastIsExpanded)
            {
                expBg.Visibility = Visibility.Visible;
                if (durationMs <= 0)
                {
                    expBg.BeginAnimation(UIElement.OpacityProperty, null);
                    expBg.Opacity = 1.0;
                }
                else
                {
                    var expIn = new DoubleAnimation(expBg.Opacity, 1.0, TimeSpan.FromMilliseconds(durationMs))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    Timeline.SetDesiredFrameRate(expIn, _morphFps);
                    expBg.BeginAnimation(UIElement.OpacityProperty, expIn);
                }
            }

            if (_hasAmbientColors)
            {
                Color c1 = _lastColor1;
                Color c2 = _lastColor2;
                _hasAmbientColors = false;
                UpdateAmbientColors(c1, c2, durationMs);
            }
        }

        private static void SetBrushColorImmediate(SolidColorBrush? brush, Color color)
        {
            if (brush == null || brush.IsFrozen) return;
            brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
            brush.Color = color;
        }

        private static void AnimateBrushColor(
            SolidColorBrush? brush,
            Color color,
            TimeSpan duration,
            IEasingFunction easing,
            int fps)
        {
            if (brush == null || brush.IsFrozen) return;
            var anim = new ColorAnimation(color, duration) { EasingFunction = easing };
            Timeline.SetDesiredFrameRate(anim, fps);
            brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
        }

        public void UpdateAmbientColors(Color c1, Color c2, int durationMs)
        {
            if (_hasAmbientColors && c1 == _lastColor1 && c2 == _lastColor2)
            {
                return;
            }

            _hasAmbientColors = true;
            _lastColor1 = c1;
            _lastColor2 = c2;

            var (amb1, amb2) = AlbumColorExtractor.PrepareAmbientColors(c1, c2);
            var (wave1, wave2) = AlbumColorExtractor.PrepareWaveColors(c1, c2);

            int effectiveDurationMs = durationMs > 0 && _performanceMode == PerformanceMode.Eco
                ? 500
                : durationMs;

            ApplyWaveBarTints(wave1, wave2, effectiveDurationMs);

            Color compact1 = Color.FromArgb(105, amb1.R, amb1.G, amb1.B);
            Color compactMid = Color.FromArgb(62, amb2.R, amb2.G, amb2.B);
            Color compact2 = Color.FromArgb(42, amb2.R, amb2.G, amb2.B);

            Color border1 = Color.FromArgb(120, wave1.R, wave1.G, wave1.B);
            Color borderMid = Color.FromArgb(34, 255, 255, 255);
            Color border2 = Color.FromArgb(90, wave2.R, wave2.G, wave2.B);

            Color fillMidTint = LerpColor(wave1, wave2, 0.45);
            Color fillLiftTint = LerpColor(wave2, Colors.White, 0.22);

            // Wave A: crisp translucent dual glass waves (~52% front revealing ~34% back cleanly)
            Color seekFill1 = Color.FromArgb(133, wave1.R, wave1.G, wave1.B);
            Color seekFill2 = Color.FromArgb(143, wave2.R, wave2.G, wave2.B);

            Color backWave1 = Color.FromArgb(87, wave2.R, wave2.G, wave2.B);
            Color backWave2 = Color.FromArgb(94, wave1.R, wave1.G, wave1.B);

            Color haloTint1 = LerpColor(wave1, Colors.White, 0.24);
            Color haloTint2 = LerpColor(wave2, Colors.White, 0.24);
            Color flatGlow1 = Color.FromArgb(145, haloTint1.R, haloTint1.G, haloTint1.B);
            Color flatGlow2 = Color.FromArgb(145, haloTint2.R, haloTint2.G, haloTint2.B);

            Color rimTint1 = LerpColor(wave1, Colors.White, 0.56);
            Color rimTint2 = LerpColor(wave2, Colors.White, 0.56);
            Color seekBackRim1 = Color.FromArgb(204, rimTint2.R, rimTint2.G, rimTint2.B);
            Color seekBackRim2 = Color.FromArgb(220, rimTint1.R, rimTint1.G, rimTint1.B);

            Color seekFloor1 = Color.FromArgb(184, wave1.R, wave1.G, wave1.B);
            Color seekFloor2 = Color.FromArgb(217, wave2.R, wave2.G, wave2.B);

            Color flatFill1 = Color.FromArgb(142, wave1.R, wave1.G, wave1.B);
            Color flatFill2 = Color.FromArgb(210, wave2.R, wave2.G, wave2.B);
            Color flatFill3 = Color.FromArgb(168, fillMidTint.R, fillMidTint.G, fillMidTint.B);
            Color flatFill4 = Color.FromArgb(218, fillLiftTint.R, fillLiftTint.G, fillLiftTint.B);
            Color flatFill5 = Color.FromArgb(186, wave2.R, wave2.G, wave2.B);

            Color flatRim1 = Color.FromArgb(165, rimTint1.R, rimTint1.G, rimTint1.B);
            Color flatRim2 = Color.FromArgb(224, rimTint2.R, rimTint2.G, rimTint2.B);

            Color thumbCoreTint = LerpColor(wave2, Colors.White, 0.38);
            Color thumbHalo1 = Color.FromArgb(148, thumbCoreTint.R, thumbCoreTint.G, thumbCoreTint.B);
            Color thumbHalo2 = Color.FromArgb(44, wave2.R, wave2.G, wave2.B);
            Color thumbHalo3 = Color.FromArgb(0, wave2.R, wave2.G, wave2.B);

            Color target1 = Color.FromArgb(132, amb1.R, amb1.G, amb1.B);
            Color targetMid1 = Color.FromArgb(138, amb1.R, amb1.G, amb1.B);
            Color targetMid2 = Color.FromArgb(178, amb2.R, amb2.G, amb2.B);
            Color target2 = Color.FromArgb(188, amb2.R, amb2.G, amb2.B);
            Color radCenter = Color.FromArgb(142, amb2.R, amb2.G, amb2.B);
            Color radEdge = Color.FromArgb(0, amb2.R, amb2.G, amb2.B);

            if (effectiveDurationMs <= 0)
            {
                if (!_isDormant)
                {
                    SetStopColorImmediate(_targets.CompactColorStop1, compact1);
                    SetStopColorImmediate(_targets.CompactColorStopMid, compactMid);
                    SetStopColorImmediate(_targets.CompactColorStop2, compact2);

                    SetStopColorImmediate(_targets.IslandBorderStop1, border1);
                    SetStopColorImmediate(_targets.IslandBorderStopMid, borderMid);
                    SetStopColorImmediate(_targets.IslandBorderStop2, border2);

                    Color pinFg = LerpColor(wave1, Colors.White, 0.32);
                    SetBrushColorImmediate(_targets.PinActiveForegroundBrush, pinFg);
                    SetBrushColorImmediate(_targets.PinActiveBackgroundBrush, Color.FromArgb(0x2E, wave1.R, wave1.G, wave1.B));
                    SetBrushColorImmediate(_targets.PinActiveBorderBrush, Color.FromArgb(0x58, pinFg.R, pinFg.G, pinFg.B));

                    Color idleTint1 = LerpColor(wave1, Colors.White, 0.48);
                    Color idleTint2 = LerpColor(wave2, Colors.White, 0.42);
                    SetStopColorImmediate(_targets.IdleBadgeStop1, Color.FromArgb(0x3C, wave1.R, wave1.G, wave1.B));
                    SetStopColorImmediate(_targets.IdleBadgeStop2, Color.FromArgb(0x26, wave2.R, wave2.G, wave2.B));
                    SetBrushColorImmediate(_targets.IdleBadgeBorderBrush, Color.FromArgb(0x52, idleTint1.R, idleTint1.G, idleTint1.B));
                    SetBrushColorImmediate(_targets.IdleNoteEchoBrush, Color.FromArgb(0x9A, idleTint2.R, idleTint2.G, idleTint2.B));
                    SetStopColorImmediate(_targets.IdleNoteStop1, Colors.White);
                    SetStopColorImmediate(_targets.IdleNoteStop2, idleTint2);
                    SetBrushColorImmediate(_targets.IdleNoteHeadLeftBrush, LerpColor(wave1, Colors.White, 0.72));
                    SetBrushColorImmediate(_targets.IdleNoteHeadRightBrush, idleTint2);
                    SetBrushColorImmediate(_targets.IdleMiniBar1Brush, Color.FromArgb(0x8C, idleTint1.R, idleTint1.G, idleTint1.B));
                    SetBrushColorImmediate(_targets.IdleMiniBar2Brush, Color.FromArgb(0xDC, idleTint2.R, idleTint2.G, idleTint2.B));
                    SetBrushColorImmediate(_targets.IdleMiniBar3Brush, Color.FromArgb(0x8C, idleTint1.R, idleTint1.G, idleTint1.B));
                }

                SetStopColorImmediate(_targets.SeekFillStop1, seekFill1);
                SetStopColorImmediate(_targets.SeekFillStop2, seekFill2);
                SetStopColorImmediate(_targets.SeekFillStop3, seekFill1);
                SetStopColorImmediate(_targets.SeekBackStop1, backWave1);
                SetStopColorImmediate(_targets.SeekBackStop2, backWave2);
                SetStopColorImmediate(_targets.SeekBackStop3, backWave1);
                SetStopColorImmediate(_targets.SeekBackRimStop1, seekBackRim1);
                SetStopColorImmediate(_targets.SeekBackRimStop2, seekBackRim2);
                SetStopColorImmediate(_targets.SeekBackRimStop3, seekBackRim1);
                SetStopColorImmediate(_targets.SeekFloorStop1, seekFloor1);
                SetStopColorImmediate(_targets.SeekFloorStop2, seekFloor2);
                SetStopColorImmediate(_targets.FlatSeekFillStop1, flatFill1);
                SetStopColorImmediate(_targets.FlatSeekFillStop2, flatFill2);
                SetStopColorImmediate(_targets.FlatSeekFillStop3, flatFill3);
                SetStopColorImmediate(_targets.FlatSeekFillStop4, flatFill4);
                SetStopColorImmediate(_targets.FlatSeekFillStop5, flatFill5);
                SetStopColorImmediate(_targets.FlatGlowStop1, flatGlow1);
                SetStopColorImmediate(_targets.FlatGlowStop2, flatGlow2);
                SetStopColorImmediate(_targets.FlatRimStop1, flatRim1);
                SetStopColorImmediate(_targets.FlatRimStop2, flatRim2);
                SetStopColorImmediate(_targets.PlayGlowStop1, wave1);
                SetStopColorImmediate(_targets.PlayGlowStop2, wave2);
                SetStopColorImmediate(_targets.VolumeFillStop1, wave1);
                SetStopColorImmediate(_targets.VolumeFillStop2, wave2);

                SetStopColorImmediate(_targets.SeekThumbHaloStop1, thumbHalo1);
                SetStopColorImmediate(_targets.SeekThumbHaloStop2, thumbHalo2);
                SetStopColorImmediate(_targets.SeekThumbHaloStop3, thumbHalo3);

                SetStopColorImmediate(_targets.ExpandedColorStop1, target1);
                SetStopColorImmediate(_targets.ExpandedColorStopMid1, targetMid1);
                SetStopColorImmediate(_targets.ExpandedColorStopMid2, targetMid2);
                SetStopColorImmediate(_targets.ExpandedColorStop2, target2);
                SetStopColorImmediate(_targets.RadialColorStop1, radCenter);
                SetStopColorImmediate(_targets.RadialColorStop2, radEdge);
                return;
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            TimeSpan dur = TimeSpan.FromMilliseconds(effectiveDurationMs);
            int waterColorFps = _waterFps > 0 ? _waterFps : _morphFps;

            if (!_isDormant)
            {
                bool compactVisible = _targets.CompactAmbientBackground is { Visibility: Visibility.Visible } cbg && cbg.Opacity > 0.01;
                if (compactVisible)
                {
                    AnimateStopColor(_targets.CompactColorStop1, compact1, dur, ease, _morphFps);
                    AnimateStopColor(_targets.CompactColorStopMid, compactMid, dur, ease, _morphFps);
                    AnimateStopColor(_targets.CompactColorStop2, compact2, dur, ease, _morphFps);
                }
                else
                {
                    SetStopColorImmediate(_targets.CompactColorStop1, compact1);
                    SetStopColorImmediate(_targets.CompactColorStopMid, compactMid);
                    SetStopColorImmediate(_targets.CompactColorStop2, compact2);
                }

                AnimateStopColor(_targets.IslandBorderStop1, border1, dur, ease, _morphFps);
                AnimateStopColor(_targets.IslandBorderStopMid, borderMid, dur, ease, _morphFps);
                AnimateStopColor(_targets.IslandBorderStop2, border2, dur, ease, _morphFps);
            }

            if (!_isDormant)
            {
                Color pinFg = LerpColor(wave1, Colors.White, 0.32);
                AnimateBrushColor(_targets.PinActiveForegroundBrush, pinFg, dur, ease, _morphFps);
                AnimateBrushColor(_targets.PinActiveBackgroundBrush, Color.FromArgb(0x2E, wave1.R, wave1.G, wave1.B), dur, ease, _morphFps);
                AnimateBrushColor(_targets.PinActiveBorderBrush, Color.FromArgb(0x58, pinFg.R, pinFg.G, pinFg.B), dur, ease, _morphFps);

                Color idleTint1 = LerpColor(wave1, Colors.White, 0.48);
                Color idleTint2 = LerpColor(wave2, Colors.White, 0.42);
                bool idleVisible = _targets.IdlePillContent is { Visibility: Visibility.Visible } ipc && ipc.Opacity > 0.01;
                if (idleVisible)
                {
                    AnimateStopColor(_targets.IdleBadgeStop1, Color.FromArgb(0x3C, wave1.R, wave1.G, wave1.B), dur, ease, _morphFps);
                    AnimateStopColor(_targets.IdleBadgeStop2, Color.FromArgb(0x26, wave2.R, wave2.G, wave2.B), dur, ease, _morphFps);
                    AnimateBrushColor(_targets.IdleBadgeBorderBrush, Color.FromArgb(0x52, idleTint1.R, idleTint1.G, idleTint1.B), dur, ease, _morphFps);
                    AnimateBrushColor(_targets.IdleNoteEchoBrush, Color.FromArgb(0x9A, idleTint2.R, idleTint2.G, idleTint2.B), dur, ease, _morphFps);
                    AnimateStopColor(_targets.IdleNoteStop1, Colors.White, dur, ease, _morphFps);
                    AnimateStopColor(_targets.IdleNoteStop2, idleTint2, dur, ease, _morphFps);
                    AnimateBrushColor(_targets.IdleNoteHeadLeftBrush, LerpColor(wave1, Colors.White, 0.72), dur, ease, _morphFps);
                    AnimateBrushColor(_targets.IdleNoteHeadRightBrush, idleTint2, dur, ease, _morphFps);
                    AnimateBrushColor(_targets.IdleMiniBar1Brush, Color.FromArgb(0x8C, idleTint1.R, idleTint1.G, idleTint1.B), dur, ease, _morphFps);
                    AnimateBrushColor(_targets.IdleMiniBar2Brush, Color.FromArgb(0xDC, idleTint2.R, idleTint2.G, idleTint2.B), dur, ease, _morphFps);
                    AnimateBrushColor(_targets.IdleMiniBar3Brush, Color.FromArgb(0x8C, idleTint1.R, idleTint1.G, idleTint1.B), dur, ease, _morphFps);
                }
                else
                {
                    SetStopColorImmediate(_targets.IdleBadgeStop1, Color.FromArgb(0x3C, wave1.R, wave1.G, wave1.B));
                    SetStopColorImmediate(_targets.IdleBadgeStop2, Color.FromArgb(0x26, wave2.R, wave2.G, wave2.B));
                    SetBrushColorImmediate(_targets.IdleBadgeBorderBrush, Color.FromArgb(0x52, idleTint1.R, idleTint1.G, idleTint1.B));
                    SetBrushColorImmediate(_targets.IdleNoteEchoBrush, Color.FromArgb(0x9A, idleTint2.R, idleTint2.G, idleTint2.B));
                    SetStopColorImmediate(_targets.IdleNoteStop1, Colors.White);
                    SetStopColorImmediate(_targets.IdleNoteStop2, idleTint2);
                    SetBrushColorImmediate(_targets.IdleNoteHeadLeftBrush, LerpColor(wave1, Colors.White, 0.72));
                    SetBrushColorImmediate(_targets.IdleNoteHeadRightBrush, idleTint2);
                    SetBrushColorImmediate(_targets.IdleMiniBar1Brush, Color.FromArgb(0x8C, idleTint1.R, idleTint1.G, idleTint1.B));
                    SetBrushColorImmediate(_targets.IdleMiniBar2Brush, Color.FromArgb(0xDC, idleTint2.R, idleTint2.G, idleTint2.B));
                    SetBrushColorImmediate(_targets.IdleMiniBar3Brush, Color.FromArgb(0x8C, idleTint1.R, idleTint1.G, idleTint1.B));
                }

                bool volumeHudVisible = _targets.VolumeHudBorder is { Visibility: Visibility.Visible } vhud && vhud.Opacity > 0.01;
                if (volumeHudVisible)
                {
                    AnimateStopColor(_targets.VolumeFillStop1, wave1, dur, ease, _morphFps);
                    AnimateStopColor(_targets.VolumeFillStop2, wave2, dur, ease, _morphFps);
                }
                else
                {
                    SetStopColorImmediate(_targets.VolumeFillStop1, wave1);
                    SetStopColorImmediate(_targets.VolumeFillStop2, wave2);
                }
            }

            bool expandedVisible = _targets.ExpandedBackground is { Visibility: Visibility.Visible } ebg && ebg.Opacity > 0.01;
            if (expandedVisible)
            {
                AnimateStopColor(_targets.SeekFillStop1, seekFill1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekFillStop2, seekFill2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekFillStop3, seekFill1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekBackStop1, backWave1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekBackStop2, backWave2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekBackStop3, backWave1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekBackRimStop1, seekBackRim1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekBackRimStop2, seekBackRim2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekBackRimStop3, seekBackRim1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekFloorStop1, seekFloor1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekFloorStop2, seekFloor2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.FlatSeekFillStop1, flatFill1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.FlatSeekFillStop2, flatFill2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.FlatSeekFillStop3, flatFill3, dur, ease, waterColorFps);
                AnimateStopColor(_targets.FlatSeekFillStop4, flatFill4, dur, ease, waterColorFps);
                AnimateStopColor(_targets.FlatSeekFillStop5, flatFill5, dur, ease, waterColorFps);
                AnimateStopColor(_targets.FlatGlowStop1, flatGlow1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.FlatGlowStop2, flatGlow2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.FlatRimStop1, flatRim1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.FlatRimStop2, flatRim2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.PlayGlowStop1, wave1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.PlayGlowStop2, wave2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekThumbHaloStop1, thumbHalo1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekThumbHaloStop2, thumbHalo2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.SeekThumbHaloStop3, thumbHalo3, dur, ease, waterColorFps);

                AnimateStopColor(_targets.ExpandedColorStop1, target1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.ExpandedColorStopMid1, targetMid1, dur, ease, waterColorFps);
                AnimateStopColor(_targets.ExpandedColorStopMid2, targetMid2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.ExpandedColorStop2, target2, dur, ease, waterColorFps);
                AnimateStopColor(_targets.RadialColorStop1, radCenter, dur, ease, waterColorFps);
                AnimateStopColor(_targets.RadialColorStop2, radEdge, dur, ease, waterColorFps);
            }
            else
            {
                SetStopColorImmediate(_targets.SeekFillStop1, seekFill1);
                SetStopColorImmediate(_targets.SeekFillStop2, seekFill2);
                SetStopColorImmediate(_targets.SeekFillStop3, seekFill1);
                SetStopColorImmediate(_targets.SeekBackStop1, backWave1);
                SetStopColorImmediate(_targets.SeekBackStop2, backWave2);
                SetStopColorImmediate(_targets.SeekBackStop3, backWave1);
                SetStopColorImmediate(_targets.SeekBackRimStop1, seekBackRim1);
                SetStopColorImmediate(_targets.SeekBackRimStop2, seekBackRim2);
                SetStopColorImmediate(_targets.SeekBackRimStop3, seekBackRim1);
                SetStopColorImmediate(_targets.SeekFloorStop1, seekFloor1);
                SetStopColorImmediate(_targets.SeekFloorStop2, seekFloor2);
                SetStopColorImmediate(_targets.FlatSeekFillStop1, flatFill1);
                SetStopColorImmediate(_targets.FlatSeekFillStop2, flatFill2);
                SetStopColorImmediate(_targets.FlatSeekFillStop3, flatFill3);
                SetStopColorImmediate(_targets.FlatSeekFillStop4, flatFill4);
                SetStopColorImmediate(_targets.FlatSeekFillStop5, flatFill5);
                SetStopColorImmediate(_targets.FlatGlowStop1, flatGlow1);
                SetStopColorImmediate(_targets.FlatGlowStop2, flatGlow2);
                SetStopColorImmediate(_targets.FlatRimStop1, flatRim1);
                SetStopColorImmediate(_targets.FlatRimStop2, flatRim2);
                SetStopColorImmediate(_targets.PlayGlowStop1, wave1);
                SetStopColorImmediate(_targets.PlayGlowStop2, wave2);
                SetStopColorImmediate(_targets.SeekThumbHaloStop1, thumbHalo1);
                SetStopColorImmediate(_targets.SeekThumbHaloStop2, thumbHalo2);
                SetStopColorImmediate(_targets.SeekThumbHaloStop3, thumbHalo3);

                SetStopColorImmediate(_targets.ExpandedColorStop1, target1);
                SetStopColorImmediate(_targets.ExpandedColorStopMid1, targetMid1);
                SetStopColorImmediate(_targets.ExpandedColorStopMid2, targetMid2);
                SetStopColorImmediate(_targets.ExpandedColorStop2, target2);
                SetStopColorImmediate(_targets.RadialColorStop1, radCenter);
                SetStopColorImmediate(_targets.RadialColorStop2, radEdge);
            }
        }

        public void SyncActiveAnimations(
            bool isVisible,
            bool isHiddenByFullscreen,
            bool isExpanded,
            bool isPlaying)
        {
            _lastIsVisible = isVisible;
            _lastIsHiddenByFullscreen = isHiddenByFullscreen;
            _lastIsExpanded = isExpanded;
            _lastIsPlaying = isPlaying;

            bool activeVisible = isVisible && !isHiddenByFullscreen;
            bool shouldRunWaves = activeVisible && !isExpanded && isPlaying && !_isMorphing;
            bool shouldRunWater = activeVisible && !_isDormant && _performanceMode != PerformanceMode.Eco &&
                (isExpanded || (_isMorphing && _morphKind == MorphKind.Expand));

            if (shouldRunWaves)
            {
                if (!_isWaveRunning)
                {
                    StartWaveMotion();
                }
            }
            else if (_isWaveRunning)
            {
                StopWaveMotion();
            }

            if (shouldRunWater)
            {
                if (!_isWaterRunning)
                {
                    StartWaterMotion();
                }
            }
            else
            {
                PauseWaterMotion();
            }

            SyncSquigglySeekWave();
        }

        public void SetSeekInteractionState(bool isInteracting, bool isLiveStream)
        {
            _isSeekInteracting = isInteracting;
            _isLiveStream = isLiveStream;
            SyncSquigglySeekWave();
        }

        public void AnimateVolumeHud(
            bool visible,
            int effectiveVolumePercent,
            bool isExpanded,
            bool hasMedia,
            bool isDormant,
            bool isLightTheme)
        {
            Border? hud = _targets.VolumeHudBorder;
            if (hud == null) return;

            int gen = ++_volumeHudGeneration;
            _isVolumeHudActive = visible && !isExpanded;
            ApplyVolumeHudColors(isDormant, isLightTheme, durationMs: 0);

            if (visible)
            {
                bool wasVisible = hud.Visibility == Visibility.Visible && hud.Opacity > 0.05;

                if (isExpanded)
                {
                    // Option 4 (Left Pill Morph): lock exact left/top edge to ExpandedCenterTranslate so it aligns
                    // pixel-perfectly with MediaAppBadge / DormantDateBadge / AlbumArtBorder in BOTH Notch and Floating modes,
                    // expanding ONLY rightward as volume rises (202px at 0% -> 288px at 100%)
                    AnimateLeftBadges(visible: false, durationMs: 220);

                    double leftX = _targets.ExpandedCenterTranslate?.X ?? 13.0;
                    double topY = (_targets.ExpandedCenterTranslate?.Y ?? 10.0) + 0.5;
                    double targetWidth = ResolveExpandedVolumeWidth(effectiveVolumePercent);

                    hud.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
                    hud.VerticalAlignment = VerticalAlignment.Top;
                    hud.Height = 23.0;
                    hud.Margin = new Thickness(leftX, topY, 0, 0);
                    hud.Padding = new Thickness(9, 0, 9, 0);
                    hud.CornerRadius = new CornerRadius(11.5);
                    hud.BorderThickness = new Thickness(1.0);

                    if (isDormant)
                    {
                        hud.Background = new SolidColorBrush(isLightTheme
                            ? Color.FromArgb(0xFF, 0xE6, 0xE6, 0xEB)
                            : Color.FromArgb(0xFF, 0x22, 0x22, 0x26));
                        hud.BorderBrush = new SolidColorBrush(isLightTheme
                            ? Color.FromArgb(0x28, 0x00, 0x00, 0x00)
                            : Color.FromArgb(0x2C, 0xFF, 0xFF, 0xFF));
                    }
                    else
                    {
                        hud.Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x1E, 0x1E, 0x28));
                        hud.BorderBrush = new SolidColorBrush(Color.FromArgb(0x2C, 0xFF, 0xFF, 0xFF));
                    }

                    if (wasVisible && !double.IsNaN(hud.Width) && hud.Width > 0.0)
                    {
                        AnimateExpandedVolumePillWidth(hud, targetWidth);
                    }
                    else
                    {
                        hud.BeginAnimation(FrameworkElement.WidthProperty, null);
                        hud.Width = targetWidth;
                    }

                    if (_targets.VolumeHudScale is { } hudScale)
                    {
                        double fromScaleX = wasVisible ? hudScale.ScaleX : 0.84;
                        hudScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                        hudScale.ScaleX = fromScaleX;
                        var scaleIn = new DoubleAnimation(fromScaleX, 1.0, TimeSpan.FromMilliseconds(260))
                        {
                            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                        };
                        Timeline.SetDesiredFrameRate(scaleIn, _morphFps);
                        hudScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleIn);
                    }
                }
                else
                {
                    // Restore left badges in case we transitioned from Expanded -> Compact while HUD was visible
                    AnimateLeftBadges(visible: true, durationMs: 0);

                    if (_targets.VolumeHudScale is { } hudScale)
                    {
                        hudScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                        hudScale.ScaleX = 1.0;
                    }

                    // Ensure expanded content never ghosts behind the compact Volume HUD if collapsing was in-flight
                    if (_targets.ExpandedContentGrid is { } expGrid && expGrid.Visibility == Visibility.Visible)
                    {
                        expGrid.BeginAnimation(UIElement.OpacityProperty, null);
                        expGrid.Opacity = 0.0;
                        expGrid.Visibility = Visibility.Collapsed;
                    }
                    if (_targets.ExpandedBackground is { } expBg && expBg.Visibility == Visibility.Visible)
                    {
                        expBg.BeginAnimation(UIElement.OpacityProperty, null);
                        expBg.Opacity = 0.0;
                        expBg.Visibility = Visibility.Hidden;
                    }

                    hud.BeginAnimation(FrameworkElement.WidthProperty, null);
                    hud.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
                    hud.VerticalAlignment = VerticalAlignment.Stretch;
                    hud.Width = double.NaN;
                    hud.Height = double.NaN;
                    hud.Margin = new Thickness(0);
                    hud.Padding = new Thickness(13, 0, 13, 0);
                    hud.CornerRadius = new CornerRadius(0);
                    hud.BorderThickness = new Thickness(0);
                    hud.Background = System.Windows.Media.Brushes.Transparent;
                    hud.BorderBrush = null;

                    if (_targets.CompactContentGrid is { } compactGrid)
                    {
                        compactGrid.IsHitTestVisible = false;
                        var compactOut = new DoubleAnimation(compactGrid.Opacity, 0.0, TimeSpan.FromMilliseconds(110))
                        {
                            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                        };
                        Timeline.SetDesiredFrameRate(compactOut, _morphFps);
                        compactGrid.BeginAnimation(UIElement.OpacityProperty, compactOut);
                    }

                    UpdateElasticVolumeWidth(effectiveVolumePercent, isExpanded: false, hasMedia, isDormant);
                }

                double fromOpacity = hud.Visibility == Visibility.Visible ? hud.Opacity : 0.0;
                hud.Visibility = Visibility.Visible;
                hud.IsHitTestVisible = true;

                var fadeIn = new DoubleAnimation(fromOpacity, 1.0, TimeSpan.FromMilliseconds(isExpanded ? 220 : 140))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                Timeline.SetDesiredFrameRate(fadeIn, _morphFps);
                hud.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                return;
            }

            hud.IsHitTestVisible = false;
            AnimateLeftBadges(visible: true, durationMs: isExpanded ? 240 : 0);

            if (!isExpanded && _targets.CompactContentGrid is { } compactRestore)
            {
                compactRestore.IsHitTestVisible = true;
                var compactIn = new DoubleAnimation(compactRestore.Opacity, 1.0, TimeSpan.FromMilliseconds(180))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                Timeline.SetDesiredFrameRate(compactIn, _morphFps);
                compactRestore.BeginAnimation(UIElement.OpacityProperty, compactIn);

                AnimateCompactWidth(false, hasMedia, isDormant, slowDormantGlide: false);
            }

            if (hud.Visibility != Visibility.Visible)
            {
                hud.BeginAnimation(UIElement.OpacityProperty, null);
                hud.Opacity = 0.0;
                return;
            }

            if (isExpanded && _targets.VolumeHudScale is { } outScale)
            {
                var scaleOut = new DoubleAnimation(outScale.ScaleX, 0.86, TimeSpan.FromMilliseconds(220))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
                };
                Timeline.SetDesiredFrameRate(scaleOut, _morphFps);
                outScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleOut);
            }

            var fadeOut = new DoubleAnimation(hud.Opacity, 0.0, TimeSpan.FromMilliseconds(isExpanded ? 210 : 190))
            {
                EasingFunction = new CubicEase { EasingMode = isExpanded ? EasingMode.EaseInOut : EasingMode.EaseIn }
            };
            Timeline.SetDesiredFrameRate(fadeOut, _morphFps);
            fadeOut.Completed += (_, _) =>
            {
                if (gen == _volumeHudGeneration && _targets.VolumeHudBorder != null)
                {
                    _targets.VolumeHudBorder.Visibility = Visibility.Collapsed;
                    _targets.VolumeHudBorder.BeginAnimation(UIElement.OpacityProperty, null);
                    _targets.VolumeHudBorder.Opacity = 0.0;
                    if (_targets.VolumeHudScale != null)
                    {
                        _targets.VolumeHudScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                        _targets.VolumeHudScale.ScaleX = 1.0;
                    }
                }
            };
            hud.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        public void UpdateElasticVolumeWidth(int effectiveVolumePercent, bool isExpanded, bool hasMedia, bool isDormant)
        {
            _lastHasMedia = hasMedia;

            // Expanded Mode (Option 4): breathe the left-anchored Volume pill smoothly rightward (202px -> 288px)
            if (isExpanded)
            {
                if (_targets.VolumeHudBorder is { Visibility: Visibility.Visible } hud)
                {
                    AnimateExpandedVolumePillWidth(hud, ResolveExpandedVolumeWidth(effectiveVolumePercent));
                }
                return;
            }

            if (!_isVolumeHudActive || _targets.IslandBorder == null) return;

            // Compact Pill Mode: 0% starts at exact CompactMediaWidth (202px) and breathes smoothly up to 264px at 100%
            double ratio = Math.Clamp(effectiveVolumePercent / 100.0, 0.0, 1.0);
            double targetWidth = WindowPositioningHelper.CompactMediaWidth + ratio * 62.0;
            // Match exact compact height (29px in Dormant Monochrome Notch, 32px otherwise)
            double targetHeight = ResolveCompactHeight(hasMedia, isDormant, _notchEdge);

            if (_morphKind == MorphKind.Expand) return;

            if (_morphKind == MorphKind.Collapse)
            {
                if (_targets.ExpandedContentGrid is { } expGrid && expGrid.Visibility == Visibility.Visible)
                {
                    expGrid.BeginAnimation(UIElement.OpacityProperty, null);
                    expGrid.Opacity = 0.0;
                    expGrid.Visibility = Visibility.Collapsed;
                }
                if (_targets.ExpandedBackground is { } expBg && expBg.Visibility == Visibility.Visible)
                {
                    expBg.BeginAnimation(UIElement.OpacityProperty, null);
                    expBg.Opacity = 0.0;
                    expBg.Visibility = Visibility.Hidden;
                }
            }

            _startWidth = _currentLogicalWidth > 0.0 ? _currentLogicalWidth : targetWidth;
            _startHeight = _currentLogicalHeight > 0.0 ? _currentLogicalHeight : targetHeight;
            if (Math.Abs(_startWidth - targetWidth) < 0.2 &&
                Math.Abs(_startHeight - targetHeight) < 0.2 &&
                !_isMorphing)
            {
                return;
            }

            _morphTargetCompactWidth = targetWidth;
            _morphTargetCompactHeight = targetHeight;
            _morphKind = MorphKind.CompactWidth;
            _morphDurationMs = 210.0;
            _morphDamping = 0.92;
            _morphOmega = 11.5;

            StartMorphLoop();
        }

        private static double ResolveExpandedVolumeWidth(int effectiveVolumePercent)
        {
            // Starts at exact CompactMediaWidth (202px) at 0%, expands rightward up to 288px at 100%
            // (leaving generous breathing room before the right-side Pin & Collapse icons)
            double ratio = Math.Clamp(effectiveVolumePercent / 100.0, 0.0, 1.0);
            return WindowPositioningHelper.CompactMediaWidth + ratio * 86.0;
        }

        private void AnimateExpandedVolumePillWidth(Border hud, double targetWidth)
        {
            double fromWidth = !double.IsNaN(hud.Width) && hud.Width > 0.0
                ? hud.Width
                : (hud.ActualWidth > 0.0 ? hud.ActualWidth : WindowPositioningHelper.CompactMediaWidth);
            if (Math.Abs(fromWidth - targetWidth) < 0.2) return;

            var anim = new DoubleAnimation(fromWidth, targetWidth, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Timeline.SetDesiredFrameRate(anim, _morphFps);
            hud.BeginAnimation(FrameworkElement.WidthProperty, anim);
        }

        public void PlayVolumeBoundaryNudge(int direction)
        {
            if (direction == 0 || _targets.VolumeHudNudgeTranslate == null) return;

            double offset = direction < 0 ? -3.5 : 3.5;
            var anim = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromMilliseconds(200)
            };
            anim.KeyFrames.Add(new EasingDoubleKeyFrame(offset, KeyTime.FromPercent(0.38), new CubicEase { EasingMode = EasingMode.EaseOut }));
            anim.KeyFrames.Add(new EasingDoubleKeyFrame(0.0, KeyTime.FromPercent(1.0), new CubicEase { EasingMode = EasingMode.EaseOut }));
            Timeline.SetDesiredFrameRate(anim, _morphFps);
            _targets.VolumeHudNudgeTranslate.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private void AnimateLeftBadges(bool visible, int durationMs)
        {
            AnimateLeftBadge(_targets.MediaAppBadge, _targets.MediaAppBadgeScale, visible, durationMs);
            AnimateLeftBadge(_targets.NoMediaBadge, _targets.NoMediaBadgeScale, visible, durationMs);
            AnimateLeftBadge(_targets.DormantDateBadge, _targets.DormantDateBadgeScale, visible, durationMs);
        }

        private void AnimateLeftBadge(FrameworkElement? badge, ScaleTransform? scale, bool visible, int durationMs)
        {
            if (badge == null) return;
            badge.IsHitTestVisible = visible;

            double targetOpacity = visible ? 1.0 : 0.0;
            double targetScaleX = visible ? 1.0 : 1.08;

            if (durationMs <= 0)
            {
                badge.BeginAnimation(UIElement.OpacityProperty, null);
                badge.Opacity = targetOpacity;
                if (scale != null)
                {
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    scale.ScaleX = targetScaleX;
                }
                return;
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var opAnim = new DoubleAnimation(badge.Opacity, targetOpacity, TimeSpan.FromMilliseconds(durationMs))
            {
                BeginTime = visible ? TimeSpan.FromMilliseconds(45) : TimeSpan.Zero,
                EasingFunction = ease
            };
            Timeline.SetDesiredFrameRate(opAnim, _morphFps);
            badge.BeginAnimation(UIElement.OpacityProperty, opAnim);

            if (scale != null)
            {
                var sxAnim = new DoubleAnimation(scale.ScaleX, targetScaleX, TimeSpan.FromMilliseconds(durationMs + 30))
                {
                    BeginTime = visible ? TimeSpan.FromMilliseconds(35) : TimeSpan.Zero,
                    EasingFunction = ease
                };
                Timeline.SetDesiredFrameRate(sxAnim, _morphFps);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, sxAnim);
            }
        }

        public void StopAll()
        {
            unchecked
            {
                _visibilityGeneration++;
                _volumeHudGeneration++;
            }

            StopMorphLoop();

            _morphKind = MorphKind.None;
            _isMorphing = false;

            StopWaveMotion();
            StopSquigglySeekWave(immediate: true);
            _waterClock?.Controller?.Remove();
            _waterClock = null;
            _isWaterRunning = false;

            _targets.Window?.BeginAnimation(UIElement.OpacityProperty, null);
            _targets.VolumeHudBorder?.BeginAnimation(UIElement.OpacityProperty, null);
        }

        private void StartMorphLoop()
        {
            _isMorphing = true;
            StopWaveMotion();

            if (_morphKind == MorphKind.Expand && _performanceMode != PerformanceMode.Eco)
            {
                StartWaterMotion();
            }
            else if (_morphKind == MorphKind.CompactWidth)
            {
                PauseWaterMotion();
            }

            AcquireHighResTimer();

            long now = Stopwatch.GetTimestamp();
            _morphStartTimestamp = now;
            _lastMorphFrameTimestamp = 0;

            if (!_isRenderingHooked)
            {
                _isRenderingHooked = true;
                CompositionTarget.Rendering += OnCompositionTargetRendering;
            }
        }

        private void StopMorphLoop()
        {
            if (_isRenderingHooked)
            {
                _isRenderingHooked = false;
                CompositionTarget.Rendering -= OnCompositionTargetRendering;
            }

            ReleaseHighResTimer();
        }

        private void AcquireHighResTimer()
        {
            if (_hasHighResTimer) return;
            try
            {
                TimeBeginPeriod(1);
                _hasHighResTimer = true;
            }
            catch
            {
                // Ignore if winmm timer resolution adjustment is unavailable
            }
        }

        private void ReleaseHighResTimer()
        {
            if (!_hasHighResTimer) return;
            _hasHighResTimer = false;
            try
            {
                TimeEndPeriod(1);
            }
            catch
            {
                // Ignore timer release errors
            }
        }

        private void OnCompositionTargetRendering(object? sender, EventArgs e)
        {
            if (!_isMorphing || _morphKind == MorphKind.None)
            {
                StopMorphLoop();
                return;
            }

            long now = Stopwatch.GetTimestamp();
            double elapsedMs = (now - _morphStartTimestamp) * TicksToMs;

            // Clamp any first-frame wake-up spike so morph opening never skips frames
            if (_lastMorphFrameTimestamp == 0 && elapsedMs > 16.0)
            {
                _morphStartTimestamp = now - (long)(16.0 / TicksToMs);
                elapsedMs = 16.0;
            }

            if (elapsedMs >= _morphDurationMs)
            {
                CompleteActiveMorph();
                return;
            }

            // High mode renders every native DWM VSync frame (120/144/165/240Hz).
            // Balanced (~60fps) and Eco (~45fps) throttle gently to save GPU power.
            double minFrameIntervalMs = _performanceMode switch
            {
                PerformanceMode.High => 0.0,
                PerformanceMode.Eco => 22.0,
                _ => 16.0
            };

            if (minFrameIntervalMs > 0.0 && _lastMorphFrameTimestamp != 0)
            {
                double sinceLastMs = (now - _lastMorphFrameTimestamp) * TicksToMs;
                if (sinceLastMs < minFrameIntervalMs)
                {
                    return;
                }
            }

            _lastMorphFrameTimestamp = now;
            double u = Math.Clamp(elapsedMs / _morphDurationMs, 0.0, 1.0);
            ApplyMorphFrame(elapsedMs, u);
        }

        private void ApplyMorphFrame(double elapsedMs, double u)
        {
            Border? compactBg = _targets.CompactAmbientBackground;
            FrameworkElement? expandedBackground = _targets.ExpandedBackground;
            FrameworkElement? compactGrid = _targets.CompactContentGrid;
            FrameworkElement? expandedGrid = _targets.ExpandedContentGrid;

            // Unclamped iOS spring curve preserves the subtle ~0.7% organic cushion on expand.
            double s = SpringEase.Evaluate(u, _morphDamping, _morphOmega);

            switch (_morphKind)
            {
                case MorphKind.Expand:
                {
                    SetIslandShape(
                        Lerp(_startWidth, WindowPositioningHelper.ExpandedWidth, s),
                        Lerp(_startHeight, WindowPositioningHelper.ExpandedHeight, s),
                        Lerp(_startOuterRadius, ExpandedOuterRadius, s));

                    if (compactBg != null)
                    {
                        // Keep compact ambient base steady while expanded ambient blooms in, then fade out seamlessly.
                        double pCompactBg = CubicOut(SegmentProgress(elapsedMs, 120.0, 360.0));
                        compactBg.Opacity = Lerp(_startCompactBgOpacity, 0.0, pCompactBg);
                        if (elapsedMs >= 360.0)
                        {
                            compactBg.Visibility = Visibility.Hidden;
                        }
                    }

                    if (expandedBackground != null)
                    {
                        double targetExpBg = _isDormant ? 0.0 : 1.0;
                        double pExpBg = CubicOut(SegmentProgress(elapsedMs, 0.0, 360.0));
                        expandedBackground.Opacity = Lerp(_startExpandedBackgroundOpacity, targetExpBg, pExpBg);
                    }

                    if (compactGrid != null)
                    {
                        double pCompact = CubicOut(SegmentProgress(elapsedMs, 0.0, 140.0));
                        compactGrid.Opacity = Lerp(_startCompactOpacity, 0.0, pCompact);
                        if (_targets.CompactScale != null)
                        {
                            double cs = Lerp(_startCompactScale, 0.94, pCompact);
                            _targets.CompactScale.ScaleX = cs;
                            _targets.CompactScale.ScaleY = cs;
                        }

                        if (elapsedMs >= 140.0)
                        {
                            compactGrid.Visibility = Visibility.Hidden;
                        }
                    }

                    if (expandedGrid != null)
                    {
                        double pExpOp = CubicOut(SegmentProgress(elapsedMs, _isRetargeting ? 0.0 : 95.0, 415.0));
                        expandedGrid.Opacity = Lerp(_startExpandedOpacity, 1.0, pExpOp);

                        double pExpTransform = QuartOut(SegmentProgress(elapsedMs, _isRetargeting ? 0.0 : 75.0, 485.0));
                        if (_targets.ExpandedScale != null)
                        {
                            double es = Lerp(_startExpandedScale, 1.0, pExpTransform);
                            _targets.ExpandedScale.ScaleX = es;
                            _targets.ExpandedScale.ScaleY = es;
                        }

                        if (_targets.ExpandedTranslate != null)
                        {
                            _targets.ExpandedTranslate.Y = Lerp(_startExpandedTranslateY, 0.0, pExpTransform);
                        }
                    }

                    break;
                }

                case MorphKind.Collapse:
                {
                    double targetCompactH = ResolveCompactHeight(_lastHasMedia, _isDormant, _notchEdge);
                    SetIslandShape(
                        Lerp(_startWidth, _morphTargetCompactWidth, s),
                        Lerp(_startHeight, targetCompactH, s),
                        Lerp(_startOuterRadius, CompactOuterRadius, s));

                    double compactBgProgress = CubicOut(SegmentProgress(elapsedMs, 80.0, 360.0));
                    if (compactBg != null)
                    {
                        double targetCompactBg = _isDormant ? 0.0 : 1.0;
                        compactBg.Opacity = Lerp(_startCompactBgOpacity, targetCompactBg, compactBgProgress);
                    }

                    double expandedBgProgress = CubicOut(SegmentProgress(elapsedMs, 0.0, 260.0));
                    if (expandedBackground != null)
                    {
                        expandedBackground.Opacity = Lerp(_startExpandedBackgroundOpacity, 0.0, expandedBgProgress);
                        if (expandedBgProgress >= 1.0)
                        {
                            expandedBackground.Visibility = Visibility.Hidden;
                            PauseWaterMotion();
                        }
                    }

                    if (expandedGrid != null)
                    {
                        double pExpOp = CubicOut(SegmentProgress(elapsedMs, 0.0, 130.0));
                        expandedGrid.Opacity = Lerp(_startExpandedOpacity, 0.0, pExpOp);

                        double pExpTransform = CubicOut(SegmentProgress(elapsedMs, 0.0, 150.0));
                        if (_targets.ExpandedScale != null)
                        {
                            double es = Lerp(_startExpandedScale, 0.93, pExpTransform);
                            _targets.ExpandedScale.ScaleX = es;
                            _targets.ExpandedScale.ScaleY = es;
                        }

                        if (_targets.ExpandedTranslate != null)
                        {
                            double targetY = _morphExpandDownwards ? -6.0 : 6.0;
                            _targets.ExpandedTranslate.Y = Lerp(_startExpandedTranslateY, targetY, pExpTransform);
                        }

                        if (elapsedMs >= 150.0)
                        {
                            expandedGrid.Visibility = Visibility.Hidden;
                        }
                    }

                    if (compactGrid != null)
                    {
                        double pCompactOp = CubicOut(SegmentProgress(elapsedMs, _isRetargeting ? 0.0 : 110.0, 360.0));
                        compactGrid.Opacity = Lerp(_startCompactOpacity, 1.0, pCompactOp);

                        double pCompactScale = QuartOut(SegmentProgress(elapsedMs, _isRetargeting ? 0.0 : 95.0, 405.0));
                        if (_targets.CompactScale != null)
                        {
                            double cs = Lerp(_startCompactScale, 1.0, pCompactScale);
                            _targets.CompactScale.ScaleX = cs;
                            _targets.CompactScale.ScaleY = cs;
                        }
                    }

                    break;
                }

                case MorphKind.CompactWidth:
                    SetIslandShape(
                        Lerp(_startWidth, _morphTargetCompactWidth, s),
                        Lerp(_startHeight, _morphTargetCompactHeight, s),
                        CompactOuterRadius);
                    break;
            }
        }

        private void SetIslandShape(double width, double height, double radius)
        {
            if (_targets.IslandBorder is not { } border) return;

            double clampedWidth = Math.Max(40.0, width);
            double clampedHeight = Math.Max(20.0, height);
            double clampedRadius = Math.Max(1.0, radius);

            _currentLogicalWidth = clampedWidth;
            _currentLogicalHeight = clampedHeight;
            _currentLogicalRadius = clampedRadius;

            bool isNotch = _notchEdge != NotchEdge.None;
            double innerCornerRadius = Math.Min(clampedRadius, Math.Min(clampedWidth / 2.0, clampedHeight - 1.0));
            double morphT = Math.Clamp((clampedRadius - CompactOuterRadius) / (ExpandedOuterRadius - CompactOuterRadius), 0.0, 1.0);
            double desiredEarRadius = Lerp(6.0, 10.0, morphT);
            double earRadius = Math.Min(desiredEarRadius, Math.Max(1.0, clampedHeight - innerCornerRadius));

            double innerW;
            double innerH;

            if (isNotch)
            {
                double totalWidth = clampedWidth + (2.0 * earRadius);

                border.Width = totalWidth;
                border.Height = clampedHeight;
                border.Background = Brushes.Transparent;
                border.BorderThickness = new Thickness(0);
                border.CornerRadius = new CornerRadius(0);

                innerW = totalWidth;
                innerH = clampedHeight;

                var (fillGeometry, strokeGeometry) = BuildNotchGeometries(
                    clampedWidth,
                    clampedHeight,
                    earRadius,
                    innerCornerRadius,
                    _notchEdge == NotchEdge.Top);

                if (_targets.IslandContentGrid is { } contentGrid)
                {
                    contentGrid.Clip = fillGeometry;
                }

                if (_targets.NotchShellFillPath is { } fillPath)
                {
                    fillPath.Fill = _shellFillBrush;
                    fillPath.Data = fillGeometry;
                    fillPath.Visibility = Visibility.Visible;
                }

                if (_targets.NotchShellStrokePath is { } strokePath)
                {
                    strokePath.Data = strokeGeometry;
                    strokePath.Visibility = Visibility.Visible;
                }

                if (_targets.CompactAmbientBackground is { Visibility: Visibility.Visible } background)
                {
                    var zeroCr = new CornerRadius(0);
                    background.CornerRadius = zeroCr;
                    if (_targets.CompactAmbientSheen is { } sheen)
                    {
                        sheen.CornerRadius = zeroCr;
                    }
                }
            }
            else
            {
                border.Width = clampedWidth;
                border.Height = clampedHeight;
                border.Background = _shellFillBrush;
                border.BorderThickness = new Thickness(1);
                border.CornerRadius = new CornerRadius(clampedRadius);

                if (_targets.NotchShellFillPath is { } fillPath)
                {
                    fillPath.Visibility = Visibility.Collapsed;
                }

                if (_targets.NotchShellStrokePath is { } strokePath)
                {
                    strokePath.Visibility = Visibility.Collapsed;
                }

                innerW = Math.Max(0.0, clampedWidth - 2.0);
                innerH = Math.Max(0.0, clampedHeight - 2.0);
                double innerRadius = Math.Max(0.0, clampedRadius - 1.0);

                if (_targets.CompactAmbientBackground is { Visibility: Visibility.Visible } background)
                {
                    var cr = new CornerRadius(innerRadius);
                    background.CornerRadius = cr;
                    if (_targets.CompactAmbientSheen is { } sheen)
                    {
                        sheen.CornerRadius = cr;
                    }
                }

                if (_targets.IslandContentClip is { } clip)
                {
                    clip.Rect = new Rect(0, 0, innerW, innerH);
                    clip.RadiusX = innerRadius;
                    clip.RadiusY = innerRadius;

                    if (_targets.IslandContentGrid is { } contentGrid && !ReferenceEquals(contentGrid.Clip, clip))
                    {
                        contentGrid.Clip = clip;
                    }
                }
            }

            if (_targets.BottomHoverBuffer is { } hoverBuffer)
            {
                hoverBuffer.Width = clampedWidth;
            }

            if (_targets.ExpandedBackgroundOffset is { } offset)
            {
                double bgFullWidth = WindowPositioningHelper.ExpandedWidth + BackgroundHorizontalBleed;
                double halfBleedY = BackgroundOvershootBleed / 2.0;

                // Keep the expanded ambient canvas centered and full-bleed across both floating pill and notch ears.
                offset.X = (innerW - bgFullWidth) / 2.0;
                offset.Y = border.VerticalAlignment == VerticalAlignment.Top
                    ? -halfBleedY
                    : innerH - WindowPositioningHelper.ExpandedHeight - halfBleedY;
            }

            if (_targets.CompactCenterTranslate is { } compactCenter)
            {
                compactCenter.X = (innerW - 200.0) / 2.0;
                compactCenter.Y = (innerH - 30.0) / 2.0;
            }

            if (_targets.ExpandedCenterTranslate is { } expandedCenter)
            {
                expandedCenter.X = (innerW - 368.0) / 2.0;
                expandedCenter.Y = (innerH - 138.0) / 2.0;
            }
        }

        private static (StreamGeometry Fill, StreamGeometry Stroke) BuildNotchGeometries(
            double bodyWidth,
            double height,
            double earRadius,
            double innerCornerRadius,
            bool isTopNotch)
        {
            double er = earRadius;
            double ir = innerCornerRadius;
            double totalW = bodyWidth + (2.0 * er);
            var earArcSize = new Size(er, er);
            var innerArcSize = new Size(ir, ir);
            bool hasVerticalWall = (height - ir) > (er + 0.01);

            static void TraceContour(
                StreamGeometryContext ctx,
                double w,
                double h,
                double earR,
                double innerR,
                double totW,
                Size earSz,
                Size innerSz,
                bool hasWall,
                bool topNotch,
                bool isFilled,
                bool isClosed,
                bool isStroked)
            {
                double leftWallX = earR;
                double rightWallX = earR + w;
                double leftFlatX = earR + innerR;
                double rightFlatX = rightWallX - innerR;

                if (topNotch)
                {
                    ctx.BeginFigure(new Point(0.0, 0.0), isFilled, isClosed);
                    // Top-left concave ear (center at (0, earR), 12->3 o'clock = Clockwise)
                    ctx.ArcTo(new Point(leftWallX, earR), earSz, 0.0, false, SweepDirection.Clockwise, isStroked, true);
                    if (hasWall)
                    {
                        ctx.LineTo(new Point(leftWallX, h - innerR), isStroked, true);
                    }
                    // Bottom-left convex corner (center at (earR + innerR, h - innerR), 9->6 o'clock = Counterclockwise)
                    ctx.ArcTo(new Point(leftFlatX, h), innerSz, 0.0, false, SweepDirection.Counterclockwise, isStroked, true);
                    ctx.LineTo(new Point(rightFlatX, h), isStroked, true);
                    // Bottom-right convex corner (center at (rightFlatX, h - innerR), 6->3 o'clock = Counterclockwise)
                    ctx.ArcTo(new Point(rightWallX, h - innerR), innerSz, 0.0, false, SweepDirection.Counterclockwise, isStroked, true);
                    if (hasWall)
                    {
                        ctx.LineTo(new Point(rightWallX, earR), isStroked, true);
                    }
                    // Top-right concave ear (center at (totW, earR), 9->12 o'clock = Clockwise)
                    ctx.ArcTo(new Point(totW, 0.0), earSz, 0.0, false, SweepDirection.Clockwise, isStroked, true);
                }
                else
                {
                    ctx.BeginFigure(new Point(0.0, h), isFilled, isClosed);
                    // Bottom-left concave ear (center at (0, h - earR), 6->3 o'clock = Counterclockwise)
                    ctx.ArcTo(new Point(leftWallX, h - earR), earSz, 0.0, false, SweepDirection.Counterclockwise, isStroked, true);
                    if (hasWall)
                    {
                        ctx.LineTo(new Point(leftWallX, innerR), isStroked, true);
                    }
                    // Top-left convex corner (center at (earR + innerR, innerR), 9->12 o'clock = Clockwise)
                    ctx.ArcTo(new Point(leftFlatX, 0.0), innerSz, 0.0, false, SweepDirection.Clockwise, isStroked, true);
                    ctx.LineTo(new Point(rightFlatX, 0.0), isStroked, true);
                    // Top-right convex corner (center at (rightFlatX, innerR), 12->3 o'clock = Clockwise)
                    ctx.ArcTo(new Point(rightWallX, innerR), innerSz, 0.0, false, SweepDirection.Clockwise, isStroked, true);
                    if (hasWall)
                    {
                        ctx.LineTo(new Point(rightWallX, h - earR), isStroked, true);
                    }
                    // Bottom-right concave ear (center at (totW, h - earR), 9->6 o'clock = Counterclockwise)
                    ctx.ArcTo(new Point(totW, h), earSz, 0.0, false, SweepDirection.Counterclockwise, isStroked, true);
                }
            }

            var fill = new StreamGeometry();
            using (StreamGeometryContext ctx = fill.Open())
            {
                TraceContour(ctx, bodyWidth, height, er, ir, totalW, earArcSize, innerArcSize, hasVerticalWall, isTopNotch,
                    isFilled: true, isClosed: true, isStroked: false);
            }
            fill.Freeze();

            var stroke = new StreamGeometry();
            using (StreamGeometryContext ctx = stroke.Open())
            {
                TraceContour(ctx, bodyWidth, height, er, ir, totalW, earArcSize, innerArcSize, hasVerticalWall, isTopNotch,
                    isFilled: false, isClosed: false, isStroked: true);
            }
            stroke.Freeze();

            return (fill, stroke);
        }

        private void CompleteActiveMorph()
        {
            MorphKind completedKind = _morphKind;

            Border? compactBg = _targets.CompactAmbientBackground;
            FrameworkElement? expandedBackground = _targets.ExpandedBackground;
            FrameworkElement? compactGrid = _targets.CompactContentGrid;
            FrameworkElement? expandedGrid = _targets.ExpandedContentGrid;

            switch (completedKind)
            {
                case MorphKind.Expand:
                    SetIslandShape(WindowPositioningHelper.ExpandedWidth, WindowPositioningHelper.ExpandedHeight, 23.0);

                    if (compactBg != null)
                    {
                        compactBg.Opacity = 0.0;
                        compactBg.Visibility = Visibility.Hidden;
                    }

                    if (expandedBackground != null)
                    {
                        expandedBackground.Visibility = _isDormant ? Visibility.Hidden : Visibility.Visible;
                        expandedBackground.Opacity = _isDormant ? 0.0 : 1.0;
                    }

                    if (compactGrid != null)
                    {
                        compactGrid.Opacity = 0.0;
                        compactGrid.Visibility = Visibility.Hidden;
                    }

                    if (expandedGrid != null)
                    {
                        expandedGrid.Visibility = Visibility.Visible;
                        expandedGrid.Opacity = 1.0;
                    }

                    if (_targets.ExpandedScale != null)
                    {
                        _targets.ExpandedScale.ScaleX = 1.0;
                        _targets.ExpandedScale.ScaleY = 1.0;
                    }

                    if (_targets.ExpandedTranslate != null)
                    {
                        _targets.ExpandedTranslate.Y = 0.0;
                    }
                    break;

                case MorphKind.Collapse:
                    SetIslandShape(
                        _morphTargetCompactWidth,
                        ResolveCompactHeight(_lastHasMedia, _isDormant, _notchEdge),
                        CompactOuterRadius);

                    if (compactBg != null)
                    {
                        compactBg.Visibility = _isDormant ? Visibility.Hidden : Visibility.Visible;
                        compactBg.Opacity = _isDormant ? 0.0 : 1.0;
                    }

                    if (compactGrid != null)
                    {
                        compactGrid.Visibility = Visibility.Visible;
                        compactGrid.Opacity = 1.0;
                    }

                    if (_targets.CompactScale != null)
                    {
                        _targets.CompactScale.ScaleX = 1.0;
                        _targets.CompactScale.ScaleY = 1.0;
                    }

                    if (expandedBackground != null)
                    {
                        expandedBackground.Opacity = 0.0;
                        expandedBackground.Visibility = Visibility.Hidden;
                    }

                    PauseWaterMotion();

                    if (expandedGrid != null)
                    {
                        expandedGrid.Opacity = 0.0;
                        expandedGrid.Visibility = Visibility.Hidden;
                    }

                    break;

                case MorphKind.CompactWidth:
                    SetIslandShape(_morphTargetCompactWidth, _morphTargetCompactHeight, CompactOuterRadius);
                    break;
            }

            StopMorphLoop();

            _morphKind = MorphKind.None;
            _isMorphing = false;

            if (_lastIsVisible && !_lastIsHiddenByFullscreen)
            {
                if (_lastIsExpanded && _performanceMode != PerformanceMode.Eco)
                {
                    StartWaterMotion();
                }
                else if (!_lastIsExpanded && _lastIsPlaying)
                {
                    StartWaveMotion();
                }
            }

            SyncSquigglySeekWave();
        }

        private void SyncSquigglySeekWave()
        {
            bool activeVisible = _lastIsVisible && !_lastIsHiddenByFullscreen;
            bool shouldShowWaveVisual = activeVisible &&
                _lastIsExpanded &&
                _lastIsPlaying &&
                !_isLiveStream &&
                !_isSeekInteracting &&
                _performanceMode != PerformanceMode.Eco &&
                _waterFps > 0;

            bool shouldRunWaveDrift = shouldShowWaveVisual && !_isMorphing;

            if (shouldShowWaveVisual)
            {
                if (shouldRunWaveDrift)
                {
                    StartSquigglySeekWaveDrift();
                }
                else
                {
                    PauseSquigglySeekWaveDrift();
                }

                ShowSquigglySeekWaveVisual(immediate: _isMorphing);
            }
            else
            {
                PauseSquigglySeekWaveDrift();

                // During collapse morph, keep current visual frozen while card fades out over 130ms
                if (_isMorphing && _morphKind == MorphKind.Collapse)
                {
                    return;
                }

                StopSquigglySeekWave(immediate: !activeVisible || !_lastIsExpanded);
            }
        }

        private void StartSquigglySeekWaveDrift()
        {
            if (_isSquigglyRunning) return;

            int targetFps = Math.Max(24, _waterFps);
            if (_targets.SquigglyPhaseTranslate != null)
            {
                // Front wave drifts LEFT over a 336px non-repeating super-period (~30 px/s)
                double wrappedX = WrapNegative(_targets.SquigglyPhaseTranslate.X, SquigglyWavelength);
                var frontAnim = new DoubleAnimation(wrappedX, wrappedX - SquigglyWavelength, TimeSpan.FromMilliseconds(11200))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                };
                Timeline.SetDesiredFrameRate(frontAnim, targetFps);
                _targets.SquigglyPhaseTranslate.BeginAnimation(TranslateTransform.XProperty, frontAnim);
            }

            if (_targets.LiquidBackPhaseTranslate != null)
            {
                // Back wave drifts RIGHT over a coprime 418px super-period (~26.5 px/s)
                double wrappedBackX = WrapNegative(_targets.LiquidBackPhaseTranslate.X, BackWaveWavelength);
                var backAnim = new DoubleAnimation(wrappedBackX, wrappedBackX + BackWaveWavelength, TimeSpan.FromMilliseconds(15800))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                };
                Timeline.SetDesiredFrameRate(backAnim, targetFps);
                _targets.LiquidBackPhaseTranslate.BeginAnimation(TranslateTransform.XProperty, backAnim);
            }

            _isSquigglyRunning = true;
        }

        private void PauseSquigglySeekWaveDrift()
        {
            if (!_isSquigglyRunning) return;

            if (_targets.SquigglyPhaseTranslate != null)
            {
                double currentX = WrapNegative(_targets.SquigglyPhaseTranslate.X, SquigglyWavelength);
                _targets.SquigglyPhaseTranslate.BeginAnimation(TranslateTransform.XProperty, null);
                _targets.SquigglyPhaseTranslate.X = currentX;
            }
            if (_targets.LiquidBackPhaseTranslate != null)
            {
                double currentBackX = WrapNegative(_targets.LiquidBackPhaseTranslate.X, BackWaveWavelength);
                _targets.LiquidBackPhaseTranslate.BeginAnimation(TranslateTransform.XProperty, null);
                _targets.LiquidBackPhaseTranslate.X = currentBackX;
            }
            _isSquigglyRunning = false;
        }

        private static double WrapNegative(double value, double period)
        {
            double mod = value % period;
            if (mod > 0.0) mod -= period;
            return mod;
        }

        private static double WrapPositive(double value, double period)
        {
            double mod = value % period;
            if (mod < 0.0) mod += period;
            return mod;
        }

        private void ShowSquigglySeekWaveVisual(bool immediate)
        {
            if (immediate)
            {
                _isSquigglyWaving = true;
                _seekWaveGeneration++;

                if (_targets.LiquidWaveHost != null)
                {
                    _targets.LiquidWaveHost.BeginAnimation(UIElement.OpacityProperty, null);
                    _targets.LiquidWaveHost.Visibility = Visibility.Visible;
                    _targets.LiquidWaveHost.Opacity = 1.0;
                }
                if (_targets.SquigglyAmplitudeScale != null)
                {
                    _targets.SquigglyAmplitudeScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _targets.SquigglyAmplitudeScale.ScaleY = 1.0;
                }
                if (_targets.FlatPlayedBar != null)
                {
                    _targets.FlatPlayedBar.BeginAnimation(UIElement.OpacityProperty, null);
                    _targets.FlatPlayedBar.Opacity = 0.0;
                }
                if (_targets.FlatPlayedGlow != null)
                {
                    _targets.FlatPlayedGlow.BeginAnimation(UIElement.OpacityProperty, null);
                    _targets.FlatPlayedGlow.Opacity = 0.0;
                    _targets.FlatPlayedGlow.Visibility = Visibility.Collapsed;
                }
                return;
            }

            if (_isSquigglyWaving) return;
            _isSquigglyWaving = true;
            _seekWaveGeneration++;

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var dur = TimeSpan.FromMilliseconds(240);

            if (_targets.LiquidWaveHost != null)
            {
                _targets.LiquidWaveHost.Visibility = Visibility.Visible;
                var waveIn = new DoubleAnimation(1.0, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(waveIn, _morphFps);
                _targets.LiquidWaveHost.BeginAnimation(UIElement.OpacityProperty, waveIn);
            }

            if (_targets.SquigglyAmplitudeScale != null)
            {
                var scaleAnim = new DoubleAnimation(1.0, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(scaleAnim, _morphFps);
                _targets.SquigglyAmplitudeScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            }

            if (_targets.FlatPlayedBar != null)
            {
                var flatOut = new DoubleAnimation(0.0, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(flatOut, _morphFps);
                _targets.FlatPlayedBar.BeginAnimation(UIElement.OpacityProperty, flatOut);
            }

            if (_targets.FlatPlayedGlow != null)
            {
                var glowOut = new DoubleAnimation(0.0, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(glowOut, _morphFps);
                _targets.FlatPlayedGlow.BeginAnimation(UIElement.OpacityProperty, glowOut);
            }
        }

        private void StopSquigglySeekWave(bool immediate)
        {
            PauseSquigglySeekWaveDrift();

            double flatGlowTarget = _performanceMode == PerformanceMode.Eco ? 0.0 : 0.46;

            if (immediate)
            {
                _isSquigglyWaving = false;
                _seekWaveGeneration++;

                if (_targets.SquigglyAmplitudeScale != null)
                {
                    _targets.SquigglyAmplitudeScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _targets.SquigglyAmplitudeScale.ScaleY = 0.45;
                }
                if (_targets.LiquidWaveHost != null)
                {
                    _targets.LiquidWaveHost.BeginAnimation(UIElement.OpacityProperty, null);
                    _targets.LiquidWaveHost.Opacity = 0.0;
                    _targets.LiquidWaveHost.Visibility = Visibility.Collapsed;
                }
                if (_targets.FlatPlayedBar != null)
                {
                    _targets.FlatPlayedBar.BeginAnimation(UIElement.OpacityProperty, null);
                    _targets.FlatPlayedBar.Opacity = 1.0;
                }
                if (_targets.FlatPlayedGlow != null)
                {
                    _targets.FlatPlayedGlow.BeginAnimation(UIElement.OpacityProperty, null);
                    _targets.FlatPlayedGlow.Opacity = flatGlowTarget;
                    _targets.FlatPlayedGlow.Visibility = flatGlowTarget > 0.01 ? Visibility.Visible : Visibility.Collapsed;
                }
                return;
            }

            if (!_isSquigglyWaving)
            {
                if (_targets.FlatPlayedGlow != null)
                {
                    _targets.FlatPlayedGlow.Visibility = flatGlowTarget > 0.01 ? Visibility.Visible : Visibility.Collapsed;
                    _targets.FlatPlayedGlow.Opacity = flatGlowTarget;
                }
                return;
            }

            _isSquigglyWaving = false;
            int gen = ++_seekWaveGeneration;

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var dur = TimeSpan.FromMilliseconds(200);

            if (_targets.SquigglyAmplitudeScale != null)
            {
                var scaleAnim = new DoubleAnimation(0.45, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(scaleAnim, _morphFps);
                _targets.SquigglyAmplitudeScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            }

            if (_targets.LiquidWaveHost != null)
            {
                var waveOut = new DoubleAnimation(0.0, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(waveOut, _morphFps);
                waveOut.Completed += (_, _) =>
                {
                    if (gen == _seekWaveGeneration && !_isSquigglyWaving && _targets.LiquidWaveHost != null)
                    {
                        _targets.LiquidWaveHost.Visibility = Visibility.Collapsed;
                    }
                };
                _targets.LiquidWaveHost.BeginAnimation(UIElement.OpacityProperty, waveOut);
            }

            if (_targets.FlatPlayedBar != null)
            {
                var flatIn = new DoubleAnimation(1.0, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(flatIn, _morphFps);
                _targets.FlatPlayedBar.BeginAnimation(UIElement.OpacityProperty, flatIn);
            }

            if (_targets.FlatPlayedGlow != null)
            {
                if (flatGlowTarget > 0.01)
                {
                    _targets.FlatPlayedGlow.Visibility = Visibility.Visible;
                }
                var glowIn = new DoubleAnimation(flatGlowTarget, dur) { EasingFunction = ease };
                Timeline.SetDesiredFrameRate(glowIn, _morphFps);
                if (flatGlowTarget <= 0.01)
                {
                    glowIn.Completed += (_, _) =>
                    {
                        if (gen == _seekWaveGeneration && _targets.FlatPlayedGlow != null)
                        {
                            _targets.FlatPlayedGlow.Visibility = Visibility.Collapsed;
                        }
                    };
                }
                _targets.FlatPlayedGlow.BeginAnimation(UIElement.OpacityProperty, glowIn);
            }
        }

        private void StartWaveMotion()
        {
            _isWaveRunning = true;
            var sine = new SineEase { EasingMode = EasingMode.EaseInOut };

            StartWaveBar(_targets.WaveScale1, 0.25, 0.90, 420, 0, sine);
            StartWaveBar(_targets.WaveScale2, 0.35, 1.00, 320, 80, sine);
            StartWaveBar(_targets.WaveScale3, 0.20, 0.95, 380, 150, sine);
            StartWaveBar(_targets.WaveScale4, 0.30, 0.80, 450, 220, sine);
        }

        private void StartWaveBar(
            ScaleTransform? scale,
            double from,
            double to,
            int durationMs,
            int beginMs,
            IEasingFunction easing)
        {
            if (scale == null) return;

            var anim = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(durationMs))
            {
                BeginTime = TimeSpan.FromMilliseconds(beginMs),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = easing
            };
            Timeline.SetDesiredFrameRate(anim, _waveFps);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }

        private void StopWaveMotion()
        {
            _isWaveRunning = false;

            StopWaveBar(_targets.WaveScale1, 0.28);
            StopWaveBar(_targets.WaveScale2, 0.50);
            StopWaveBar(_targets.WaveScale3, 0.28);
            StopWaveBar(_targets.WaveScale4, 0.38);
        }

        private static void StopWaveBar(ScaleTransform? scale, double idleScaleY)
        {
            if (scale == null) return;
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleY = idleScaleY;
        }

        private void EnsureWaterClockPrewarmed()
        {
            if (_waterFps <= 0) return;

            if (_waterClock == null || _waterClockFps != _waterFps)
            {
                TimeSpan elapsed = _waterClock?.CurrentTime ?? TimeSpan.Zero;
                _waterClock?.Controller?.Remove();
                _waterClock = CreateWaterClock(elapsed);
                _waterClockFps = _waterFps;
                _waterClock.Controller?.Pause();
                _isWaterRunning = false;
            }
        }

        private void StartWaterMotion()
        {
            if (_waterFps <= 0)
            {
                PauseWaterMotion();
                return;
            }

            if (_waterClock == null || _waterClockFps != _waterFps)
            {
                TimeSpan elapsed = _waterClock?.CurrentTime ?? TimeSpan.Zero;
                _waterClock?.Controller?.Remove();
                _waterClock = CreateWaterClock(elapsed);
                _waterClockFps = _waterFps;
            }
            else if (!_isWaterRunning)
            {
                _waterClock.Controller?.Resume();
            }

            _isWaterRunning = true;
        }

        private ClockGroup CreateWaterClock(TimeSpan elapsed)
        {
            var timeline = new ParallelTimeline
            {
                BeginTime = -elapsed,
                Duration = Duration.Forever
            };
            Timeline.SetDesiredFrameRate(timeline, _waterFps);
            var channels = new List<(Animatable Target, DependencyProperty Property)>();
            var sine = new SineEase { EasingMode = EasingMode.EaseInOut };

            void AddChannel(Animatable? target, DependencyProperty property, double from, double to, double seconds)
            {
                if (target == null || Math.Abs(to - from) < 1e-6) return;

                // Offset the sine wave so its first value matches the static morph pose.
                double baseValue = (double)target.GetAnimationBaseValue(property);
                double fraction = Math.Clamp((baseValue - from) / (to - from), 0.0, 1.0);
                double phase = Math.Acos(1.0 - (2.0 * fraction)) / Math.PI;
                timeline.Children.Add(new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds))
                {
                    BeginTime = TimeSpan.FromSeconds(-seconds * phase),
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = sine
                });
                channels.Add((target, property));
            }

            AddChannel(_targets.GradientRotate, RotateTransform.AngleProperty, -18.0, 18.0, 10.5);
            AddChannel(_targets.GradientTranslate, TranslateTransform.XProperty, -0.14, 0.14, 7.2);
            AddChannel(_targets.GradientTranslate, TranslateTransform.YProperty, -0.10, 0.10, 8.8);
            AddChannel(_targets.GradientScale, ScaleTransform.ScaleXProperty, 1.0, 1.20, 8.0);
            AddChannel(_targets.GradientScale, ScaleTransform.ScaleYProperty, 1.0, 1.20, 8.0);
            AddChannel(_targets.ExpandedColorStopMid1, GradientStop.OffsetProperty, 0.24, 0.40, 6.2);
            AddChannel(_targets.ExpandedColorStopMid2, GradientStop.OffsetProperty, 0.50, 0.68, 7.8);
            AddChannel(_targets.RadialTranslate, TranslateTransform.XProperty, 0.14, -0.14, 8.4);
            AddChannel(_targets.RadialTranslate, TranslateTransform.YProperty, -0.10, 0.10, 6.6);
            AddChannel(_targets.RadialScale, ScaleTransform.ScaleXProperty, 0.95, 1.25, 9.2);
            AddChannel(_targets.RadialScale, ScaleTransform.ScaleYProperty, 0.95, 1.25, 9.2);

            var clock = (ClockGroup)timeline.CreateClock(hasControllableRoot: true);
            for (int i = 0; i < channels.Count; i++)
            {
                var (target, property) = channels[i];
                target.ApplyAnimationClock(property, (AnimationClock)clock.Children[i]);
            }

            return clock;
        }

        private void PauseWaterMotion()
        {
            if (!_isWaterRunning) return;

            _waterClock?.Controller?.Pause();
            _isWaterRunning = false;
        }

        private void ApplyWaveBarTints(Color wave1, Color wave2, int durationMs)
        {
            SetBarTint(_targets.WaveBar1, wave1, durationMs);
            SetBarTint(_targets.WaveBar2, LerpColor(wave1, wave2, 0.33), durationMs);
            SetBarTint(_targets.WaveBar3, LerpColor(wave1, wave2, 0.67), durationMs);
            SetBarTint(_targets.WaveBar4, wave2, durationMs);
        }

        private void SetBarTint(Border? bar, Color color, int durationMs)
        {
            if (bar == null) return;

            if (bar.Background is not SolidColorBrush brush || brush.IsFrozen)
            {
                Color initial = bar.Background is SolidColorBrush existing ? existing.Color : color;
                brush = new SolidColorBrush(initial);
                bar.Background = brush;
            }

            if (durationMs <= 0)
            {
                brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                brush.Color = color;
                return;
            }

            var anim = new ColorAnimation(color, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Timeline.SetDesiredFrameRate(anim, _waveFps);
            brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
        }

        private static void SetStopColorImmediate(GradientStop? stop, Color color)
        {
            if (stop == null) return;
            stop.BeginAnimation(GradientStop.ColorProperty, null);
            stop.Color = color;
        }

        private static void AnimateStopColor(
            GradientStop? stop,
            Color color,
            TimeSpan duration,
            IEasingFunction easing,
            int fps)
        {
            if (stop == null) return;
            var anim = new ColorAnimation(color, duration) { EasingFunction = easing };
            Timeline.SetDesiredFrameRate(anim, fps);
            stop.BeginAnimation(GradientStop.ColorProperty, anim);
        }

        private static Color LerpColor(Color a, Color b, double t)
        {
            byte r = (byte)Math.Clamp((int)Math.Round(a.R + ((b.R - a.R) * t)), 0, 255);
            byte g = (byte)Math.Clamp((int)Math.Round(a.G + ((b.G - a.G) * t)), 0, 255);
            byte bl = (byte)Math.Clamp((int)Math.Round(a.B + ((b.B - a.B) * t)), 0, 255);
            return Color.FromRgb(r, g, bl);
        }

        private static double SegmentProgress(double elapsedMs, double startMs, double endMs)
        {
            if (elapsedMs <= startMs) return 0.0;
            if (elapsedMs >= endMs) return 1.0;
            return (elapsedMs - startMs) / (endMs - startMs);
        }

        /// <summary>
        /// Plays a silky, staggered, directional track-switch glide (~370–400ms QuarticEase EaseOut)
        /// for both Compact Pill and Expanded Card. Completely interruptible on rapid skipping
        /// and never delays data binding or drops into a stuck hidden state.
        /// </summary>
        public void PlayTrackSwitchTransition(bool isExpanded, int direction = 1)
        {
            static void SnapClean(
                FrameworkElement? art,
                ScaleTransform? artScale,
                TranslateTransform? artTranslate,
                FrameworkElement? title,
                TranslateTransform? titleTranslate,
                FrameworkElement? artist,
                TranslateTransform? artistTranslate)
            {
                if (art != null)
                {
                    art.BeginAnimation(UIElement.OpacityProperty, null);
                    art.Opacity = 1.0;
                }
                if (artScale != null)
                {
                    artScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    artScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    artScale.ScaleX = 1.0;
                    artScale.ScaleY = 1.0;
                }
                if (artTranslate != null)
                {
                    artTranslate.BeginAnimation(TranslateTransform.XProperty, null);
                    artTranslate.BeginAnimation(TranslateTransform.YProperty, null);
                    artTranslate.X = 0.0;
                    artTranslate.Y = 0.0;
                }
                if (title != null)
                {
                    title.BeginAnimation(UIElement.OpacityProperty, null);
                    title.Opacity = 1.0;
                }
                if (titleTranslate != null)
                {
                    titleTranslate.BeginAnimation(TranslateTransform.XProperty, null);
                    titleTranslate.BeginAnimation(TranslateTransform.YProperty, null);
                    titleTranslate.X = 0.0;
                    titleTranslate.Y = 0.0;
                }
                if (artist != null)
                {
                    artist.BeginAnimation(UIElement.OpacityProperty, null);
                    artist.Opacity = 1.0;
                }
                if (artistTranslate != null)
                {
                    artistTranslate.BeginAnimation(TranslateTransform.XProperty, null);
                    artistTranslate.BeginAnimation(TranslateTransform.YProperty, null);
                    artistTranslate.X = 0.0;
                    artistTranslate.Y = 0.0;
                }
            }

            void AnimateLine(
                FrameworkElement? elem,
                TranslateTransform? translate,
                double fromX,
                double fromY,
                int durationMs,
                int delayMs,
                IEasingFunction ease)
            {
                var dur = TimeSpan.FromMilliseconds(durationMs);
                var begin = delayMs > 0 ? TimeSpan.FromMilliseconds(delayMs) : TimeSpan.Zero;

                if (elem != null)
                {
                    elem.BeginAnimation(UIElement.OpacityProperty, null);
                    elem.Opacity = 0.06;
                    var op = new DoubleAnimation(0.06, 1.0, dur)
                    {
                        BeginTime = begin,
                        EasingFunction = ease
                    };
                    Timeline.SetDesiredFrameRate(op, _morphFps);
                    elem.BeginAnimation(UIElement.OpacityProperty, op);
                }

                if (translate != null)
                {
                    translate.BeginAnimation(TranslateTransform.XProperty, null);
                    translate.BeginAnimation(TranslateTransform.YProperty, null);
                    translate.X = fromX;
                    translate.Y = fromY;

                    var ax = new DoubleAnimation(fromX, 0.0, dur)
                    {
                        BeginTime = begin,
                        EasingFunction = ease
                    };
                    var ay = new DoubleAnimation(fromY, 0.0, dur)
                    {
                        BeginTime = begin,
                        EasingFunction = ease
                    };
                    Timeline.SetDesiredFrameRate(ax, _morphFps);
                    Timeline.SetDesiredFrameRate(ay, _morphFps);
                    translate.BeginAnimation(TranslateTransform.XProperty, ax);
                    translate.BeginAnimation(TranslateTransform.YProperty, ay);
                }
            }

            double dir = direction < 0 ? -1.0 : 1.0;
            var ease = new QuarticEase { EasingMode = EasingMode.EaseOut };

            if (isExpanded)
            {
                SnapClean(
                    _targets.CompactAlbumArtHost,
                    _targets.CompactArtSwitchScale,
                    _targets.CompactArtSwitchTranslate,
                    _targets.CompactTrackTitleText,
                    _targets.CompactTitleSwitchTranslate,
                    _targets.CompactArtistText,
                    _targets.CompactArtistSwitchTranslate);

                var artDur = TimeSpan.FromMilliseconds(400);
                if (_targets.ExpandedAlbumArtInner != null)
                {
                    var artOp = new DoubleAnimation(0.20, 1.0, artDur) { EasingFunction = ease };
                    Timeline.SetDesiredFrameRate(artOp, _morphFps);
                    _targets.ExpandedAlbumArtInner.BeginAnimation(UIElement.OpacityProperty, artOp);
                }
                if (_targets.ExpandedArtSwitchScale != null)
                {
                    var sx = new DoubleAnimation(0.88, 1.0, artDur) { EasingFunction = ease };
                    var sy = new DoubleAnimation(0.88, 1.0, artDur) { EasingFunction = ease };
                    Timeline.SetDesiredFrameRate(sx, _morphFps);
                    Timeline.SetDesiredFrameRate(sy, _morphFps);
                    _targets.ExpandedArtSwitchScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                    _targets.ExpandedArtSwitchScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
                }
                if (_targets.ExpandedArtSwitchTranslate != null)
                {
                    var ax = new DoubleAnimation(dir * 12.0, 0.0, artDur) { EasingFunction = ease };
                    Timeline.SetDesiredFrameRate(ax, _morphFps);
                    _targets.ExpandedArtSwitchTranslate.BeginAnimation(TranslateTransform.XProperty, ax);
                }

                AnimateLine(_targets.ExpandedTrackTitleText, _targets.ExpandedTitleSwitchTranslate, dir * 16.0, 3.0, 380, 0, ease);
                AnimateLine(_targets.ExpandedArtistText, _targets.ExpandedArtistSwitchTranslate, dir * 14.0, 3.0, 380, 45, ease);
            }
            else
            {
                SnapClean(
                    _targets.ExpandedAlbumArtInner,
                    _targets.ExpandedArtSwitchScale,
                    _targets.ExpandedArtSwitchTranslate,
                    _targets.ExpandedTrackTitleText,
                    _targets.ExpandedTitleSwitchTranslate,
                    _targets.ExpandedArtistText,
                    _targets.ExpandedArtistSwitchTranslate);

                var artDur = TimeSpan.FromMilliseconds(370);
                if (_targets.CompactAlbumArtHost != null)
                {
                    var artOp = new DoubleAnimation(0.22, 1.0, artDur) { EasingFunction = ease };
                    Timeline.SetDesiredFrameRate(artOp, _morphFps);
                    _targets.CompactAlbumArtHost.BeginAnimation(UIElement.OpacityProperty, artOp);
                }
                if (_targets.CompactArtSwitchScale != null)
                {
                    var sx = new DoubleAnimation(0.84, 1.0, artDur) { EasingFunction = ease };
                    var sy = new DoubleAnimation(0.84, 1.0, artDur) { EasingFunction = ease };
                    Timeline.SetDesiredFrameRate(sx, _morphFps);
                    Timeline.SetDesiredFrameRate(sy, _morphFps);
                    _targets.CompactArtSwitchScale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                    _targets.CompactArtSwitchScale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
                }
                if (_targets.CompactArtSwitchTranslate != null)
                {
                    var ax = new DoubleAnimation(dir * 8.0, 0.0, artDur) { EasingFunction = ease };
                    Timeline.SetDesiredFrameRate(ax, _morphFps);
                    _targets.CompactArtSwitchTranslate.BeginAnimation(TranslateTransform.XProperty, ax);
                }

                AnimateLine(_targets.CompactTrackTitleText, _targets.CompactTitleSwitchTranslate, dir * 13.0, 2.5, 350, 0, ease);
                AnimateLine(_targets.CompactArtistText, _targets.CompactArtistSwitchTranslate, dir * 11.0, 2.5, 350, 40, ease);
            }
        }

        private static double CubicOut(double t)
        {
            double inv = 1.0 - Math.Clamp(t, 0.0, 1.0);
            return 1.0 - (inv * inv * inv);
        }

        private static double QuartOut(double t)
        {
            double inv = 1.0 - Math.Clamp(t, 0.0, 1.0);
            double inv2 = inv * inv;
            return 1.0 - (inv2 * inv2);
        }

        private static double Lerp(double a, double b, double t)
            => a + ((b - a) * t);

        private static double ResolveElementWidth(FrameworkElement? element, double fallback)
        {
            if (element == null) return fallback;
            if (!double.IsNaN(element.Width) && element.Width > 0.0) return element.Width;
            if (element.ActualWidth > 0.0) return element.ActualWidth;
            return fallback;
        }

        private static double ResolveElementHeight(FrameworkElement? element, double fallback)
        {
            if (element == null) return fallback;
            if (!double.IsNaN(element.Height) && element.Height > 0.0) return element.Height;
            if (element.ActualHeight > 0.0) return element.ActualHeight;
            return fallback;
        }

        private static SolidColorBrush CreateFrozenBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static DropShadowEffect CreateFrozenShadow(double blurRadius, double shadowDepth, double opacity)
        {
            var shadow = new DropShadowEffect
            {
                BlurRadius = blurRadius,
                ShadowDepth = shadowDepth,
                Opacity = opacity,
                Color = Colors.Black
            };
            shadow.Freeze();
            return shadow;
        }
    }
}
