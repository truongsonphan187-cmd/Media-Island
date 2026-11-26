using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

namespace DynamicIslandMedia.Services
{
    public sealed class FullscreenDetectionService : IDisposable
    {
        private readonly Func<IntPtr>? _targetWindowHandleProvider;
        private readonly DispatcherTimer _debounceTimer;
        private readonly uint _currentProcessId;
        private readonly StringBuilder _classNameBuffer = new(256);
        private readonly WinEventDelegate _winEventDelegate;

        private IntPtr _foregroundHook;
        private IntPtr _locationHook;
        private bool _isEnabled = true;
        private bool _isFullscreen;
        private bool _disposed;

        public event EventHandler<bool>? FullscreenChanged;

        public bool IsFullscreen => _isFullscreen;

        public FullscreenDetectionService(Func<IntPtr>? targetWindowHandleProvider = null)
        {
            _targetWindowHandleProvider = targetWindowHandleProvider;
            _currentProcessId = (uint)Environment.ProcessId;
            _winEventDelegate = OnWinEvent;

            _debounceTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(150)
            };
            _debounceTimer.Tick += OnDebounceTick;
        }

        public void Start()
        {
            if (_disposed) return;

            _isEnabled = true;
            EnsureHooksInstalled();
            CheckFullscreen();
        }

        public void Stop()
        {
            if (_disposed) return;

            _isEnabled = false;
            _debounceTimer.Stop();
            UnhookEvents();
        }

        public void SetEnabled(bool enabled)
        {
            if (_disposed || _isEnabled == enabled) return;

            _isEnabled = enabled;
            if (enabled)
            {
                EnsureHooksInstalled();
                CheckFullscreen();
            }
            else
            {
                _debounceTimer.Stop();
                UnhookEvents();
                UpdateFullscreenState(false);
            }
        }

        public void CheckFullscreen()
        {
            if (_disposed) return;

            if (!_isEnabled)
            {
                UpdateFullscreenState(false);
                return;
            }

            try
            {
                IntPtr foreground = GetForegroundWindow();
                if (foreground == IntPtr.Zero)
                {
                    UpdateFullscreenState(false);
                    return;
                }

                // Ignore windows owned by this process so interacting with the island never hides it
                _ = GetWindowThreadProcessId(foreground, out uint pid);
                if (pid == _currentProcessId)
                {
                    return;
                }

                // Ignore desktop / shell windows
                IntPtr shell = GetShellWindow();
                IntPtr desktop = GetDesktopWindow();
                if (foreground == shell || foreground == desktop)
                {
                    UpdateFullscreenState(false);
                    return;
                }

                _classNameBuffer.Clear();
                int classLen = GetClassName(foreground, _classNameBuffer, _classNameBuffer.Capacity);
                if (classLen > 0)
                {
                    string className = _classNameBuffer.ToString();
                    if (string.Equals(className, "Progman", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(className, "WorkerW", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(className, "Shell_TrayWnd", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(className, "Shell_SecondaryTrayWnd", StringComparison.OrdinalIgnoreCase))
                    {
                        UpdateFullscreenState(false);
                        return;
                    }
                }

                if (!IsWindowVisible(foreground) || IsIconic(foreground))
                {
                    UpdateFullscreenState(false);
                    return;
                }

                // Resolve the monitor hosting the island (or primary monitor if handle unavailable)
                IntPtr targetHwnd = _targetWindowHandleProvider?.Invoke() ?? IntPtr.Zero;
                IntPtr targetMonitor = targetHwnd != IntPtr.Zero
                    ? MonitorFromWindow(targetHwnd, MONITOR_DEFAULTTONEAREST)
                    : MonitorFromWindow(IntPtr.Zero, MONITOR_DEFAULTTOPRIMARY);

                IntPtr fgMonitor = MonitorFromWindow(foreground, MONITOR_DEFAULTTONEAREST);
                if (targetMonitor != IntPtr.Zero && fgMonitor != IntPtr.Zero && fgMonitor != targetMonitor)
                {
                    UpdateFullscreenState(false);
                    return;
                }

                // Exclusive D3D fullscreen / busy fullscreen check (only after shell/desktop & monitor filtering)
                if (SHQueryUserNotificationState(out QUERY_USER_NOTIFICATION_STATE state) == 0 &&
                    (state == QUERY_USER_NOTIFICATION_STATE.QUNS_RUNNING_D3D_FULL_SCREEN ||
                     state == QUERY_USER_NOTIFICATION_STATE.QUNS_BUSY))
                {
                    UpdateFullscreenState(true);
                    return;
                }

                if (!GetWindowRect(foreground, out RECT rect))
                {
                    UpdateFullscreenState(false);
                    return;
                }

                var monitorInfo = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                if (targetMonitor == IntPtr.Zero || !GetMonitorInfo(targetMonitor, ref monitorInfo))
                {
                    UpdateFullscreenState(false);
                    return;
                }

                RECT bounds = monitorInfo.rcMonitor;

                // Tolerant check (±2px) in physical pixels for borderless fullscreen & multi-monitor edges
                bool isCoveringTargetMonitor =
                    rect.Left <= bounds.Left + 2 &&
                    rect.Top <= bounds.Top + 2 &&
                    rect.Right >= bounds.Right - 2 &&
                    rect.Bottom >= bounds.Bottom - 2;

                UpdateFullscreenState(isCoveringTargetMonitor);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[FullscreenDetectionService] Check failed: {ex.Message}");
            }
        }

        private void EnsureHooksInstalled()
        {
            const uint flags = WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS;

            if (_foregroundHook == IntPtr.Zero)
            {
                _foregroundHook = SetWinEventHook(
                    EVENT_SYSTEM_FOREGROUND,
                    EVENT_SYSTEM_FOREGROUND,
                    IntPtr.Zero,
                    _winEventDelegate,
                    0,
                    0,
                    flags);
            }

            if (_locationHook == IntPtr.Zero)
            {
                _locationHook = SetWinEventHook(
                    EVENT_OBJECT_LOCATIONCHANGE,
                    EVENT_OBJECT_LOCATIONCHANGE,
                    IntPtr.Zero,
                    _winEventDelegate,
                    0,
                    0,
                    flags);
            }
        }

        private void UnhookEvents()
        {
            if (_foregroundHook != IntPtr.Zero)
            {
                UnhookWinEvent(_foregroundHook);
                _foregroundHook = IntPtr.Zero;
            }

            if (_locationHook != IntPtr.Zero)
            {
                UnhookWinEvent(_locationHook);
                _locationHook = IntPtr.Zero;
            }
        }

        private void OnWinEvent(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime)
        {
            if (_disposed || !_isEnabled) return;

            if (eventType == EVENT_OBJECT_LOCATIONCHANGE)
            {
                if (idObject != OBJID_WINDOW || idChild != CHILDID_SELF || hwnd == IntPtr.Zero)
                {
                    return;
                }

                if (hwnd != GetForegroundWindow())
                {
                    return;
                }
            }

            if (_debounceTimer.Dispatcher.CheckAccess())
            {
                _debounceTimer.Stop();
                _debounceTimer.Start();
            }
            else
            {
                _debounceTimer.Dispatcher.BeginInvoke(() =>
                {
                    if (!_disposed && _isEnabled)
                    {
                        _debounceTimer.Stop();
                        _debounceTimer.Start();
                    }
                });
            }
        }

        private void OnDebounceTick(object? sender, EventArgs e)
        {
            _debounceTimer.Stop();
            CheckFullscreen();
        }

        private void UpdateFullscreenState(bool isFullscreen)
        {
            if (_isFullscreen != isFullscreen)
            {
                _isFullscreen = isFullscreen;
                FullscreenChanged?.Invoke(this, _isFullscreen);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _isEnabled = false;
            _debounceTimer.Stop();
            _debounceTimer.Tick -= OnDebounceTick;
            UnhookEvents();
        }

        #region Win32 P/Invoke

        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
        private const int OBJID_WINDOW = 0;
        private const int CHILDID_SELF = 0;
        private const uint MONITOR_DEFAULTTOPRIMARY = 1;
        private const uint MONITOR_DEFAULTTONEAREST = 2;

        private delegate void WinEventDelegate(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime);

        private enum QUERY_USER_NOTIFICATION_STATE
        {
            QUNS_NOT_PRESENT = 1,
            QUNS_BUSY = 2,
            QUNS_RUNNING_D3D_FULL_SCREEN = 3,
            QUNS_PRESENTATION_MODE = 4,
            QUNS_ACCEPTS_NOTIFICATIONS = 5,
            QUNS_QUIET_TIME = 6,
            QUNS_APP = 7
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(
            uint eventMin,
            uint eventMax,
            IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc,
            uint idProcess,
            uint idThread,
            uint dwFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out QUERY_USER_NOTIFICATION_STATE pquns);

        #endregion
    }
}
