using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DynamicIslandMedia.Helpers;
using DynamicIslandMedia.Models;
using Windows.Media.Control;
using Color = System.Windows.Media.Color;

namespace DynamicIslandMedia.Services
{
    public class WindowsMediaService : IDisposable
    {
        private const int ThumbnailDecodePixelWidth = 160;
        private const int MaxClosedSessionRetries = 1;

        private GlobalSystemMediaTransportControlsSessionManager? _sessionManager;
        private GlobalSystemMediaTransportControlsSession? _currentSession;
        private readonly Dictionary<string, GlobalSystemMediaTransportControlsSession> _watchedSessions = new(StringComparer.OrdinalIgnoreCase);
        private readonly MediaSourceFilterService _sourceFilter = new();
        private readonly SemaphoreSlim _updateLock = new(1, 1);
        private readonly DispatcherTimer _timelineTimer;
        private bool _timelineUpdatesEnabled;
        private TimeSpan _timelineBasePosition = TimeSpan.Zero;
        private bool _musicOnlyFilterEnabled = true;
        private MediaPlaybackInfo? _activeBrowserMusicGuard;
        private CancellationTokenSource? _pendingBrowserFilterRetryCts;
        private bool _disposed;

        public bool MusicOnlyFilterEnabled => _musicOnlyFilterEnabled;

        public void SetMusicOnlyFilterEnabled(bool enabled)
        {
            if (_musicOnlyFilterEnabled == enabled) return;
            _musicOnlyFilterEnabled = enabled;
            _sourceFilter.ClearCache();
            if (!enabled)
            {
                _activeBrowserMusicGuard = null;
            }
            _ = EvaluateAndRefreshBestSessionAsync(checkThumbnailStream: true);
        }

        // Album art & color cache keyed by (TrackCacheKey, ThumbnailSize, ThumbnailHash)
        private string? _cachedTrackKey;
        private ulong _cachedThumbnailSize;
        private ulong _cachedThumbnailHash;
        private ImageSource? _cachedAlbumArt;
        private Color _cachedPrimaryColor;
        private Color _cachedSecondaryColor;

        public event EventHandler<MediaPlaybackInfo>? MediaChanged;
        public event EventHandler<TimeSpan>? TimelineUpdated;

        public MediaPlaybackInfo CurrentMedia { get; private set; } = new();

        public WindowsMediaService()
        {
            _timelineTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _timelineTimer.Tick += OnTimelineTimerTick;
        }

        public async Task InitializeAsync()
        {
            try
            {
                _sessionManager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                if (_sessionManager != null && !_disposed)
                {
                    _sessionManager.CurrentSessionChanged += OnCurrentSessionChanged;
                    _sessionManager.SessionsChanged += OnSessionsChanged;
                    await EvaluateAndRefreshBestSessionAsync(checkThumbnailStream: true);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] Initialization error: {ex.Message}");
            }
        }

        private void SyncWatchedSessionsLocked()
        {
            var manager = _sessionManager;
            var latestByAppId = new Dictionary<string, GlobalSystemMediaTransportControlsSession>(StringComparer.OrdinalIgnoreCase);

            if (manager != null)
            {
                try
                {
                    var sessions = manager.GetSessions();
                    if (sessions != null)
                    {
                        foreach (var s in sessions)
                        {
                            string appId = s.SourceAppUserModelId ?? string.Empty;
                            if (string.IsNullOrWhiteSpace(appId) ||
                                MediaSourceFilterService.IsIgnoredSystemOrChatApp(appId))
                            {
                                continue;
                            }
                            // Deduplicate by SourceAppUserModelId (WinRT GetSessions() creates fresh RCW proxies per call)
                            latestByAppId[appId] = s;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[WindowsMediaService] SyncWatchedSessions error: {ex.Message}");
                }
            }

            // Unhook sessions whose SourceAppUserModelId disappeared
            var removedKeys = new List<string>();
            foreach (var kv in _watchedSessions)
            {
                if (!latestByAppId.ContainsKey(kv.Key))
                {
                    kv.Value.PlaybackInfoChanged -= OnWatchedSessionPlaybackChanged;
                    kv.Value.MediaPropertiesChanged -= OnWatchedSessionMediaChanged;
                    removedKeys.Add(kv.Key);
                }
            }
            foreach (string key in removedKeys)
            {
                _watchedSessions.Remove(key);
            }

            // Hook newly appeared open sessions by stable SourceAppUserModelId (zero duplicate handlers!)
            foreach (var kv in latestByAppId)
            {
                if (!_watchedSessions.ContainsKey(kv.Key))
                {
                    kv.Value.PlaybackInfoChanged += OnWatchedSessionPlaybackChanged;
                    kv.Value.MediaPropertiesChanged += OnWatchedSessionMediaChanged;
                    _watchedSessions[kv.Key] = kv.Value;
                }
            }
        }

        private void SwitchTimelineSessionLocked(GlobalSystemMediaTransportControlsSession? newSession)
        {
            if (_currentSession == newSession) return;

            if (_currentSession != null)
            {
                _currentSession.TimelinePropertiesChanged -= OnTimelinePropertiesChanged;
            }

            _currentSession = newSession;

            if (_currentSession != null)
            {
                _currentSession.TimelinePropertiesChanged += OnTimelinePropertiesChanged;
            }
        }

        private async void OnCurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args)
        {
            if (_disposed) return;
            await EvaluateAndRefreshBestSessionAsync(checkThumbnailStream: true);
        }

        private async void OnSessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args)
        {
            if (_disposed) return;
            await EvaluateAndRefreshBestSessionAsync(checkThumbnailStream: true);
        }

        private async void OnWatchedSessionPlaybackChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args)
        {
            if (_disposed) return;
            await EvaluateAndRefreshBestSessionAsync(checkThumbnailStream: sender != _currentSession);
        }

        private async void OnWatchedSessionMediaChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args)
        {
            if (_disposed) return;
            await EvaluateAndRefreshBestSessionAsync(checkThumbnailStream: true);
        }

        private async void OnTimelinePropertiesChanged(GlobalSystemMediaTransportControlsSession sender, TimelinePropertiesChangedEventArgs args)
        {
            if (_disposed || sender != _currentSession) return;
            try
            {
                await _updateLock.WaitAsync();
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            try
            {
                if (_disposed || sender != _currentSession) return;
                SyncTimelineLocked();
            }
            finally
            {
                if (!_disposed)
                {
                    _updateLock.Release();
                }
            }
        }

        public Task RefreshMediaAsync()
            => EvaluateAndRefreshBestSessionAsync(checkThumbnailStream: true);

        private async Task EvaluateAndRefreshBestSessionAsync(bool checkThumbnailStream)
        {
            if (_disposed) return;
            try
            {
                await _updateLock.WaitAsync();
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            try
            {
                if (_disposed) return;
                await EvaluateAndRefreshBestSessionLockedAsync(checkThumbnailStream);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] EvaluateAndRefresh error: {ex.Message}");
            }
            finally
            {
                if (!_disposed)
                {
                    _updateLock.Release();
                }
            }
        }

        private sealed class EvaluatedSessionCandidate
        {
            public required GlobalSystemMediaTransportControlsSession Session { get; init; }
            public required MediaPlaybackInfo Info { get; init; }
            public Windows.Storage.Streams.IRandomAccessStreamReference? Thumbnail { get; init; }
            public TimeSpan BasePosition { get; init; }
            public bool IsCurrent { get; init; }
            public bool IsDedicatedMusic { get; init; }
            public bool IsBrowser { get; init; }
            public bool IsPlaying => Info.IsPlaying;
        }

        private bool IsActiveBrowserGuardStillValid(string browserAppId)
        {
            var guard = _activeBrowserMusicGuard;
            if (guard == null || !guard.IsPlaying) return false;
            if (!string.Equals(guard.SourceAppId, browserAppId, StringComparison.OrdinalIgnoreCase)) return false;

            if (guard.Duration >= TimeSpan.FromSeconds(15))
            {
                var est = ComputeExtrapolatedPosition(
                    guard.Position,
                    guard.TimelineLastUpdatedTime,
                    guard.PlaybackRate,
                    guard.Duration);
                return est < guard.Duration - TimeSpan.FromSeconds(1);
            }

            return (DateTimeOffset.UtcNow - guard.TimelineLastUpdatedTime) < TimeSpan.FromMinutes(10);
        }

        private async Task EvaluateAndRefreshBestSessionLockedAsync(bool checkThumbnailStream)
        {
            if (_disposed) return;

            SyncWatchedSessionsLocked();

            if (_sessionManager == null || _watchedSessions.Count == 0)
            {
                _activeBrowserMusicGuard = null;
                SwitchTimelineSessionLocked(null);
                EmitNoActiveSessionIfChanged();
                return;
            }

            string? winCurrentAppId = null;
            try { winCurrentAppId = _sessionManager.GetCurrentSession()?.SourceAppUserModelId; } catch { }

            string? currentActiveAppId = _currentSession?.SourceAppUserModelId;
            var allowedCandidates = new List<EvaluatedSessionCandidate>(_watchedSessions.Count);
            bool sawGuardedBrowserClipPlaying = false;
            bool sawRejectedPlayingBrowser = false;
            GlobalSystemMediaTransportControlsSession? guardedBrowserSession = null;

            foreach (var session in _watchedSessions.Values)
            {
                try
                {
                    var playbackInfo = session.GetPlaybackInfo();
                    if (playbackInfo == null ||
                        playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed)
                    {
                        continue;
                    }

                    string rawAppId = session.SourceAppUserModelId ?? string.Empty;
                    bool isDedicated = MediaSourceFilterService.IsDedicatedMusicApp(rawAppId);
                    bool isBrowser = MediaSourceFilterService.IsBrowserApp(rawAppId) ||
                                     MediaSourceFilterService.IsAutoGeneratedAppId(rawAppId);

                    var mediaProps = await session.TryGetMediaPropertiesAsync();
                    var timeline = session.GetTimelineProperties();

                    bool isPlaying = playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                    var duration = timeline != null && timeline.EndTime > timeline.StartTime
                        ? timeline.EndTime - timeline.StartTime
                        : TimeSpan.Zero;
                    var basePosition = timeline?.Position ?? TimeSpan.Zero;
                    var lastUpdated = timeline != null && timeline.LastUpdatedTime != default
                        ? timeline.LastUpdatedTime
                        : DateTimeOffset.UtcNow;
                    var playbackRate = playbackInfo.PlaybackRate ?? 1.0;

                    var info = new MediaPlaybackInfo
                    {
                        HasActiveSession = true,
                        Title = mediaProps?.Title ?? string.Empty,
                        Artist = mediaProps?.Artist ?? string.Empty,
                        AlbumTitle = mediaProps?.AlbumTitle ?? string.Empty,
                        SourceAppId = rawAppId,
                        IsPlaying = isPlaying,
                        PlaybackStatus = playbackInfo.PlaybackStatus,
                        Duration = duration,
                        TimelineLastUpdatedTime = lastUpdated,
                        PlaybackRate = playbackRate,
                        Position = isPlaying && duration > TimeSpan.Zero
                            ? ComputeExtrapolatedPosition(basePosition, lastUpdated, playbackRate, duration)
                            : ClampPosition(basePosition, duration)
                    };

                    bool hasGuard = isBrowser && IsActiveBrowserGuardStillValid(rawAppId);

                    // ZERO-FLASH PRE-UI FILTER (UIA runs on background MTA thread, never blocking WPF UI/hooks)
                    var (allowed, resolvedAppName) = await _sourceFilter.EvaluateTrackAsync(
                        rawAppId,
                        info.FriendlyAppName,
                        info.Title,
                        info.Artist,
                        info.AlbumTitle,
                        info.Duration,
                        info.IsPlaying,
                        _musicOnlyFilterEnabled,
                        hasGuard);

                    if (!string.IsNullOrWhiteSpace(resolvedAppName))
                    {
                        info.ResolvedAppName = resolvedAppName;
                    }

                    if (!allowed)
                    {
                        if (isBrowser && isPlaying && !string.IsNullOrWhiteSpace(info.Title))
                        {
                            sawRejectedPlayingBrowser = true;
                        }
                        // Only hold the browser music guard if a blocked social/web clip is actively playing
                        // in the same browser (NOT when the user closed/paused their music!)
                        if (hasGuard && isPlaying)
                        {
                            sawGuardedBrowserClipPlaying = true;
                            guardedBrowserSession = session;
                        }
                        continue;
                    }

                    bool isWinCurrent = !string.IsNullOrEmpty(winCurrentAppId) &&
                                        string.Equals(rawAppId, winCurrentAppId, StringComparison.OrdinalIgnoreCase);

                    allowedCandidates.Add(new EvaluatedSessionCandidate
                    {
                        Session = session,
                        Info = info,
                        Thumbnail = mediaProps?.Thumbnail,
                        BasePosition = basePosition,
                        IsCurrent = isWinCurrent,
                        IsDedicatedMusic = isDedicated,
                        IsBrowser = isBrowser
                    });
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[WindowsMediaService] Candidate evaluation error: {ex.Message}");
                }
            }

            if (allowedCandidates.Count == 0)
            {
                // If a playing browser session was rejected (e.g. tab title lagged 150ms behind SMTC),
                // schedule one lightweight retry after 1.35s (just past the 1.2s negative cache TTL)
                // so a real YouTube/Spotify track can never stay stuck in Dormant.
                if (_musicOnlyFilterEnabled && sawRejectedPlayingBrowser)
                {
                    ScheduleBrowserFilterRetry();
                }

                // If a real browser music track was actively playing and a Facebook/TikTok clip in another
                // tab temporarily hijacked the browser's SMTC metadata, keep the valid playing music card
                // running smoothly with ZERO drop or flash!
                if (_musicOnlyFilterEnabled && sawGuardedBrowserClipPlaying && _activeBrowserMusicGuard != null)
                {
                    SwitchTimelineSessionLocked(guardedBrowserSession);
                    return;
                }

                _activeBrowserMusicGuard = null;
                SwitchTimelineSessionLocked(null);
                EmitNoActiveSessionIfChanged();
                return;
            }

            CancelBrowserFilterRetry();

            EvaluatedSessionCandidate winner = SelectWinningCandidate(allowedCandidates, currentActiveAppId);
            SwitchTimelineSessionLocked(winner.Session);
            _timelineBasePosition = winner.BasePosition;

            await PopulateAlbumArtAndColorsAsync(winner.Info, winner.Thumbnail, checkThumbnailStream);

            // Update active browser music guard so scrolling past social reels won't drop playing music
            if (winner.IsBrowser && winner.Info.IsPlaying && winner.Info.HasMedia)
            {
                _activeBrowserMusicGuard = winner.Info;
            }
            else if (winner.IsDedicatedMusic || !winner.Info.IsPlaying)
            {
                if (!winner.IsBrowser || !winner.Info.IsPlaying)
                {
                    _activeBrowserMusicGuard = null;
                }
            }

            CurrentMedia = winner.Info;
            UpdateTimelineTimerState();
            MediaChanged?.Invoke(this, CurrentMedia);
        }

        private static EvaluatedSessionCandidate SelectWinningCandidate(
            List<EvaluatedSessionCandidate> candidates,
            string? currentActiveAppId)
        {
            // 1. Sticky playing dedicated music app (never let a browser video steal focus from playing ytm-rs/Spotify)
            if (!string.IsNullOrEmpty(currentActiveAppId))
            {
                var stickyMusic = candidates.Find(c =>
                    c.IsPlaying && c.IsDedicatedMusic &&
                    string.Equals(c.Info.SourceAppId, currentActiveAppId, StringComparison.OrdinalIgnoreCase));
                if (stickyMusic != null) return stickyMusic;
            }

            // 2. Any playing dedicated music app (prefer Windows current session)
            var playingDedicated = candidates.Find(c => c.IsPlaying && c.IsDedicatedMusic && c.IsCurrent)
                                ?? candidates.Find(c => c.IsPlaying && c.IsDedicatedMusic);
            if (playingDedicated != null) return playingDedicated;

            // 3. Sticky playing browser music session
            if (!string.IsNullOrEmpty(currentActiveAppId))
            {
                var stickyBrowser = candidates.Find(c =>
                    c.IsPlaying &&
                    string.Equals(c.Info.SourceAppId, currentActiveAppId, StringComparison.OrdinalIgnoreCase));
                if (stickyBrowser != null) return stickyBrowser;
            }

            // 4. Any playing allowed session (verified browser music tab)
            var playingAny = candidates.Find(c => c.IsPlaying && c.IsCurrent)
                          ?? candidates.Find(c => c.IsPlaying);
            if (playingAny != null) return playingAny;

            // 5. Nothing playing: prefer previously active dedicated music app if still open
            if (!string.IsNullOrEmpty(currentActiveAppId))
            {
                var stickyPausedMusic = candidates.Find(c =>
                    c.IsDedicatedMusic &&
                    string.Equals(c.Info.SourceAppId, currentActiveAppId, StringComparison.OrdinalIgnoreCase));
                if (stickyPausedMusic != null) return stickyPausedMusic;
            }

            // 6. Prefer Windows current session if allowed, else dedicated music app, else first allowed
            return candidates.Find(c => c.IsCurrent)
                ?? candidates.Find(c => c.IsDedicatedMusic)
                ?? candidates[0];
        }

        private void EmitNoActiveSessionIfChanged()
        {
            _timelineBasePosition = TimeSpan.Zero;
            _timelineTimer.Stop();

            if (!CurrentMedia.HasActiveSession && !CurrentMedia.HasMedia)
            {
                // Already cleanly idle/dormant — do NOT emit redundant events (0ms flash!)
                return;
            }

            ClearArtworkCache();
            CurrentMedia = new MediaPlaybackInfo { HasActiveSession = false };
            MediaChanged?.Invoke(this, CurrentMedia);
        }

        private async Task PopulateAlbumArtAndColorsAsync(
            MediaPlaybackInfo info,
            Windows.Storage.Streams.IRandomAccessStreamReference? thumbnailRef,
            bool checkThumbnailStream)
        {
            string trackKey = info.TrackCacheKey;
            bool hasTrackMetadata = !string.IsNullOrWhiteSpace(info.Title);
            bool hasThumbnail = thumbnailRef != null;

            // Only skip opening the WinRT thumbnail stream on pure PlaybackInfo updates (e.g. Play/Pause)
            // for the same track. MediaPropertiesChanged MUST inspect the actual thumbnail bytes because
            // browsers (Edge/Chrome YouTube) often emit the new title first while still holding the previous
            // video's thumbnail, then fire a second MediaPropertiesChanged once the new cover finishes loading.
            if (!checkThumbnailStream &&
                hasTrackMetadata &&
                _cachedTrackKey == trackKey &&
                _cachedAlbumArt != null &&
                ((hasThumbnail && _cachedThumbnailSize > 0) || (!hasThumbnail && _cachedThumbnailSize == 0)))
            {
                info.AlbumArt = _cachedAlbumArt;
                info.PrimaryColor = _cachedPrimaryColor;
                info.SecondaryColor = _cachedSecondaryColor;
                return;
            }

            ulong thumbnailSize = 0;
            ulong thumbnailHash = 0;

            if (thumbnailRef != null)
            {
                try
                {
                    using var stream = await thumbnailRef.OpenReadAsync();
                    if (stream != null && stream.Size > 0)
                    {
                        thumbnailSize = stream.Size;

                        using var netStream = stream.AsStreamForRead();
                        using var memoryStream = new MemoryStream((int)Math.Min(thumbnailSize, 512 * 1024));
                        await netStream.CopyToAsync(memoryStream);
                        byte[] rawBytes = memoryStream.GetBuffer();
                        int byteLength = (int)memoryStream.Length;
                        thumbnailHash = ComputeFnv1aHash64(rawBytes, byteLength);

                        if (hasTrackMetadata &&
                            _cachedTrackKey == trackKey &&
                            _cachedThumbnailSize == thumbnailSize &&
                            _cachedThumbnailHash == thumbnailHash &&
                            _cachedAlbumArt != null)
                        {
                            info.AlbumArt = _cachedAlbumArt;
                            info.PrimaryColor = _cachedPrimaryColor;
                            info.SecondaryColor = _cachedSecondaryColor;
                            return;
                        }

                        memoryStream.Position = 0;

                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.DecodePixelWidth = ThumbnailDecodePixelWidth;
                        bitmap.StreamSource = memoryStream;
                        bitmap.EndInit();
                        bitmap.Freeze();
                        info.AlbumArt = bitmap;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[WindowsMediaService] Thumbnail load error: {ex.Message}");
                }
            }

            if (info.AlbumArt == null)
            {
                info.AlbumArt = IconHelper.GetFallbackAlbumArt();
                info.PrimaryColor = AlbumColorExtractor.FallbackColor1;
                info.SecondaryColor = AlbumColorExtractor.FallbackColor2;
            }
            else
            {
                var (c1, c2) = AlbumColorExtractor.ExtractColors(info.AlbumArt);
                info.PrimaryColor = c1;
                info.SecondaryColor = c2;
            }

            if (hasTrackMetadata)
            {
                _cachedTrackKey = trackKey;
                _cachedThumbnailSize = thumbnailSize;
                _cachedThumbnailHash = thumbnailHash;
                _cachedAlbumArt = info.AlbumArt;
                _cachedPrimaryColor = info.PrimaryColor;
                _cachedSecondaryColor = info.SecondaryColor;
            }
        }

        private void ClearArtworkCache()
        {
            _cachedTrackKey = null;
            _cachedThumbnailSize = 0;
            _cachedThumbnailHash = 0;
            _cachedAlbumArt = null;
        }

        private static ulong ComputeFnv1aHash64(byte[] buffer, int length)
        {
            const ulong offsetBasis = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offsetBasis;
            for (int i = 0; i < length; i++)
            {
                hash ^= buffer[i];
                hash *= prime;
            }
            return hash;
        }

        private void SyncTimelineLocked()
        {
            if (_currentSession == null) return;

            try
            {
                var timeline = _currentSession.GetTimelineProperties();
                if (timeline != null)
                {
                    _timelineBasePosition = timeline.Position;
                    if (timeline.EndTime > timeline.StartTime)
                    {
                        CurrentMedia.Duration = timeline.EndTime - timeline.StartTime;
                    }
                    else
                    {
                        CurrentMedia.Duration = TimeSpan.Zero;
                    }

                    CurrentMedia.TimelineLastUpdatedTime = timeline.LastUpdatedTime != default
                        ? timeline.LastUpdatedTime
                        : DateTimeOffset.UtcNow;

                    CurrentMedia.Position = CurrentMedia.IsPlaying && !CurrentMedia.IsLiveStream
                        ? ComputeExtrapolatedPosition(
                            _timelineBasePosition,
                            CurrentMedia.TimelineLastUpdatedTime,
                            CurrentMedia.PlaybackRate,
                            CurrentMedia.Duration)
                        : ClampPosition(_timelineBasePosition, CurrentMedia.Duration);

                    UpdateTimelineTimerState();
                    TimelineUpdated?.Invoke(this, CurrentMedia.Position);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] SyncTimeline error: {ex.Message}");
            }
        }

        public void SetTimelineUpdatesEnabled(bool enabled)
        {
            _timelineUpdatesEnabled = enabled;
            UpdateTimelineTimerState();

            if (enabled && !_disposed && CurrentMedia.HasActiveSession && !CurrentMedia.IsLiveStream)
            {
                if (CurrentMedia.IsPlaying)
                {
                    CurrentMedia.Position = ComputeExtrapolatedPosition(
                        _timelineBasePosition,
                        CurrentMedia.TimelineLastUpdatedTime,
                        CurrentMedia.PlaybackRate,
                        CurrentMedia.Duration);
                }

                TimelineUpdated?.Invoke(this, CurrentMedia.Position);
            }
        }

        private void UpdateTimelineTimerState()
        {
            bool shouldRun = _timelineUpdatesEnabled
                && !_disposed
                && CurrentMedia.HasActiveSession
                && CurrentMedia.IsPlaying
                && !CurrentMedia.IsLiveStream;

            if (shouldRun)
            {
                if (!_timelineTimer.IsEnabled)
                    _timelineTimer.Start();
            }
            else
            {
                if (_timelineTimer.IsEnabled)
                    _timelineTimer.Stop();
            }
        }

        private void OnTimelineTimerTick(object? sender, EventArgs e)
        {
            if (!_timelineUpdatesEnabled || !CurrentMedia.IsPlaying || CurrentMedia.IsLiveStream)
            {
                UpdateTimelineTimerState();
                return;
            }

            var newPos = ComputeExtrapolatedPosition(
                _timelineBasePosition,
                CurrentMedia.TimelineLastUpdatedTime,
                CurrentMedia.PlaybackRate,
                CurrentMedia.Duration);

            CurrentMedia.Position = newPos;
            TimelineUpdated?.Invoke(this, newPos);
        }

        private static TimeSpan ComputeExtrapolatedPosition(
            TimeSpan basePosition,
            DateTimeOffset lastUpdated,
            double playbackRate,
            TimeSpan duration)
        {
            var elapsed = DateTimeOffset.UtcNow - lastUpdated;
            if (elapsed < TimeSpan.Zero)
            {
                elapsed = TimeSpan.Zero;
            }

            double rate = playbackRate > 0 ? playbackRate : 1.0;
            var extrapolated = basePosition + TimeSpan.FromTicks((long)(elapsed.Ticks * rate));
            return ClampPosition(extrapolated, duration);
        }

        private static TimeSpan ClampPosition(TimeSpan position, TimeSpan duration)
        {
            if (position < TimeSpan.Zero)
                return TimeSpan.Zero;
            if (duration > TimeSpan.Zero && position > duration)
                return duration;
            return position;
        }

        public async Task TogglePlayPauseAsync()
        {
            var session = _currentSession;
            if (session == null || _disposed) return;
            try
            {
                var info = session.GetPlaybackInfo();
                if (info?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                {
                    await session.TryPauseAsync();
                }
                else
                {
                    await session.TryPlayAsync();
                }
                await RefreshMediaAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] TogglePlayPause error: {ex.Message}");
            }
        }

        public async Task SkipNextAsync()
        {
            var session = _currentSession;
            if (session == null || _disposed) return;
            try
            {
                await session.TrySkipNextAsync();
                await Task.Delay(200);
                await RefreshMediaAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] SkipNext error: {ex.Message}");
            }
        }

        public async Task SkipPreviousAsync()
        {
            var session = _currentSession;
            if (session == null || _disposed) return;
            try
            {
                await session.TrySkipPreviousAsync();
                await Task.Delay(200);
                await RefreshMediaAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] SkipPrevious error: {ex.Message}");
            }
        }

        public async Task SeekAsync(TimeSpan position)
        {
            var session = _currentSession;
            if (session == null || _disposed || CurrentMedia.IsLiveStream) return;

            var clamped = ClampPosition(position, CurrentMedia.Duration);
            try
            {
                await session.TryChangePlaybackPositionAsync(clamped.Ticks);
                _timelineBasePosition = clamped;
                CurrentMedia.Position = clamped;
                CurrentMedia.TimelineLastUpdatedTime = DateTimeOffset.UtcNow;
                TimelineUpdated?.Invoke(this, clamped);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] Seek error: {ex.Message}");
            }
        }

        private void ScheduleBrowserFilterRetry()
        {
            if (_disposed || _pendingBrowserFilterRetryCts != null) return;

            var cts = new CancellationTokenSource();
            _pendingBrowserFilterRetryCts = cts;
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(1350, cts.Token).ConfigureAwait(false);
                    if (!cts.IsCancellationRequested && !_disposed)
                    {
                        _pendingBrowserFilterRetryCts = null;
                        await EvaluateAndRefreshBestSessionAsync(checkThumbnailStream: true).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Cancelled because a valid track appeared or service disposed
                }
                catch
                {
                    // Ignore transient retry errors
                }
                finally
                {
                    if (ReferenceEquals(_pendingBrowserFilterRetryCts, cts))
                    {
                        _pendingBrowserFilterRetryCts = null;
                    }
                    cts.Dispose();
                }
            });
        }

        private void CancelBrowserFilterRetry()
        {
            var cts = Interlocked.Exchange(ref _pendingBrowserFilterRetryCts, null);
            if (cts != null)
            {
                try { cts.Cancel(); } catch { }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            CancelBrowserFilterRetry();

            _timelineTimer.Stop();
            _timelineTimer.Tick -= OnTimelineTimerTick;

            foreach (var s in _watchedSessions.Values)
            {
                s.PlaybackInfoChanged -= OnWatchedSessionPlaybackChanged;
                s.MediaPropertiesChanged -= OnWatchedSessionMediaChanged;
            }
            _watchedSessions.Clear();

            if (_currentSession != null)
            {
                _currentSession.TimelinePropertiesChanged -= OnTimelinePropertiesChanged;
                _currentSession = null;
            }

            if (_sessionManager != null)
            {
                _sessionManager.CurrentSessionChanged -= OnCurrentSessionChanged;
                _sessionManager.SessionsChanged -= OnSessionsChanged;
                _sessionManager = null;
            }

            _cachedAlbumArt = null;
            _updateLock.Dispose();
        }
    }
}
