using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace DynamicIslandMedia.Services
{
    /// <summary>
    /// Strict, zero-flash SMTC source filter that allows dedicated music players (ytm-rs, Spotify,
    /// Apple Music, SoundCloud, Tidal, VLC, foobar2000, etc.) and verified browser music tabs
    /// (YouTube, YouTube Music, Spotify Web, SoundCloud, Apple Music Web, Zing MP3, NhacCuaTui, etc.)
    /// while silently rejecting Facebook, TikTok, Instagram, Threads, Messenger, X, Reddit, YouTube Shorts,
    /// and random website audio clips BEFORE they ever reach the UI.
    /// </summary>
    public sealed class MediaSourceFilterService
    {
        private readonly ConcurrentDictionary<string, (bool Allowed, string? ResolvedAppName, long ExpiryTicks)> _browserVerdictCache = new(StringComparer.Ordinal);
        private const int MaxCacheEntries = 256;
        private static readonly long NegativeCacheTtlTicks = TimeSpan.FromMilliseconds(1200).Ticks;

        private static readonly string[] IgnoredGhostOrChatApps =
        {
            "screensketch",
            "snippingtool",
            "shellexperiencehost",
            "startmenuexperiencehost",
            "searchhost",
            "searchapp",
            "lockapp",
            "xboxgamingoverlay",
            "windows.internal",
            "discord",
            "zalo",
            "telegram",
            "messenger",
            "whatsapp",
            "teams",
            "zoom",
            "slack",
            "viber",
            "capcut",
            "tiktok",
            "facebook",
            "instagram",
            "threads"
        };

        private static readonly string[] DedicatedMusicApps =
        {
            "ytm-rs",
            "ytm",
            "youtubemusic",
            "youtube music",
            "spotify",
            "applemusic",
            "apple music",
            "itunes",
            "soundcloud",
            "tidal",
            "deezer",
            "qobuz",
            "musicbee",
            "foobar",
            "aimp",
            "vlc",
            "winamp",
            "cider",
            "mpv",
            "potplayer",
            "wmplayer",
            "zune",
            "mediaplayer",
            "amazonmusic",
            "anghami",
            "qqmusic",
            "cloudmusic",
            "netease",
            "plexamp",
            "dopamine",
            "audacious",
            "jriver",
            "roon"
        };

        private static readonly string[] BrowserAppTokens =
        {
            "msedge",
            "edge",
            "chrome",
            "brave",
            "firefox",
            "opera",
            "vivaldi",
            "coccoc",
            "browser.exe",
            "zen",
            "arc",
            "floorp",
            "waterfox"
        };

        private static readonly string[] BlockedSocialKeywords =
        {
            "#shorts",
            "#short",
            "#shortvideo",
            "#reels",
            "youtube shorts",
            "| facebook",
            "- facebook",
            "• facebook",
            "facebook watch",
            "fb.watch",
            "watch | facebook",
            "video | facebook",
            "| tiktok",
            "- tiktok",
            "• tiktok",
            "tiktok - make your day",
            "• instagram",
            "- instagram",
            "| instagram",
            "on instagram",
            "• threads",
            "- threads",
            "| threads",
            "on threads",
            "| messenger",
            "- messenger",
            "messenger |",
            "/ x",
            "/ twitter",
            "on x",
            "| reddit",
            "- reddit",
            ": reddit",
            "| zalo",
            "- zalo",
            "shopee",
            "lazada",
            "pinterest",
            "linkedin"
        };

        private static readonly string[] ExactBlockedTitles =
        {
            "facebook",
            "tiktok",
            "instagram",
            "threads",
            "messenger",
            "x",
            "twitter",
            "reddit",
            "zalo",
            "discord",
            "telegram",
            "shopee",
            "lazada",
            "pinterest",
            "linkedin",
            "home / x",
            "trang chủ / x",
            "watch",
            "reels",
            "stories"
        };

        private static readonly string[] WhitelistedMusicSites =
        {
            "youtube",
            "spotify",
            "soundcloud",
            "apple music",
            "music.apple.com",
            "zing mp3",
            "zingmp3",
            "nhaccuatui",
            "tidal",
            "deezer",
            "bandcamp",
            "mixcloud",
            "audiomack",
            "pandora",
            "qobuz",
            "music.163",
            "netease"
        };

        public static bool IsIgnoredSystemOrChatApp(string? sourceAppId)
        {
            if (string.IsNullOrWhiteSpace(sourceAppId)) return false;
            string id = sourceAppId.ToLowerInvariant();
            for (int i = 0; i < IgnoredGhostOrChatApps.Length; i++)
            {
                if (id.Contains(IgnoredGhostOrChatApps[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsDedicatedMusicApp(string? sourceAppId)
        {
            if (string.IsNullOrWhiteSpace(sourceAppId)) return false;
            string id = sourceAppId.ToLowerInvariant();
            for (int i = 0; i < DedicatedMusicApps.Length; i++)
            {
                if (id.Contains(DedicatedMusicApps[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsAutoGeneratedAppId(string? sourceAppId)
        {
            return !string.IsNullOrWhiteSpace(sourceAppId) &&
                   sourceAppId.StartsWith("Microsoft.AutoGenerated.", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsBrowserApp(string? sourceAppId)
        {
            if (string.IsNullOrWhiteSpace(sourceAppId)) return false;
            string id = sourceAppId.ToLowerInvariant();
            for (int i = 0; i < BrowserAppTokens.Length; i++)
            {
                if (id.Contains(BrowserAppTokens[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public void ClearCache()
        {
            _browserVerdictCache.Clear();
        }

        /// <summary>
        /// Evaluates whether an SMTC track should be allowed into the Dynamic Island UI.
        /// Runs UIA tab verification strictly on a background MTA thread so the WPF UI thread
        /// and WH_KEYBOARD_LL volume hook are NEVER stalled, and never caches negative verdicts
        /// permanently so fast tab-title updates never get stuck out of sync.
        /// </summary>
        public async Task<(bool Allowed, string? ResolvedAppName)> EvaluateTrackAsync(
            string sourceAppId,
            string friendlyAppName,
            string title,
            string artist,
            string album,
            TimeSpan duration,
            bool isPlaying,
            bool musicOnlyMode,
            bool hasActiveBrowserMusicGuard)
        {
            if (IsIgnoredSystemOrChatApp(sourceAppId))
            {
                return (false, null);
            }

            bool isAutoGen = IsAutoGeneratedAppId(sourceAppId);

            if (!musicOnlyMode)
            {
                if (isAutoGen && !string.IsNullOrWhiteSpace(title))
                {
                    var match = await Task.Run(() => MediaSourceActivatorService.FindMatchingBrowserTab(
                        sourceAppId, friendlyAppName, StripLeadingNotifBadge(title), artist ?? string.Empty, album ?? string.Empty, isPlaying)).ConfigureAwait(false);
                    return (true, match?.BrowserFriendlyName);
                }
                return (true, null);
            }

            // Tier 1: Dedicated music apps (ytm-rs, Spotify, Apple Music, SoundCloud, VLC, etc.) are always allowed
            if (IsDedicatedMusicApp(sourceAppId))
            {
                return (true, null);
            }

            // Tier 2: Unknown non-browser apps (except Microsoft.AutoGenerated.{GUID}, which Windows assigns
            // to pinned/shortcut-launched browsers like Edge/Chrome and desktop players like ytm-rs) are blocked
            if (!IsBrowserApp(sourceAppId) && !isAutoGen)
            {
                return (false, null);
            }

            // Tier 3: Browser / AutoGenerated session — strict metadata + fast zero-DOM BFS UIA tab verification
            string cleanTitle = StripLeadingNotifBadge(title);
            if (string.IsNullOrWhiteSpace(cleanTitle))
            {
                return (false, null);
            }

            string titleLow = cleanTitle.ToLowerInvariant();
            string artistLow = (artist ?? string.Empty).Trim().ToLowerInvariant();
            string albumLow = (album ?? string.Empty).Trim().ToLowerInvariant();

            if (titleLow.StartsWith("http://", StringComparison.Ordinal) ||
                titleLow.StartsWith("https://", StringComparison.Ordinal))
            {
                return (false, null);
            }

            if (IsBlockedSocialMetadata(titleLow, artistLow, albumLow))
            {
                return (false, null);
            }

            // Check if SMTC metadata explicitly names a whitelisted music platform
            bool explicitMusicBrand = ContainsMusicSiteKeyword(titleLow) ||
                                      ContainsMusicSiteKeyword(artistLow) ||
                                      ContainsMusicSiteKeyword(albumLow);
            double durationSecs = duration.TotalSeconds;

            // Cache positive verdicts; expire negative verdicts quickly (1.2s) in case the browser
            // updated SMTC metadata slightly before the UIA tab title refreshed
            string cacheKey = $"{sourceAppId.ToLowerInvariant()}|{titleLow}|{artistLow}|{albumLow}|{(int)Math.Min(durationSecs, 120)}";
            long nowTicks = DateTime.UtcNow.Ticks;
            if (_browserVerdictCache.TryGetValue(cacheKey, out var cached) &&
                (cached.Allowed || nowTicks < cached.ExpiryTicks))
            {
                return (cached.Allowed, cached.ResolvedAppName);
            }

            var result = await Task.Run(() => VerifyBrowserTabOrMetadata(
                sourceAppId,
                friendlyAppName,
                cleanTitle,
                artist ?? string.Empty,
                album ?? string.Empty,
                titleLow,
                artistLow,
                albumLow,
                durationSecs,
                isPlaying,
                explicitMusicBrand,
                hasActiveBrowserMusicGuard)).ConfigureAwait(false);

            if (_browserVerdictCache.Count >= MaxCacheEntries)
            {
                _browserVerdictCache.Clear();
            }
            _browserVerdictCache[cacheKey] = (result.Allowed, result.ResolvedAppName, result.Allowed ? long.MaxValue : nowTicks + NegativeCacheTtlTicks);
            return result;
        }

        private static (bool Allowed, string? ResolvedAppName) VerifyBrowserTabOrMetadata(
            string sourceAppId,
            string friendlyAppName,
            string cleanTitle,
            string artist,
            string album,
            string titleLow,
            string artistLow,
            string albumLow,
            double durationSecs,
            bool isPlaying,
            bool explicitMusicBrand,
            bool hasActiveBrowserMusicGuard)
        {
            // Fast BFS zero-DOM-crawl UIA tab check: verifies whether the owning browser tab is
            // a whitelisted music site (YouTube, Spotify, SoundCloud, Apple Music, Zing MP3, etc.)
            var tabMatch = MediaSourceActivatorService.FindMatchingBrowserTab(
                sourceAppId,
                friendlyAppName,
                cleanTitle,
                artist,
                album,
                isPlaying);

            if (tabMatch is { TabTitle: var tabTitle, BrowserFriendlyName: var browserName } &&
                !string.IsNullOrWhiteSpace(tabTitle))
            {
                string tabLow = StripLeadingNotifBadge(tabTitle).ToLowerInvariant();

                // Block YouTube Shorts / Reels even on youtube.com
                if (tabLow.Contains("#shorts", StringComparison.Ordinal) ||
                    tabLow.Contains("#short", StringComparison.Ordinal) ||
                    tabLow.Contains("#shortvideo", StringComparison.Ordinal) ||
                    tabLow.Contains("#reels", StringComparison.Ordinal) ||
                    tabLow.Contains("youtube shorts", StringComparison.Ordinal))
                {
                    return (false, browserName);
                }

                // If the browser tab explicitly matches any whitelisted music platform -> ALLOW!
                if (ContainsMusicSiteKeyword(tabLow))
                {
                    return (true, browserName);
                }

                // Spotify Web / Apple Music Web playing tabs format as "<Title> • <Artist>" or "<Title> · <Artist>"
                if (tabTitle.Contains(" \u2022 ", StringComparison.Ordinal) ||
                    tabTitle.Contains(" \u00B7 ", StringComparison.Ordinal))
                {
                    // Guard against Threads ("• Threads") / Instagram ("• Instagram") / Facebook ("• Facebook")
                    if (!IsBlockedSocialMetadata(tabLow, artistLow, albumLow))
                    {
                        return (true, browserName);
                    }
                }

                // We positively identified a non-music browser tab (Facebook, TikTok, Instagram, Messenger,
                // news site, quiz site, shopping site, etc.) -> BLOCK SILENTLY!
                return (false, browserName);
            }

            // Fallback when browser is minimized or tab title hasn't refreshed yet:
            // Require explicit music brand OR genuine music attribution (Artist/Album) and filter short unverified clips
            if (explicitMusicBrand)
            {
                return (true, null);
            }

            // YouTube auto-generated music channels ("<Artist> - Topic") & VEVO are always music
            if (artistLow.EndsWith(" - topic", StringComparison.Ordinal) ||
                artistLow.EndsWith("vevo", StringComparison.Ordinal))
            {
                return (true, null);
            }

            bool hasAttribution = !string.IsNullOrEmpty(artistLow) || !string.IsNullOrEmpty(albumLow);
            if (!hasAttribution)
            {
                return (false, null);
            }

            double shortLimit = hasActiveBrowserMusicGuard ? 60.0 : 45.0;
            if (durationSecs > 0.0 && durationSecs < shortLimit && string.IsNullOrWhiteSpace(albumLow))
            {
                return (false, null);
            }

            // Guard against social sites that populate artist with a username while minimized
            if (hasActiveBrowserMusicGuard && string.IsNullOrEmpty(albumLow) &&
                (titleLow.Contains("reel", StringComparison.Ordinal) || titleLow.Contains("tiktok", StringComparison.Ordinal)))
            {
                return (false, null);
            }

            return (true, null);
        }

        private static bool IsBlockedSocialMetadata(string titleLow, string artistLow, string albumLow)
        {
            for (int i = 0; i < ExactBlockedTitles.Length; i++)
            {
                if (titleLow == ExactBlockedTitles[i] ||
                    artistLow == ExactBlockedTitles[i] ||
                    albumLow == ExactBlockedTitles[i])
                {
                    return true;
                }
            }

            for (int i = 0; i < BlockedSocialKeywords.Length; i++)
            {
                string kw = BlockedSocialKeywords[i];
                if (titleLow.Contains(kw, StringComparison.Ordinal) ||
                    artistLow.Contains(kw, StringComparison.Ordinal) ||
                    albumLow.Contains(kw, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            // Catch standalone platform names in artist or album (e.g. Facebook Reels / Instagram / TikTok)
            if (artistLow.Contains("facebook", StringComparison.Ordinal) ||
                artistLow.Contains("tiktok", StringComparison.Ordinal) ||
                artistLow.Contains("instagram", StringComparison.Ordinal) ||
                artistLow.Contains("threads", StringComparison.Ordinal) ||
                albumLow.Contains("facebook", StringComparison.Ordinal) ||
                albumLow.Contains("tiktok", StringComparison.Ordinal) ||
                albumLow.Contains("instagram", StringComparison.Ordinal) ||
                albumLow.Contains("threads", StringComparison.Ordinal))
            {
                return true;
            }

            return false;
        }

        private static bool ContainsMusicSiteKeyword(string textLow)
        {
            if (string.IsNullOrEmpty(textLow)) return false;
            for (int i = 0; i < WhitelistedMusicSites.Length; i++)
            {
                if (textLow.Contains(WhitelistedMusicSites[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static string StripLeadingNotifBadge(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string s = raw.Trim();
            if (s.StartsWith('('))
            {
                int close = s.IndexOf(')');
                if (close > 1 && close <= 6)
                {
                    string inner = s.Substring(1, close - 1).Trim().TrimEnd('+');
                    if (int.TryParse(inner, out _))
                    {
                        return s[(close + 1)..].Trim();
                    }
                }
            }
            return s;
        }
    }
}
