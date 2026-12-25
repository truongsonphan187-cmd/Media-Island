using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using DynamicIslandMedia.Models;

namespace DynamicIslandMedia.Services
{
    /// <summary>
    /// Focuses the active desktop/UWP music app OR switches a browser straight to the exact
    /// playing tab (supporting both classic horizontal tabs and vertical sidebar tabs without
    /// crawling the web page DOM).
    /// </summary>
    public sealed class MediaSourceActivatorService
    {
        private readonly object _hintLock = new();
        private BrowserTabHint? _cachedTabHint;
        private string? _cachedTrackKey;
        private int _inspectGeneration;

        private sealed class BrowserTabHint
        {
            public IntPtr Hwnd { get; init; }
            public int? TabIndex { get; init; }
            public string TabTitle { get; init; } = string.Empty;
        }

        private static readonly HashSet<string> KnownBrowserExes = new(StringComparer.OrdinalIgnoreCase)
        {
            "chrome.exe",
            "msedge.exe",
            "browser.exe",
            "coccoc.exe",
            "brave.exe",
            "opera.exe",
            "vivaldi.exe",
            "firefox.exe",
            "zen.exe",
            "arc.exe",
            "floorp.exe",
            "waterfox.exe"
        };

        /// <summary>
        /// Asynchronously inspects open browser tabs when a browser media track starts playing
        /// so we remember the exact (hwnd, tabIndex, tabTitle) even if the site rewrites its tab
        /// title on pause (e.g., Spotify Web -> "Spotify – Web Player").
        /// </summary>
        public void UpdateTrackHintAsync(MediaPlaybackInfo media)
        {
            if (media == null || !media.HasMedia)
            {
                lock (_hintLock)
                {
                    _cachedTabHint = null;
                    _cachedTrackKey = null;
                }
                return;
            }

            string[] browserExes = ExpectedBrowserExes(media.SourceAppId, media.FriendlyAppName);
            if (browserExes.Length == 0)
            {
                lock (_hintLock)
                {
                    _cachedTabHint = null;
                    _cachedTrackKey = media.TrackCacheKey;
                }
                return;
            }

            string trackKey = media.TrackCacheKey;
            lock (_hintLock)
            {
                if (_cachedTrackKey == trackKey && _cachedTabHint != null)
                {
                    return;
                }
            }

            int gen = Interlocked.Increment(ref _inspectGeneration);
            string rawAppId = media.SourceAppId;
            string appName = media.FriendlyAppName;
            string title = media.Title;
            string artist = media.Artist;
            string album = media.AlbumTitle;
            bool isPlaying = media.IsPlaying;

            Task.Run(() =>
            {
                try
                {
                    BrowserTabHint? hint = InspectBrowserMediaTab(
                        rawAppId, appName, title, artist, album, isPlaying);

                    if (gen != Volatile.Read(ref _inspectGeneration)) return;

                    lock (_hintLock)
                    {
                        _cachedTrackKey = trackKey;
                        _cachedTabHint = hint;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[MediaSourceActivator] Hint inspection error: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Jumps to the exact playing browser tab or focuses the playing desktop/UWP music app
        /// on a background thread so the overlay UI stays completely responsive.
        /// </summary>
        public void ActivateMediaSource(MediaPlaybackInfo media)
        {
            if (media == null || !media.HasMedia) return;

            BrowserTabHint? tabHint;
            lock (_hintLock)
            {
                tabHint = _cachedTrackKey == media.TrackCacheKey ? _cachedTabHint : null;
            }

            string rawAppId = media.SourceAppId ?? string.Empty;
            string appName = media.FriendlyAppName ?? string.Empty;
            string title = media.Title ?? string.Empty;
            string artist = media.Artist ?? string.Empty;
            string album = media.AlbumTitle ?? string.Empty;
            bool isPlaying = media.IsPlaying;

            var thread = new Thread(() =>
            {
                try
                {
                    ActivateMediaTargetCore(rawAppId, appName, title, artist, album, isPlaying, tabHint);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[MediaSourceActivator] Activate error: {ex.Message}");
                }
            })
            {
                IsBackground = true,
                Name = "MediaSourceActivate"
            };
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        private static void ActivateMediaTargetCore(
            string rawAppId,
            string appName,
            string title,
            string artist,
            string album,
            bool isPlaying,
            BrowserTabHint? tabHint)
        {
            string fullTitle = title.Trim();
            string titleLower = fullTitle.ToLowerInvariant();
            string cleanTitleLower = ExtractCleanTitle(fullTitle);
            string fullArtistLower = artist.Trim().ToLowerInvariant();
            string artistLower = ExtractPrimaryArtist(artist);
            string albumLower = album.Trim().ToLowerInvariant();
            string hintTitleLower = tabHint?.TabTitle.Trim().ToLowerInvariant() ?? string.Empty;
            IntPtr hintHwnd = tabHint?.Hwnd ?? IntPtr.Zero;
            int? hintIndex = tabHint?.TabIndex;
            string appLower = appName.Trim().ToLowerInvariant();
            string rawIdLower = rawAppId.Trim().ToLowerInvariant();
            string[] browserExes = ExpectedBrowserExes(rawAppId, appName);

            // 1. Browser source: switch straight to the exact tab via UIA (horizontal OR vertical tabs)
            if (browserExes.Length > 0)
            {
                List<IntPtr> wins = CollectBrowserWindows();

                wins.Sort((a, b) =>
                {
                    int pa = GetWindowPriority(a, hintHwnd, browserExes);
                    int pb = GetWindowPriority(b, hintHwnd, browserExes);
                    return pa.CompareTo(pb);
                });

                IntPtr bestHwnd = IntPtr.Zero;
                AutomationElement? bestTab = null;
                int bestScore = int.MinValue;

                foreach (IntPtr hwnd in wins)
                {
                    int exeBonus = WindowMatchesAnyExe(hwnd, browserExes) ? 25 : 0;
                    List<AutomationElement>? tabs = FindBrowserTabItems(hwnd);
                    if (tabs == null) continue;

                    for (int i = 0; i < tabs.Count; i++)
                    {
                        string? tabName = SafeGetElementName(tabs[i]);
                        if (string.IsNullOrEmpty(tabName)) continue;

                        bool sameWinIdx = hintHwnd != IntPtr.Zero && hwnd == hintHwnd && hintIndex == i;
                        int score = ScoreMediaTabName(
                            tabName.ToLowerInvariant(),
                            titleLower,
                            cleanTitleLower,
                            artistLower,
                            fullArtistLower,
                            albumLower,
                            isPlaying,
                            hintTitleLower,
                            sameWinIdx) + exeBonus;

                        if (score >= 45 && score > bestScore)
                        {
                            bestScore = score;
                            bestHwnd = hwnd;
                            bestTab = tabs[i];
                        }
                    }
                }

                if (bestHwnd != IntPtr.Zero && bestTab != null)
                {
                    bool wasMinimized = IsIconic(bestHwnd);
                    BringWindowToFront(bestHwnd);
                    if (wasMinimized)
                    {
                        Thread.Sleep(70);
                    }
                    ActivateUiaTab(bestTab);
                    return;
                }

                // Fallback for browser PWA windows (e.g., YouTube Music / Spotify installed as Edge/Chrome App)
                // or minimized browser whose UIA tab strip populates after restore
                IntPtr bestWin = IntPtr.Zero;
                int bestWinScore = 0;
                foreach (IntPtr hwnd in wins)
                {
                    string wtitle = GetWindowTitle(hwnd).ToLowerInvariant();
                    int sc = 0;
                    if (hintHwnd != IntPtr.Zero && hwnd == hintHwnd)
                    {
                        sc = 80;
                    }
                    else if (WindowMatchesAnyExe(hwnd, browserExes))
                    {
                        sc = 40;
                    }

                    sc += ScoreMediaTabName(
                        wtitle,
                        titleLower,
                        cleanTitleLower,
                        artistLower,
                        fullArtistLower,
                        albumLower,
                        isPlaying,
                        hintTitleLower,
                        sameWindowAndIndex: false);

                    if (sc > bestWinScore)
                    {
                        bestWinScore = sc;
                        bestWin = hwnd;
                    }
                }

                if (bestWin != IntPtr.Zero)
                {
                    bool wasMinimized = IsIconic(bestWin);
                    BringWindowToFront(bestWin);
                    if (wasMinimized)
                    {
                        Thread.Sleep(95);
                        List<AutomationElement>? tabs = FindBrowserTabItems(bestWin);
                        if (tabs != null)
                        {
                            AutomationElement? postRestoreTab = null;
                            int postRestoreScore = int.MinValue;
                            for (int i = 0; i < tabs.Count; i++)
                            {
                                string? tabName = SafeGetElementName(tabs[i]);
                                if (string.IsNullOrEmpty(tabName)) continue;

                                bool sameWinIdx = hintHwnd != IntPtr.Zero && bestWin == hintHwnd && hintIndex == i;
                                int sc = ScoreMediaTabName(
                                    tabName.ToLowerInvariant(),
                                    titleLower,
                                    cleanTitleLower,
                                    artistLower,
                                    fullArtistLower,
                                    albumLower,
                                    isPlaying,
                                    hintTitleLower,
                                    sameWinIdx);

                                if (sc >= 20 && sc > postRestoreScore)
                                {
                                    postRestoreScore = sc;
                                    postRestoreTab = tabs[i];
                                }
                            }

                            if (postRestoreTab != null)
                            {
                                ActivateUiaTab(postRestoreTab);
                            }
                        }
                    }
                    return;
                }
            }

            // 2. Desktop / UWP / Electron / Native app (ytm-rs, Spotify, Apple Music, VLC, foobar2000, etc.)
            uint ownPid = (uint)Environment.ProcessId;
            IntPtr bestDesktopHwnd = IntPtr.Zero;
            int bestDesktopScore = int.MinValue;

            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;

                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid == 0 || pid == ownPid) return true;

                string rawTitle = GetWindowTitle(hwnd);
                if (string.IsNullOrWhiteSpace(rawTitle) || rawTitle.Length > 300) return true;

                string wtitle = rawTitle.ToLowerInvariant();
                string exe = GetWindowExeName(hwnd) ?? string.Empty;
                string exeStem = exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    ? exe[..^4]
                    : exe;

                int score = 0;
                if (!string.IsNullOrEmpty(exeStem)
                    && !exe.Equals("applicationframehost.exe", StringComparison.OrdinalIgnoreCase)
                    && (rawIdLower.Contains(exeStem, StringComparison.Ordinal)
                        || (appLower == "apple music" && exeStem.Contains("applemusic", StringComparison.Ordinal))
                        || (appLower == "spotify" && exeStem == "spotify")
                        || (rawIdLower.Contains("ytm", StringComparison.Ordinal) && exeStem.Contains("ytm", StringComparison.Ordinal))))
                {
                    score += 150;
                }

                if (exe.Equals("applicationframehost.exe", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrEmpty(appLower)
                    && wtitle.Contains(appLower, StringComparison.Ordinal))
                {
                    score += 140;
                }

                if (titleLower.Length >= 3 && wtitle.Contains(titleLower, StringComparison.Ordinal))
                {
                    score += 100;
                }
                else if (cleanTitleLower.Length >= 3 && wtitle.Contains(cleanTitleLower, StringComparison.Ordinal))
                {
                    score += 80;
                }

                if (appLower.Length >= 3 && wtitle.Contains(appLower, StringComparison.Ordinal))
                {
                    score += 65;
                }

                if (score >= 65 && score > bestDesktopScore)
                {
                    bestDesktopScore = score;
                    bestDesktopHwnd = hwnd;
                }

                return true;
            }, IntPtr.Zero);

            if (bestDesktopHwnd != IntPtr.Zero)
            {
                BringWindowToFront(bestDesktopHwnd);
            }
        }

        /// <summary>
        /// Fast, zero-DOM-crawl lookup of the browser tab title currently matching an SMTC track
        /// (used by MediaSourceFilterService before emitting MediaChanged to verify whitelisted
        /// music sites vs Facebook/TikTok/Instagram/random web clips).
        /// Returns null when the browser window is minimized or has no UIA tab strip (e.g. PWA).
        /// </summary>
        public static string? FindMatchingBrowserTabTitle(
            string rawAppId,
            string appName,
            string title,
            string artist,
            string album,
            bool isPlaying)
            => FindMatchingBrowserTab(rawAppId, appName, title, artist, album, isPlaying)?.TabTitle;

        public static (string TabTitle, string BrowserFriendlyName)? FindMatchingBrowserTab(
            string rawAppId,
            string appName,
            string title,
            string artist,
            string album,
            bool isPlaying)
        {
            try
            {
                string[] browserExes = ExpectedBrowserExes(rawAppId, appName);
                if (browserExes.Length == 0) return null;

                List<IntPtr> wins = CollectBrowserWindows();
                if (wins.Count == 0) return null;

                var targetWins = new List<IntPtr>(wins.Count);
                foreach (IntPtr h in wins)
                {
                    if (WindowMatchesAnyExe(h, browserExes))
                    {
                        targetWins.Add(h);
                    }
                }
                if (targetWins.Count == 0) return null;

                string fullTitle = title.Trim();
                string titleLower = fullTitle.ToLowerInvariant();
                string cleanTitleLower = ExtractCleanTitle(fullTitle);
                string fullArtistLower = artist.Trim().ToLowerInvariant();
                string artistLower = ExtractPrimaryArtist(artist);
                string albumLower = album.Trim().ToLowerInvariant();

                string? bestTabName = null;
                IntPtr bestHwnd = IntPtr.Zero;
                int bestScore = int.MinValue;

                foreach (IntPtr hwnd in targetWins)
                {
                    if (IsIconic(hwnd)) continue;

                    List<AutomationElement>? tabs = FindBrowserTabItems(hwnd);
                    if (tabs == null) continue;

                    for (int i = 0; i < tabs.Count; i++)
                    {
                        string? nameStr = SafeGetElementName(tabs[i]);
                        if (string.IsNullOrEmpty(nameStr)) continue;

                        string tabLower = nameStr.ToLowerInvariant();
                        int sc = ScoreMediaTabName(
                            tabLower,
                            titleLower,
                            cleanTitleLower,
                            artistLower,
                            fullArtistLower,
                            albumLower,
                            isPlaying,
                            hintTitleLower: string.Empty,
                            sameWindowAndIndex: false,
                            requireIdentityMatch: true);

                        if (sc >= 55 && sc > bestScore)
                        {
                            bestScore = sc;
                            bestTabName = nameStr;
                            bestHwnd = hwnd;
                        }
                    }
                }

                if (bestTabName != null)
                {
                    return (bestTabName, ResolveBrowserFriendlyName(bestHwnd));
                }

                // Fallback to non-minimized browser window title (catches PWAs & active tabs when tab strip unavailable)
                foreach (IntPtr hwnd in targetWins)
                {
                    if (IsIconic(hwnd)) continue;
                    string wtitle = GetWindowTitle(hwnd);
                    if (!string.IsNullOrWhiteSpace(wtitle))
                    {
                        string wl = wtitle.ToLowerInvariant();
                        if ((titleLower.Length >= 2 && wl.Contains(titleLower, StringComparison.Ordinal)) ||
                            (cleanTitleLower.Length >= 2 && wl.Contains(cleanTitleLower, StringComparison.Ordinal)))
                        {
                            return (wtitle, ResolveBrowserFriendlyName(hwnd));
                        }
                    }
                }
            }
            catch
            {
                // Best-effort verification; fall back to metadata rules if UIA is busy
            }

            return null;
        }

        private static string ResolveBrowserFriendlyName(IntPtr hwnd)
        {
            string? exe = GetWindowExeName(hwnd);
            if (string.IsNullOrWhiteSpace(exe)) return "Browser";
            return exe.ToLowerInvariant() switch
            {
                "msedge.exe" => "Microsoft Edge",
                "chrome.exe" => "Chrome",
                "brave.exe" => "Brave",
                "firefox.exe" => "Firefox",
                "opera.exe" => "Opera",
                "vivaldi.exe" => "Vivaldi",
                "coccoc.exe" or "browser.exe" => "Cốc Cốc",
                "zen.exe" => "Zen",
                "arc.exe" => "Arc",
                _ => System.IO.Path.GetFileNameWithoutExtension(exe)
            };
        }

        private static BrowserTabHint? InspectBrowserMediaTab(
            string rawAppId,
            string appName,
            string title,
            string artist,
            string album,
            bool isPlaying)
        {
            string[] browserExes = ExpectedBrowserExes(rawAppId, appName);
            if (browserExes.Length == 0) return null;

            List<IntPtr> wins = CollectBrowserWindows();
            if (wins.Count == 0) return null;

            var targetWins = new List<IntPtr>(wins.Count);
            foreach (IntPtr h in wins)
            {
                if (WindowMatchesAnyExe(h, browserExes))
                {
                    targetWins.Add(h);
                }
            }
            if (targetWins.Count == 0)
            {
                targetWins = wins;
            }

            string fullTitle = title.Trim();
            string titleLower = fullTitle.ToLowerInvariant();
            string cleanTitleLower = ExtractCleanTitle(fullTitle);
            string fullArtistLower = artist.Trim().ToLowerInvariant();
            string artistLower = ExtractPrimaryArtist(artist);
            string albumLower = album.Trim().ToLowerInvariant();

            BrowserTabHint? bestHint = null;
            int bestScore = int.MinValue;

            foreach (IntPtr hwnd in targetWins)
            {
                List<AutomationElement>? tabs = FindBrowserTabItems(hwnd);
                if (tabs == null) continue;

                for (int i = 0; i < tabs.Count; i++)
                {
                    string? nameStr = SafeGetElementName(tabs[i]);
                    if (string.IsNullOrEmpty(nameStr)) continue;

                    int sc = ScoreMediaTabName(
                        nameStr.ToLowerInvariant(),
                        titleLower,
                        cleanTitleLower,
                        artistLower,
                        fullArtistLower,
                        albumLower,
                        isPlaying,
                        hintTitleLower: string.Empty,
                        sameWindowAndIndex: false);

                    if (sc >= 45 && sc > bestScore)
                    {
                        bestScore = sc;
                        bestHint = new BrowserTabHint
                        {
                            Hwnd = hwnd,
                            TabIndex = i,
                            TabTitle = StripBrowserSuffix(nameStr)
                        };
                    }
                }
            }

            return bestHint;
        }

        /// <summary>
        /// Walks browser chrome ONLY via a BFS TreeWalker that excludes ControlType.Document so we
        /// NEVER trigger a full web-page DOM crawl in Chromium/Edge/Firefox.
        /// Using BFS guarantees shallow TabStrip containers (depth ~5, ~21 nodes on Edge) are found
        /// immediately before deep toolbar/sidebar subtrees.
        /// </summary>
        private static List<AutomationElement>? FindBrowserTabItems(IntPtr hwnd)
        {
            try
            {
                AutomationElement? root = AutomationElement.FromHandle(hwnd);
                if (root == null) return null;

                var noDocCondition = new NotCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));
                var walker = new TreeWalker(noDocCondition);
                var tabItemCond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem);

                var queue = new Queue<(AutomationElement Element, int Depth)>(32);
                queue.Enqueue((root, 0));

                int visited = 0;
                int tabControlsChecked = 0;

                while (queue.Count > 0)
                {
                    var (el, depth) = queue.Dequeue();
                    visited++;
                    if (visited > 260) break;

                    if (depth > 0)
                    {
                        ControlType? ct = SafeGetControlType(el);
                        if (ct == ControlType.Tab)
                        {
                            tabControlsChecked++;
                            AutomationElementCollection? found = SafeFindAll(el, tabItemCond);
                            if (found != null && found.Count > 0)
                            {
                                var result = new List<AutomationElement>(found.Count);
                                for (int i = 0; i < found.Count; i++)
                                {
                                    result.Add(found[i]);
                                }
                                return result;
                            }

                            if (tabControlsChecked >= 4) break;
                            continue;
                        }
                    }

                    if (depth >= 10) continue;

                    AutomationElement? child = SafeGetFirstChild(walker, el);
                    int siblings = 0;
                    while (child != null)
                    {
                        siblings++;
                        if (siblings <= 24)
                        {
                            queue.Enqueue((child, depth + 1));
                        }
                        child = SafeGetNextSibling(walker, child);
                    }
                }
            }
            catch
            {
                // Window closed or UIA busy
            }

            return null;
        }

        private static bool ActivateUiaTab(AutomationElement tabEl)
        {
            try
            {
                if (tabEl.TryGetCurrentPattern(SelectionItemPattern.Pattern, out object selObj)
                    && selObj is SelectionItemPattern selPattern)
                {
                    selPattern.Select();
                    return true;
                }
            }
            catch
            {
                // Fall through to InvokePattern
            }

            try
            {
                if (tabEl.TryGetCurrentPattern(InvokePattern.Pattern, out object invObj)
                    && invObj is InvokePattern invPattern)
                {
                    invPattern.Invoke();
                    return true;
                }
            }
            catch
            {
                // Ignored
            }

            return false;
        }

        private static int ScoreMediaTabName(
            string tabLower,
            string titleLower,
            string cleanTitleLower,
            string artistLower,
            string fullArtistLower,
            string albumLower,
            bool targetIsPlaying,
            string hintTitleLower,
            bool sameWindowAndIndex,
            bool requireIdentityMatch = false)
        {
            int score = 0;
            bool matchedIdentity = false;
            string tabClean = StripBrowserSuffix(tabLower);

            if (titleLower.Length >= 2 && tabLower.Contains(titleLower, StringComparison.Ordinal))
            {
                score += 140;
                matchedIdentity = true;
                if (tabClean.StartsWith(titleLower, StringComparison.Ordinal))
                {
                    score += 50;
                }
                if (tabClean.StartsWith(titleLower + " \u2022", StringComparison.Ordinal)
                    || tabClean.StartsWith(titleLower + " \u00b7", StringComparison.Ordinal))
                {
                    score += 70;
                }
            }
            else if (cleanTitleLower.Length >= 2 && tabLower.Contains(cleanTitleLower, StringComparison.Ordinal))
            {
                score += 110;
                matchedIdentity = true;
                if (tabClean.StartsWith(cleanTitleLower, StringComparison.Ordinal))
                {
                    score += 35;
                }
            }

            if (fullArtistLower.Length >= 2
                && fullArtistLower != artistLower
                && tabLower.Contains(fullArtistLower, StringComparison.Ordinal))
            {
                score += 60;
                matchedIdentity = true;
            }

            if (artistLower.Length >= 2 && tabLower.Contains(artistLower, StringComparison.Ordinal))
            {
                score += 55;
                matchedIdentity = true;
            }

            if (albumLower.Length >= 2
                && albumLower != titleLower
                && tabLower.Contains(albumLower, StringComparison.Ordinal))
            {
                score += 65;
                matchedIdentity = true;
            }

            if (hintTitleLower.Length >= 3
                && (tabClean == hintTitleLower
                    || tabLower.Contains(hintTitleLower, StringComparison.Ordinal)
                    || hintTitleLower.Contains(tabClean, StringComparison.Ordinal)))
            {
                score += 130;
                matchedIdentity = true;
            }

            if (sameWindowAndIndex)
            {
                score += 105;
                matchedIdentity = true;
            }

            if (requireIdentityMatch && !matchedIdentity)
            {
                return 0;
            }

            if (matchedIdentity
                && titleLower.Length > 0
                && tabClean.Length > titleLower.Length + fullArtistLower.Length + 18)
            {
                score -= 20;
            }

            bool tabIsAudioPlaying =
                tabLower.Contains("audio playing", StringComparison.Ordinal)
                || tabLower.Contains("đang phát âm thanh", StringComparison.Ordinal)
                || tabLower.Contains("playing audio", StringComparison.Ordinal)
                || tabLower.Contains("正在播放", StringComparison.Ordinal);

            if (tabIsAudioPlaying)
            {
                if (targetIsPlaying)
                {
                    score += 60;
                }
                else if (!matchedIdentity)
                {
                    score -= 65;
                }
            }

            if (!matchedIdentity
                && (tabLower.Contains("spotify", StringComparison.Ordinal)
                    || tabLower.Contains("youtube", StringComparison.Ordinal)
                    || tabLower.Contains("apple music", StringComparison.Ordinal)
                    || tabLower.Contains("soundcloud", StringComparison.Ordinal)
                    || tabLower.Contains("zing mp3", StringComparison.Ordinal)
                    || tabLower.Contains("nhaccuatui", StringComparison.Ordinal)
                    || tabLower.Contains("tidal", StringComparison.Ordinal)
                    || tabLower.Contains("deezer", StringComparison.Ordinal)))
            {
                score += 20;
            }

            return score;
        }

        private static string[] ExpectedBrowserExes(string rawAppId, string appName)
        {
            if (ContainsIgnoreCase(rawAppId, "coccoc")
                || ContainsIgnoreCase(rawAppId, "browser.exe")
                || appName.Equals("Cốc Cốc", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { "browser.exe", "coccoc.exe" };
            }
            if (ContainsIgnoreCase(rawAppId, "msedge")
                || ContainsIgnoreCase(rawAppId, "edge")
                || ContainsIgnoreCase(appName, "edge"))
            {
                return new[] { "msedge.exe" };
            }
            if (ContainsIgnoreCase(rawAppId, "brave") || appName.Equals("Brave", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { "brave.exe" };
            }
            if (ContainsIgnoreCase(rawAppId, "firefox") || appName.Equals("Firefox", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { "firefox.exe" };
            }
            if (ContainsIgnoreCase(rawAppId, "opera") || appName.Equals("Opera", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { "opera.exe" };
            }
            if (ContainsIgnoreCase(rawAppId, "vivaldi") || appName.Equals("Vivaldi", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { "vivaldi.exe" };
            }
            if (ContainsIgnoreCase(rawAppId, "zen") || appName.Equals("Zen", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { "zen.exe" };
            }
            if (ContainsIgnoreCase(rawAppId, "arc") || appName.Equals("Arc", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { "arc.exe" };
            }
            if (ContainsIgnoreCase(rawAppId, "chrome") || appName.Equals("Chrome", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { "chrome.exe" };
            }

            if (ContainsIgnoreCase(rawAppId, "microsoft.autogenerated."))
            {
                // Windows assigns Microsoft.AutoGenerated.{GUID} to pinned/shortcut-launched Edge, Chrome, etc.
                return new[]
                {
                    "msedge.exe",
                    "chrome.exe",
                    "brave.exe",
                    "firefox.exe",
                    "coccoc.exe",
                    "browser.exe",
                    "opera.exe",
                    "vivaldi.exe",
                    "zen.exe",
                    "arc.exe"
                };
            }

            return Array.Empty<string>();
        }

        private static List<IntPtr> CollectBrowserWindows()
        {
            var wins = new List<IntPtr>(6);
            var clsBuf = new StringBuilder(64);

            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;
                if (GetWindowTextLengthW(hwnd) <= 0) return true;

                clsBuf.Clear();
                if (GetClassNameW(hwnd, clsBuf, clsBuf.Capacity) <= 0) return true;
                string cls = clsBuf.ToString();

                if (!cls.Equals("Chrome_WidgetWin_1", StringComparison.Ordinal)
                    && !cls.Equals("MozillaWindowClass", StringComparison.Ordinal))
                {
                    return true;
                }

                string? exe = GetWindowExeName(hwnd);
                if (!string.IsNullOrEmpty(exe) && KnownBrowserExes.Contains(exe))
                {
                    wins.Add(hwnd);
                }

                return true;
            }, IntPtr.Zero);

            return wins;
        }

        private static int GetWindowPriority(IntPtr hwnd, IntPtr hintHwnd, string[] browserExes)
        {
            if (hintHwnd != IntPtr.Zero && hwnd == hintHwnd) return 0;
            if (WindowMatchesAnyExe(hwnd, browserExes)) return 1;
            return 2;
        }

        private static bool WindowMatchesAnyExe(IntPtr hwnd, string[] exes)
        {
            string? exe = GetWindowExeName(hwnd);
            if (string.IsNullOrEmpty(exe)) return false;

            for (int i = 0; i < exes.Length; i++)
            {
                if (exe.Equals(exes[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static string ExtractCleanTitle(string fullTitle)
        {
            string s = fullTitle;
            int idx = s.IndexOf(" (", StringComparison.Ordinal);
            if (idx > 0) s = s[..idx];
            idx = s.IndexOf(" | ", StringComparison.Ordinal);
            if (idx > 0) s = s[..idx];
            idx = s.IndexOf(" - ", StringComparison.Ordinal);
            if (idx > 0) s = s[..idx];
            return s.Trim().ToLowerInvariant();
        }

        private static string ExtractPrimaryArtist(string artist)
        {
            string s = artist.Trim();
            int comma = s.IndexOf(',');
            if (comma > 0) s = s[..comma];
            return s.Trim().ToLowerInvariant();
        }

        private static string StripBrowserSuffix(string raw)
        {
            string s = raw;
            string[] suffixes =
            {
                " - Google Chrome",
                " - Microsoft",
                " - Cốc Cốc",
                " - Brave",
                " — Mozilla Firefox",
                " - Opera",
                " — Zen Browser",
                " - Audio playing",
                " - Đang phát âm thanh"
            };

            for (int i = 0; i < suffixes.Length; i++)
            {
                int idx = s.IndexOf(suffixes[i], StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    s = s[..idx];
                }
            }

            return s.Trim();
        }

        private static bool ContainsIgnoreCase(string source, string value) =>
            !string.IsNullOrEmpty(source) && source.Contains(value, StringComparison.OrdinalIgnoreCase);

        private static ControlType? SafeGetControlType(AutomationElement el)
        {
            try { return el.Current.ControlType; }
            catch { return null; }
        }

        private static string? SafeGetElementName(AutomationElement el)
        {
            try { return el.Current.Name; }
            catch { return null; }
        }

        private static AutomationElementCollection? SafeFindAll(AutomationElement el, Condition cond)
        {
            try { return el.FindAll(TreeScope.Descendants, cond); }
            catch { return null; }
        }

        private static AutomationElement? SafeGetFirstChild(TreeWalker walker, AutomationElement el)
        {
            try { return walker.GetFirstChild(el); }
            catch { return null; }
        }

        private static AutomationElement? SafeGetNextSibling(TreeWalker walker, AutomationElement el)
        {
            try { return walker.GetNextSibling(el); }
            catch { return null; }
        }

        /// <summary>
        /// Reliably restores and brings a target window to the foreground even when called
        /// from a non-activating (WS_EX_NOACTIVATE) overlay window.
        /// </summary>
        private static void BringWindowToFront(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;

            AllowSetForegroundWindow(ASFW_ANY);
            if (IsIconic(hwnd))
            {
                ShowWindow(hwnd, SW_RESTORE);
            }

            SwitchToThisWindow(hwnd, true);

            IntPtr fg = GetForegroundWindow();
            uint fgTid = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out _) : 0;
            uint curTid = GetCurrentThreadId();
            bool attached = fgTid != 0 && fgTid != curTid && AttachThreadInput(curTid, fgTid, true);

            BringWindowToTop(hwnd);
            SetForegroundWindow(hwnd);

            if (attached)
            {
                AttachThreadInput(curTid, fgTid, false);
            }
        }

        private static string GetWindowTitle(IntPtr hwnd)
        {
            int len = GetWindowTextLengthW(hwnd);
            if (len <= 0) return string.Empty;
            var sb = new StringBuilder(Math.Min(len + 1, 512));
            int copied = GetWindowTextW(hwnd, sb, sb.Capacity);
            return copied > 0 ? sb.ToString(0, copied) : string.Empty;
        }

        private static string? GetWindowExeName(IntPtr hwnd)
        {
            GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == 0) return null;

            IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc == IntPtr.Zero) return null;

            try
            {
                var sb = new StringBuilder(320);
                int len = sb.Capacity;
                if (!QueryFullProcessImageNameW(hProc, 0, sb, ref len) || len <= 0)
                {
                    return null;
                }

                string path = sb.ToString(0, len);
                int slash = path.LastIndexOf('\\');
                return (slash >= 0 ? path[(slash + 1)..] : path).ToLowerInvariant();
            }
            finally
            {
                CloseHandle(hProc);
            }
        }

        private const uint ASFW_ANY = 0xFFFFFFFF;
        private const int SW_RESTORE = 9;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern void SwitchToThisWindow(IntPtr hWnd, bool fAltTab);

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(uint dwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLengthW(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextW(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassNameW(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageNameW(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);
    }
}
