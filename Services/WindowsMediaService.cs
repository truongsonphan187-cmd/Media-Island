using System;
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
        private readonly SemaphoreSlim _updateLock = new(1, 1);
        private readonly DispatcherTimer _timelineTimer;
        private bool _timelineUpdatesEnabled;
        private TimeSpan _timelineBasePosition = TimeSpan.Zero;
        private bool _disposed;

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
                Interval = TimeSpan.FromMilliseconds(500)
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
                    await UpdateCurrentSessionAsync(GetBestSession(_sessionManager));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] Initialization error: {ex.Message}");
            }
        }

        private static GlobalSystemMediaTransportControlsSession? GetBestSession(GlobalSystemMediaTransportControlsSessionManager? manager)
        {
            if (manager == null) return null;
            try
            {
                var current = manager.GetCurrentSession();
                if (current != null)
                {
                    var currentInfo = current.GetPlaybackInfo();
                    if (currentInfo != null && currentInfo.PlaybackStatus != GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed)
                    {
                        return current;
                    }
                }

                var sessions = manager.GetSessions();
                if (sessions != null && sessions.Count > 0)
                {
                    GlobalSystemMediaTransportControlsSession? firstOpenSession = null;
                    foreach (var s in sessions)
                    {
                        var info = s.GetPlaybackInfo();
                        if (info == null || info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed)
                            continue;

                        if (info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                            return s;

                        firstOpenSession ??= s;
                    }
                    return firstOpenSession ?? sessions[0];
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] GetBestSession error: {ex.Message}");
            }
            return null;
        }

        private async void OnCurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args)
        {
            if (_disposed) return;
            try
            {
                var session = GetBestSession(sender);
                await UpdateCurrentSessionAsync(session);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] CurrentSessionChanged error: {ex.Message}");
            }
        }

        private async void OnSessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args)
        {
            if (_disposed) return;
            try
            {
                var session = GetBestSession(sender);
                await UpdateCurrentSessionAsync(session);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] SessionsChanged error: {ex.Message}");
            }
        }

        private void SwitchSessionLocked(GlobalSystemMediaTransportControlsSession? newSession)
        {
            if (_currentSession != null)
            {
                _currentSession.PlaybackInfoChanged -= OnPlaybackInfoChanged;
                _currentSession.MediaPropertiesChanged -= OnMediaPropertiesChanged;
                _currentSession.TimelinePropertiesChanged -= OnTimelinePropertiesChanged;
            }

            _currentSession = newSession;

            if (_currentSession != null)
            {
                _currentSession.PlaybackInfoChanged += OnPlaybackInfoChanged;
                _currentSession.MediaPropertiesChanged += OnMediaPropertiesChanged;
                _currentSession.TimelinePropertiesChanged += OnTimelinePropertiesChanged;
            }
        }

        private async Task UpdateCurrentSessionAsync(GlobalSystemMediaTransportControlsSession? newSession)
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
                SwitchSessionLocked(newSession);
                await RefreshMediaLockedAsync(retryCount: 0, checkThumbnailStream: true);
            }
            finally
            {
                if (!_disposed)
                {
                    _updateLock.Release();
                }
            }
        }

        private async void OnPlaybackInfoChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args)
        {
            if (_disposed || sender != _currentSession) return;
            await RefreshMediaInternalAsync(checkThumbnailStream: false);
        }

        private async void OnMediaPropertiesChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args)
        {
            if (_disposed || sender != _currentSession) return;
            await RefreshMediaInternalAsync(checkThumbnailStream: true);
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
            => RefreshMediaInternalAsync(checkThumbnailStream: true);

        private async Task RefreshMediaInternalAsync(bool checkThumbnailStream)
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
                await RefreshMediaLockedAsync(retryCount: 0, checkThumbnailStream);
            }
            finally
            {
                if (!_disposed)
                {
                    _updateLock.Release();
                }
            }
        }

        private async Task RefreshMediaLockedAsync(int retryCount, bool checkThumbnailStream)
        {
            if (_disposed) return;

            if (_currentSession == null)
            {
                _timelineBasePosition = TimeSpan.Zero;
                _timelineTimer.Stop();
                ClearArtworkCache();
                CurrentMedia = new MediaPlaybackInfo { HasActiveSession = false };
                MediaChanged?.Invoke(this, CurrentMedia);
                return;
            }

            try
            {
                var session = _currentSession;
                var playbackInfo = session.GetPlaybackInfo();
                var mediaProps = await session.TryGetMediaPropertiesAsync();
                var timeline = session.GetTimelineProperties();

                // If session is closed, switch inline to an alternate open session without re-entering _updateLock
                if (playbackInfo == null || playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed)
                {
                    if (retryCount < MaxClosedSessionRetries && _sessionManager != null)
                    {
                        var altSession = GetBestSession(_sessionManager);
                        if (altSession != null && altSession != _currentSession)
                        {
                            SwitchSessionLocked(altSession);
                            await RefreshMediaLockedAsync(retryCount + 1, checkThumbnailStream: true);
                            return;
                        }
                    }

                    _timelineBasePosition = TimeSpan.Zero;
                    _timelineTimer.Stop();
                    ClearArtworkCache();
                    CurrentMedia = new MediaPlaybackInfo { HasActiveSession = false };
                    MediaChanged?.Invoke(this, CurrentMedia);
                    return;
                }

                var isPlaying = playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                var duration = timeline != null && timeline.EndTime > timeline.StartTime
                    ? timeline.EndTime - timeline.StartTime
                    : TimeSpan.Zero;
                var basePosition = timeline?.Position ?? TimeSpan.Zero;
                var lastUpdated = timeline != null && timeline.LastUpdatedTime != default
                    ? timeline.LastUpdatedTime
                    : DateTimeOffset.UtcNow;
                var playbackRate = playbackInfo.PlaybackRate ?? 1.0;

                _timelineBasePosition = basePosition;

                var info = new MediaPlaybackInfo
                {
                    HasActiveSession = true,
                    Title = mediaProps?.Title ?? string.Empty,
                    Artist = mediaProps?.Artist ?? string.Empty,
                    AlbumTitle = mediaProps?.AlbumTitle ?? string.Empty,
                    SourceAppId = session.SourceAppUserModelId ?? string.Empty,
                    IsPlaying = isPlaying,
                    PlaybackStatus = playbackInfo.PlaybackStatus,
                    Duration = duration,
                    TimelineLastUpdatedTime = lastUpdated,
                    PlaybackRate = playbackRate,
                    Position = isPlaying && duration > TimeSpan.Zero
                        ? ComputeExtrapolatedPosition(basePosition, lastUpdated, playbackRate, duration)
                        : ClampPosition(basePosition, duration)
                };

                await PopulateAlbumArtAndColorsAsync(info, mediaProps?.Thumbnail, checkThumbnailStream);

                CurrentMedia = info;
                UpdateTimelineTimerState();
                MediaChanged?.Invoke(this, CurrentMedia);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WindowsMediaService] RefreshMedia error: {ex.Message}");
            }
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

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _timelineTimer.Stop();
            _timelineTimer.Tick -= OnTimelineTimerTick;

            if (_currentSession != null)
            {
                _currentSession.PlaybackInfoChanged -= OnPlaybackInfoChanged;
                _currentSession.MediaPropertiesChanged -= OnMediaPropertiesChanged;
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
