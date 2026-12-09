using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;
using ImageSource = System.Windows.Media.ImageSource;
using DynamicIslandMedia.Helpers;
using DynamicIslandMedia.Models;
using DynamicIslandMedia.Services;

namespace DynamicIslandMedia.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly WindowsMediaService _mediaService;
        private readonly AppSettings _settings;
        private readonly PowerStateService _powerStateService;
        private readonly SystemVolumeService _volumeService;
        private readonly MediaSourceActivatorService _mediaSourceActivator = new();

        private readonly DispatcherTimer _collapseTimer;
        private readonly DispatcherTimer _noMediaGraceTimer;
        private readonly DispatcherTimer _settingsSaveTimer;
        private readonly DispatcherTimer _volumeHudTimer;
        private readonly DispatcherTimer _dateRefreshTimer;

        private MediaPlaybackInfo _currentMedia = new();
        private bool _isExpanded;
        private bool _isPinned;
        private bool _isVisible;
        private bool _isDormant;
        private bool _hasEverShownMedia;
        private bool _isMasterEnabled = true;
        private bool _isHiddenByFullscreen;
        private string _islandPosition = AppSettings.PositionBottom;
        private double _edgeDistance = AppSettings.DefaultEdgeDistance;
        private string _dormantWeekdayText = string.Empty;
        private string _dormantDateText = string.Empty;
        private string _dormantPromptHeadline = string.Empty;
        private string _dormantPromptSubtitle = string.Empty;

        private bool _isScrubbing;
        private double _scrubPreviewRatio;
        private bool _isDraggingWindow;
        private bool _pendingLeaveCollapse;
        private bool _hasPendingSettingsSave;

        private int _volumePercent;
        private bool _isMuted;
        private bool _isVolumeHudVisible;
        private bool _disposed;

        public event PropertyChangedEventHandler? PropertyChanged;
        public event Action? RequestResetPosition;
        public Func<bool>? IsCursorInsideIsland { get; set; }

        public MainViewModel(
            WindowsMediaService mediaService,
            AppSettings settings,
            PowerStateService powerStateService,
            SystemVolumeService volumeService)
        {
            _mediaService = mediaService;
            _settings = settings;
            _powerStateService = powerStateService;
            _volumeService = volumeService;

            _islandPosition = _settings.IslandPosition;
            _edgeDistance = _settings.EdgeDistance;
            _isMasterEnabled = _settings.IsMasterEnabled;
            _isPinned = _settings.IsPositionPinned;

            var initialVolume = _volumeService.GetMasterVolume();
            _volumePercent = initialVolume.VolumePercent;
            _isMuted = initialVolume.IsMuted;

            // 300ms grace delay on hover mode; 600ms on click mode so accidental edge exits don't snap-collapse
            _collapseTimer = new DispatcherTimer
            {
                Interval = GetCollapseDelay()
            };
            _collapseTimer.Tick += OnCollapseTimerTick;

            // 15-second grace period timer when active media stops
            _noMediaGraceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(15)
            };
            _noMediaGraceTimer.Tick += OnNoMediaGraceTimerTick;

            // 250ms debounce for EdgeDistance slider persistence
            _settingsSaveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };
            _settingsSaveTimer.Tick += OnSettingsSaveTimerTick;

            // 1.2s auto-hide timer for inline Volume HUD
            _volumeHudTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(1200)
            };
            _volumeHudTimer.Tick += OnVolumeHudTimerTick;

            // Low-overhead 30s clock check so Dormant monochrome date rolls over cleanly at midnight
            _dateRefreshTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(30)
            };
            _dateRefreshTimer.Tick += OnDateRefreshTimerTick;
            RefreshDormantDateStrings();

            _mediaService.MediaChanged += OnMediaChanged;
            _mediaService.TimelineUpdated += OnTimelineUpdated;
            _powerStateService.PowerStateChanged += OnPowerStateChanged;

            PlayPauseCommand = new RelayCommand(async () => await _mediaService.TogglePlayPauseAsync());
            NextCommand = new RelayCommand(async () => await _mediaService.SkipNextAsync());
            PreviousCommand = new RelayCommand(async () => await _mediaService.SkipPreviousAsync());
            ToggleExpandCommand = new RelayCommand(() => IsExpanded = !IsExpanded);
            TogglePinCommand = new RelayCommand(() => IsPinned = !IsPinned);
            CollapseCommand = new RelayCommand(() => IsExpanded = false);
            ExpandCommand = new RelayCommand(() => IsExpanded = true);
            ToggleVisibilityCommand = new RelayCommand(() => IsMasterEnabled = !IsMasterEnabled);
            LaunchYouTubeMusicCommand = new RelayCommand(LaunchYouTubeMusicApp);
            LaunchYouTubeEdgeCommand = new RelayCommand(LaunchYouTubeInEdge);

            UpdatePresenceVisibility();
            SyncTimelineUpdatesEnabled();
        }

        public ICommand PlayPauseCommand { get; }
        public ICommand NextCommand { get; }
        public ICommand PreviousCommand { get; }
        public ICommand ToggleExpandCommand { get; }
        public ICommand TogglePinCommand { get; }
        public ICommand CollapseCommand { get; }
        public ICommand ExpandCommand { get; }
        public ICommand ToggleVisibilityCommand { get; }
        public ICommand LaunchYouTubeMusicCommand { get; }
        public ICommand LaunchYouTubeEdgeCommand { get; }

        public AppSettings Settings => _settings;

        public MediaPlaybackInfo CurrentMedia
        {
            get => _currentMedia;
            private set
            {
                _currentMedia = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasMedia));
                OnPropertyChanged(nameof(IsPlaying));
                OnPropertyChanged(nameof(IsLiveStream));
                OnPropertyChanged(nameof(TrackTitle));
                OnPropertyChanged(nameof(ArtistName));
                OnPropertyChanged(nameof(AlbumTitle));
                OnPropertyChanged(nameof(AppName));
                OnPropertyChanged(nameof(AlbumArt));
                OnPropertyChanged(nameof(ProgressRatio));
                OnPropertyChanged(nameof(ProgressPercent));
                OnPropertyChanged(nameof(PositionString));
                OnPropertyChanged(nameof(DurationString));
                OnPropertyChanged(nameof(PrimaryColor));
                OnPropertyChanged(nameof(SecondaryColor));
            }
        }

        public Color PrimaryColor => CurrentMedia.PrimaryColor;
        public Color SecondaryColor => CurrentMedia.SecondaryColor;

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    CancelCollapseTimer();
                    SyncTimelineUpdatesEnabled();
                    if (_isExpanded)
                    {
                        if (_isDormant)
                        {
                            RefreshDormantDateStrings();
                        }
                        else if (!IsScrubbing)
                        {
                            OnPropertyChanged(nameof(ProgressRatio));
                            OnPropertyChanged(nameof(ProgressPercent));
                            OnPropertyChanged(nameof(PositionString));
                            OnPropertyChanged(nameof(DurationString));
                        }
                    }
                    OnPropertyChanged();
                }
            }
        }

        public bool IsPinned
        {
            get => _isPinned;
            set
            {
                if (_isPinned != value)
                {
                    _isPinned = value;
                    _settings.IsPositionPinned = value;
                    if (!value)
                    {
                        _settings.PinnedLeft = null;
                        _settings.PinnedTop = null;
                        _settings.PinnedExpandDirection = null;
                    }
                    _settings.Save();
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(PinButtonToolTip));
                }
            }
        }

        public string PinButtonToolTip => IsPinned ? "Position locked (Click to unlock moving)" : "Lock position on screen";

        public bool IsMasterEnabled
        {
            get => _isMasterEnabled;
            set
            {
                if (_isMasterEnabled != value)
                {
                    _isMasterEnabled = value;
                    _settings.IsMasterEnabled = value;
                    _settings.Save();
                    OnPropertyChanged();
                    UpdatePresenceVisibility();
                }
            }
        }

        public bool IsVisible
        {
            get => _isVisible;
            private set
            {
                if (_isVisible != value)
                {
                    _isVisible = value;
                    OnPropertyChanged();
                    SyncTimelineUpdatesEnabled();
                }
            }
        }

        public bool IsDormant
        {
            get => _isDormant;
            private set
            {
                if (_isDormant != value)
                {
                    _isDormant = value;
                    if (_isDormant)
                    {
                        RefreshDormantDateStrings();
                        _dateRefreshTimer.Start();
                    }
                    else
                    {
                        _dateRefreshTimer.Stop();
                    }
                    OnPropertyChanged();
                }
            }
        }

        public string DormantWeekdayText
        {
            get => _dormantWeekdayText;
            private set
            {
                if (_dormantWeekdayText != value)
                {
                    _dormantWeekdayText = value;
                    OnPropertyChanged();
                }
            }
        }

        public string DormantDateText
        {
            get => _dormantDateText;
            private set
            {
                if (_dormantDateText != value)
                {
                    _dormantDateText = value;
                    OnPropertyChanged();
                }
            }
        }

        public string DormantPromptHeadline
        {
            get => _dormantPromptHeadline;
            private set
            {
                if (_dormantPromptHeadline != value)
                {
                    _dormantPromptHeadline = value;
                    OnPropertyChanged();
                }
            }
        }

        public string DormantPromptSubtitle
        {
            get => _dormantPromptSubtitle;
            private set
            {
                if (_dormantPromptSubtitle != value)
                {
                    _dormantPromptSubtitle = value;
                    OnPropertyChanged();
                }
            }
        }

        public string IslandPosition
        {
            get => _islandPosition;
            set
            {
                var normalized = string.Equals(value, AppSettings.PositionTop, StringComparison.OrdinalIgnoreCase)
                    ? AppSettings.PositionTop
                    : AppSettings.PositionBottom;

                if (_islandPosition != normalized)
                {
                    _islandPosition = normalized;
                    _settings.IslandPosition = normalized;
                    _settings.Save();
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DistanceLabelText));
                    OnPropertyChanged(nameof(IsTopPosition));
                    OnPropertyChanged(nameof(IsBottomPosition));
                }
            }
        }

        public bool IsTopPosition
        {
            get => string.Equals(_islandPosition, AppSettings.PositionTop, StringComparison.OrdinalIgnoreCase);
            set
            {
                if (value) IslandPosition = AppSettings.PositionTop;
            }
        }

        public bool IsBottomPosition
        {
            get => !IsTopPosition;
            set
            {
                if (value) IslandPosition = AppSettings.PositionBottom;
            }
        }

        public string DistanceLabelText
        {
            get
            {
                if (IsTopPosition)
                {
                    return "Distance from Top Screen Edge:";
                }

                return AllowTaskbarOverlay
                    ? "Distance from Bottom Screen Edge:"
                    : "Distance above Taskbar:";
            }
        }

        public bool AllowTaskbarOverlay
        {
            get => _settings.AllowTaskbarOverlay;
            set
            {
                if (_settings.AllowTaskbarOverlay != value)
                {
                    _settings.AllowTaskbarOverlay = value;
                    _settings.Save();
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DistanceLabelText));
                }
            }
        }

        public double EdgeDistance
        {
            get => _edgeDistance;
            set
            {
                var clamped = Math.Clamp(value, 0.0, 80.0);
                if (Math.Abs(_edgeDistance - clamped) > 0.01)
                {
                    _edgeDistance = clamped;
                    _settings.EdgeDistance = clamped;
                    _hasPendingSettingsSave = true;
                    _settingsSaveTimer.Stop();
                    _settingsSaveTimer.Start();
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(BottomMargin));
                }
            }
        }

        public double BottomMargin
        {
            get => EdgeDistance;
            set => EdgeDistance = value;
        }

        public PerformanceMode PerformanceMode
        {
            get => _settings.PerformanceMode;
            set
            {
                if (_settings.PerformanceMode != value)
                {
                    _settings.PerformanceMode = value;
                    _settings.Save();
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsEcoMode));
                    OnPropertyChanged(nameof(IsBalancedMode));
                    OnPropertyChanged(nameof(IsHighMode));
                    OnPropertyChanged(nameof(EffectivePerformanceMode));
                    OnPropertyChanged(nameof(PerformanceModeDescription));
                }
            }
        }

        public bool IsEcoMode
        {
            get => PerformanceMode == PerformanceMode.Eco;
            set { if (value) PerformanceMode = PerformanceMode.Eco; }
        }

        public bool IsBalancedMode
        {
            get => PerformanceMode == PerformanceMode.Balanced;
            set { if (value) PerformanceMode = PerformanceMode.Balanced; }
        }

        public bool IsHighMode
        {
            get => PerformanceMode == PerformanceMode.High;
            set { if (value) PerformanceMode = PerformanceMode.High; }
        }

        public PerformanceMode EffectivePerformanceMode =>
            _powerStateService.ResolveEffectiveMode(_settings.PerformanceMode, _settings.AutoEcoOnBattery);

        public string PerformanceModeDescription
        {
            get
            {
                string baseDesc = PerformanceMode switch
                {
                    PerformanceMode.Eco => "Static ambient gradient, 18 FPS wave bars, shadows off.",
                    PerformanceMode.Balanced => "Fluid water at 24 FPS, 24 FPS wave bars, subtle artwork shadow.",
                    PerformanceMode.High => "120 FPS spring morph, 45 FPS fluid water, 40 FPS wave bars, full artwork shadow.",
                    _ => string.Empty
                };

                return EffectivePerformanceMode != PerformanceMode
                    ? $"{baseDesc} (Eco active on battery)"
                    : baseDesc;
            }
        }

        public bool AutoEcoOnBattery
        {
            get => _settings.AutoEcoOnBattery;
            set
            {
                if (_settings.AutoEcoOnBattery != value)
                {
                    _settings.AutoEcoOnBattery = value;
                    _settings.Save();
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(EffectivePerformanceMode));
                    OnPropertyChanged(nameof(PerformanceModeDescription));
                }
            }
        }

        public bool AutoExpandOnHover
        {
            get => _settings.AutoExpandOnHover;
            set
            {
                if (_settings.AutoExpandOnHover != value)
                {
                    _settings.AutoExpandOnHover = value;
                    _settings.Save();
                    _collapseTimer.Interval = GetCollapseDelay();
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ExpandOnClick));
                    OnPropertyChanged(nameof(ExpandModeDescription));
                }
            }
        }

        public bool ExpandOnClick
        {
            get => !AutoExpandOnHover;
            set
            {
                if (value)
                {
                    AutoExpandOnHover = false;
                }
            }
        }

        public string ExpandModeDescription =>
            AutoExpandOnHover
                ? "Automatically expands when hovering over the pill, and collapses on mouse leave."
                : "Stays compact on hover; click the pill to expand.";

        public bool StartWithWindows
        {
            get => _settings.StartWithWindows;
            set
            {
                if (_settings.StartWithWindows != value)
                {
                    _settings.StartWithWindows = value;
                    _settings.Save(syncStartupRegistry: true);
                    OnPropertyChanged();
                }
            }
        }

        public bool ShowDateWhenIdle
        {
            get => _settings.ShowDateWhenIdle;
            set
            {
                if (_settings.ShowDateWhenIdle != value)
                {
                    _settings.ShowDateWhenIdle = value;
                    _settings.Save();
                    OnPropertyChanged();
                    UpdatePresenceVisibility();
                }
            }
        }

        public bool IsOnBattery => _powerStateService.IsOnBattery;
        public string PowerSourceLabel => _powerStateService.PowerSourceLabel;

        public bool HasMedia => CurrentMedia.HasMedia;
        public bool IsPlaying => CurrentMedia.IsPlaying;
        public bool IsLiveStream => CurrentMedia.IsLiveStream;

        public string TrackTitle => string.IsNullOrWhiteSpace(CurrentMedia.Title) ? "No media playing" : CurrentMedia.Title;
        public string ArtistName => string.IsNullOrWhiteSpace(CurrentMedia.Artist) ? "Media Island" : CurrentMedia.Artist;
        public string AlbumTitle => CurrentMedia.AlbumTitle;
        public string AppName => CurrentMedia.FriendlyAppName;

        public ImageSource AlbumArt => CurrentMedia.AlbumArt ?? IconHelper.GetFallbackAlbumArt();

        public bool IsScrubbing
        {
            get => _isScrubbing;
            private set
            {
                if (_isScrubbing != value)
                {
                    _isScrubbing = value;
                    OnPropertyChanged();
                    ResumePendingCollapseIfIdle();
                }
            }
        }

        public bool IsDraggingWindow
        {
            get => _isDraggingWindow;
            set
            {
                if (_isDraggingWindow != value)
                {
                    _isDraggingWindow = value;
                    if (_isDraggingWindow)
                    {
                        _collapseTimer.Stop();
                    }
                    OnPropertyChanged();
                    ResumePendingCollapseIfIdle();
                }
            }
        }

        public int VolumePercent
        {
            get => _volumePercent;
            private set
            {
                if (_volumePercent != value)
                {
                    _volumePercent = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsMuted
        {
            get => _isMuted;
            private set
            {
                if (_isMuted != value)
                {
                    _isMuted = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsVolumeHudVisible
        {
            get => _isVolumeHudVisible;
            private set
            {
                if (_isVolumeHudVisible != value)
                {
                    _isVolumeHudVisible = value;
                    OnPropertyChanged();
                }
            }
        }

        public double ProgressRatio => IsScrubbing ? _scrubPreviewRatio : CurrentMedia.ProgressRatio;
        public double ProgressPercent => ProgressRatio * 100.0;

        public string PositionString
        {
            get
            {
                if (IsScrubbing && CurrentMedia.Duration > TimeSpan.Zero)
                {
                    var previewPos = TimeSpan.FromTicks((long)(CurrentMedia.Duration.Ticks * _scrubPreviewRatio));
                    return FormatTime(previewPos);
                }
                return FormatTime(CurrentMedia.Position);
            }
        }

        public string DurationString => IsLiveStream ? "LIVE" : FormatTime(CurrentMedia.Duration);

        /// <summary>
        /// Presence-based visibility logic with 15-second grace period into Dormant Monochrome Date:
        /// 1. When Master is OFF: Stays completely hidden. Cancels grace timer immediately.
        /// 2. When Master is ON &amp; active media exists: Colorful media pill immediately. Cancels grace timer &amp; wakes from dormant.
        /// 3. When Master is ON &amp; active media stops: Keeps colorful "No media playing" pill for 15 seconds,
        ///    then slowly drains into the monochrome Dormant Date pill instead of disappearing.
        /// 4. When Master is ON on startup with no media: Starts directly in the monochrome Dormant Date pill.
        /// </summary>
        public void UpdatePresenceVisibility()
        {
            if (!_isMasterEnabled)
            {
                _noMediaGraceTimer.Stop();
                if (IsExpanded) IsExpanded = false;
                IsDormant = false;
                IsVisible = false;
                return;
            }

            if (HasMedia)
            {
                _hasEverShownMedia = true;
                _noMediaGraceTimer.Stop();
                IsDormant = false;
                IsVisible = true;
            }
            else
            {
                if (IsVisible && !IsDormant && _hasEverShownMedia)
                {
                    if (!_noMediaGraceTimer.IsEnabled)
                    {
                        _noMediaGraceTimer.Start();
                    }
                }
                else
                {
                    _noMediaGraceTimer.Stop();
                    if (IsExpanded) IsExpanded = false;
                    if (_settings.ShowDateWhenIdle)
                    {
                        IsDormant = true;
                        IsVisible = true;
                    }
                    else
                    {
                        IsDormant = false;
                        IsVisible = false;
                    }
                }
            }
        }

        public void SetHiddenByFullscreen(bool hidden)
        {
            if (_isHiddenByFullscreen != hidden)
            {
                _isHiddenByFullscreen = hidden;
                SyncTimelineUpdatesEnabled();
            }
        }

        public void OnMouseEnterIsland()
        {
            _pendingLeaveCollapse = false;
            _collapseTimer.Stop();
            if (_settings.AutoExpandOnHover && !_isExpanded && HasMedia)
            {
                IsExpanded = true;
            }
        }

        public void OnMouseLeaveIsland()
        {
            if (!IsExpanded)
            {
                return;
            }

            if (IsScrubbing || IsDraggingWindow)
            {
                _pendingLeaveCollapse = true;
                _collapseTimer.Stop();
                return;
            }

            _pendingLeaveCollapse = false;
            _collapseTimer.Stop();
            _collapseTimer.Interval = GetCollapseDelay();
            _collapseTimer.Start();
        }

        private TimeSpan GetCollapseDelay() =>
            TimeSpan.FromMilliseconds(_settings.AutoExpandOnHover ? 300 : 600);

        public void CancelCollapseTimer()
        {
            _pendingLeaveCollapse = false;
            _collapseTimer.Stop();
        }

        public void AdjustVolumeByWheel(int wheelDelta)
        {
            if (wheelDelta == 0) return;

            float delta = (wheelDelta / 120.0f) * 0.02f;
            var (volumePercent, isMuted) = _volumeService.AdjustMasterVolume(delta);
            VolumePercent = volumePercent;
            IsMuted = isMuted;

            IsVolumeHudVisible = true;
            _volumeHudTimer.Stop();
            _volumeHudTimer.Start();
        }

        public void BeginSeekScrub()
        {
            if (IsLiveStream || CurrentMedia.Duration <= TimeSpan.Zero)
            {
                return;
            }

            _collapseTimer.Stop();
            _scrubPreviewRatio = CurrentMedia.ProgressRatio;
            IsScrubbing = true;
        }

        public void UpdateSeekPreview(double ratio)
        {
            if (!IsScrubbing)
            {
                return;
            }

            _scrubPreviewRatio = Math.Clamp(ratio, 0.0, 1.0);
            OnPropertyChanged(nameof(ProgressRatio));
            OnPropertyChanged(nameof(ProgressPercent));
            OnPropertyChanged(nameof(PositionString));
        }

        public async Task CommitSeekScrubAsync(double ratio)
        {
            double clamped = Math.Clamp(ratio, 0.0, 1.0);
            IsScrubbing = false;

            if (!IsLiveStream && CurrentMedia.Duration > TimeSpan.Zero)
            {
                var targetTicks = (long)(CurrentMedia.Duration.Ticks * clamped);
                await _mediaService.SeekAsync(new TimeSpan(targetTicks));
            }

            OnPropertyChanged(nameof(ProgressRatio));
            OnPropertyChanged(nameof(ProgressPercent));
            OnPropertyChanged(nameof(PositionString));
        }

        public async Task SeekToRatioAsync(double ratio)
        {
            if (!IsLiveStream && CurrentMedia.Duration > TimeSpan.Zero)
            {
                var targetTicks = (long)(CurrentMedia.Duration.Ticks * Math.Clamp(ratio, 0.0, 1.0));
                await _mediaService.SeekAsync(new TimeSpan(targetTicks));
            }
        }

        public void ResetPositionToDefault()
        {
            IsPinned = false;
            _settings.PinnedLeft = null;
            _settings.PinnedTop = null;
            _settings.PinnedExpandDirection = null;
            _settings.Save();
            RequestResetPosition?.Invoke();
        }

        public void ResetAllSettingsToDefault()
        {
            _settingsSaveTimer.Stop();
            _hasPendingSettingsSave = false;

            IslandPosition = AppSettings.PositionBottom;
            EdgeDistance = AppSettings.DefaultEdgeDistance;
            AllowTaskbarOverlay = false;
            _settingsSaveTimer.Stop();
            _hasPendingSettingsSave = false;

            PerformanceMode = PerformanceMode.Balanced;
            AutoEcoOnBattery = true;
            AutoExpandOnHover = true;
            ShowDateWhenIdle = true;
            _settings.AutoHideWhenIdle = false;
            StartWithWindows = false;

            IsPinned = false;
            _settings.PinnedLeft = null;
            _settings.PinnedTop = null;
            _settings.PinnedExpandDirection = null;

            _settings.Save(syncStartupRegistry: true);
            UpdatePresenceVisibility();
            RequestResetPosition?.Invoke();
        }

        public void FlushPendingSaves(bool syncStartupRegistry = false)
        {
            _settingsSaveTimer.Stop();
            if (_hasPendingSettingsSave || syncStartupRegistry)
            {
                _hasPendingSettingsSave = false;
                _settings.Save(syncStartupRegistry);
            }
        }

        private void SyncTimelineUpdatesEnabled()
        {
            bool shouldTick = IsVisible && !_isHiddenByFullscreen && IsExpanded;
            _mediaService.SetTimelineUpdatesEnabled(shouldTick);
        }

        private void ResumePendingCollapseIfIdle()
        {
            if (_pendingLeaveCollapse && !IsScrubbing && !IsDraggingWindow && IsExpanded)
            {
                _pendingLeaveCollapse = false;
                _collapseTimer.Stop();
                _collapseTimer.Start();
            }
        }

        private void OnCollapseTimerTick(object? sender, EventArgs e)
        {
            _collapseTimer.Stop();
            if (IsScrubbing || IsDraggingWindow)
            {
                _pendingLeaveCollapse = true;
                return;
            }
            if (IsCursorInsideIsland?.Invoke() == true)
            {
                return;
            }
            if (IsExpanded)
            {
                IsExpanded = false;
            }
        }

        private void OnNoMediaGraceTimerTick(object? sender, EventArgs e)
        {
            _noMediaGraceTimer.Stop();
            if (!HasMedia && _isMasterEnabled)
            {
                if (IsExpanded) IsExpanded = false;
                if (_settings.ShowDateWhenIdle)
                {
                    IsDormant = true;
                    IsVisible = true;
                }
                else
                {
                    IsDormant = false;
                    IsVisible = false;
                }
            }
        }

        private void OnDateRefreshTimerTick(object? sender, EventArgs e)
        {
            RefreshDormantDateStrings();
        }

        private void RefreshDormantDateStrings()
        {
            DateTime now = DateTime.Now;
            DormantWeekdayText = now.ToString("ddd", CultureInfo.InvariantCulture);
            DormantDateText = now.ToString("dd MMM", CultureInfo.InvariantCulture);

            int hour = now.Hour;
            if (hour >= 5 && hour < 11)
            {
                DormantPromptHeadline = "Morning in monochrome.";
                DormantPromptSubtitle = "Play something to wake the color.";
            }
            else if (hour >= 11 && hour < 14)
            {
                DormantPromptHeadline = "Noon without a soundtrack.";
                DormantPromptSubtitle = "Drop a track to break the quiet.";
            }
            else if (hour >= 14 && hour < 18)
            {
                DormantPromptHeadline = "Afternoon fade.";
                DormantPromptSubtitle = "A good track brings the tone back.";
            }
            else
            {
                DormantPromptHeadline = "Evening silence.";
                DormantPromptSubtitle = "Queue a track and light it up.";
            }
        }

        private void LaunchYouTubeMusicApp()
        {
            try
            {
                string shortcutPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Microsoft\Windows\Start Menu\Programs\ytm-rs\ytm-rs.lnk");

                if (File.Exists(shortcutPath))
                {
                    Process.Start(new ProcessStartInfo(shortcutPath) { UseShellExecute = true });
                }
                else
                {
                    LaunchUrlInEdge("https://music.youtube.com");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MainViewModel] LaunchYouTubeMusicApp failed: {ex.Message}");
            }

            IsExpanded = false;
        }

        private void LaunchYouTubeInEdge()
        {
            LaunchUrlInEdge("https://www.youtube.com");
            IsExpanded = false;
        }

        private static void LaunchUrlInEdge(string url)
        {
            try
            {
                // Passing the URL directly to msedge.exe opens a new tab inside the active Edge window
                Process.Start(new ProcessStartInfo("msedge.exe", url) { UseShellExecute = true });
            }
            catch
            {
                try
                {
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[MainViewModel] LaunchUrlInEdge fallback failed: {ex.Message}");
                }
            }
        }

        private void OnSettingsSaveTimerTick(object? sender, EventArgs e)
        {
            _settingsSaveTimer.Stop();
            if (_hasPendingSettingsSave)
            {
                _hasPendingSettingsSave = false;
                _settings.Save();
            }
        }

        private void OnVolumeHudTimerTick(object? sender, EventArgs e)
        {
            _volumeHudTimer.Stop();
            IsVolumeHudVisible = false;
        }

        public void ActivateMediaSource()
        {
            if (!HasMedia) return;
            _mediaSourceActivator.ActivateMediaSource(CurrentMedia);
        }

        private void OnMediaChanged(object? sender, MediaPlaybackInfo info)
        {
            _mediaSourceActivator.UpdateTrackHintAsync(info);
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                CurrentMedia = info;
                UpdatePresenceVisibility();
                SyncTimelineUpdatesEnabled();
            });
        }

        private void OnTimelineUpdated(object? sender, TimeSpan position)
        {
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                if (!IsScrubbing)
                {
                    OnPropertyChanged(nameof(ProgressRatio));
                    OnPropertyChanged(nameof(ProgressPercent));
                    OnPropertyChanged(nameof(PositionString));
                    OnPropertyChanged(nameof(DurationString));
                }
            });
        }

        private void OnPowerStateChanged(object? sender, bool isOnBattery)
        {
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                OnPropertyChanged(nameof(IsOnBattery));
                OnPropertyChanged(nameof(PowerSourceLabel));
                OnPropertyChanged(nameof(EffectivePerformanceMode));
                OnPropertyChanged(nameof(PerformanceModeDescription));
            });
        }

        private static string FormatTime(TimeSpan time)
        {
            if (time.TotalHours >= 1)
            {
                return $"{(int)time.TotalHours}:{time.Minutes:D2}:{time.Seconds:D2}";
            }
            return $"{time.Minutes:D2}:{time.Seconds:D2}";
        }

        public string FormatTimeForRatio(double ratio)
        {
            if (CurrentMedia.Duration <= TimeSpan.Zero)
            {
                return "00:00";
            }

            var target = TimeSpan.FromTicks((long)(CurrentMedia.Duration.Ticks * Math.Clamp(ratio, 0.0, 1.0)));
            return FormatTime(target);
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _collapseTimer.Stop();
            _noMediaGraceTimer.Stop();
            _settingsSaveTimer.Stop();
            _volumeHudTimer.Stop();
            _dateRefreshTimer.Stop();

            _collapseTimer.Tick -= OnCollapseTimerTick;
            _noMediaGraceTimer.Tick -= OnNoMediaGraceTimerTick;
            _settingsSaveTimer.Tick -= OnSettingsSaveTimerTick;
            _volumeHudTimer.Tick -= OnVolumeHudTimerTick;
            _dateRefreshTimer.Tick -= OnDateRefreshTimerTick;

            _mediaService.MediaChanged -= OnMediaChanged;
            _mediaService.TimelineUpdated -= OnTimelineUpdated;
            _powerStateService.PowerStateChanged -= OnPowerStateChanged;
        }
    }
}
