using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

namespace DynamicIslandMedia.Services
{
    public sealed class TaskbarOverlayGuardService : IDisposable
    {
        private const int MaxZOrderWalk = 256;

        private readonly Func<IntPtr> _targetHwndProvider;
        private readonly Dispatcher _dispatcher;
        private readonly uint _currentProcessId;
        private readonly StringBuilder _classNameBuffer = new(256);
        private readonly WinEventDelegate _winEventDelegate;

        private readonly DispatcherTimer _debounceTimer;
        private readonly DispatcherTimer _settlingTimer;
        private readonly DispatcherTimer _watchdogTimer;

        private IntPtr _foregroundHook;
        private IntPtr _menuPopupEndHook;
        private IntPtr _captureEndHook;
        private IntPtr _switchEndHook;
        private IntPtr _minimizeEndHook;
        private IntPtr _reorderHook;

        private int _settlingStage;
        private long _backoffUntilTick;
        private bool _isActive;
        private bool _includeTaskbar;
        private bool _disposed;

        public bool IsActive => _isActive;
        public bool IsAssertingTopmost { get; private set; }

        public TaskbarOverlayGuardService(Func<IntPtr> targetHwndProvider, Dispatcher dispatcher)
        {
            _targetHwndProvider = targetHwndProvider ?? throw new ArgumentNullException(nameof(targetHwndProvider));
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _currentProcessId = (uint)Environment.ProcessId;
            _winEventDelegate = OnWinEvent;

            _debounceTimer = new DispatcherTimer(DispatcherPriority.Send, _dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(16)
            };
            _debounceTimer.Tick += OnDebounceTick;

            _settlingTimer = new DispatcherTimer(DispatcherPriority.Normal, _dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(60)
            };
            _settlingTimer.Tick += OnSettlingTick;

            // Ultra-lightweight read-only Z-order check (zero Win32 mutations unless actually covered)
            _watchdogTimer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };
            _watchdogTimer.Tick += OnWatchdogTick;
        }

        public void SetActive(bool active, bool includeTaskbar)
        {
            if (_disposed) return;

            bool stateChanged = _isActive != active || _includeTaskbar != includeTaskbar;
            if (!stateChanged) return;

            bool wasActive = _isActive;
            _isActive = active;
            _includeTaskbar = includeTaskbar;
            _backoffUntilTick = 0;

            if (active)
            {
                if (!wasActive)
                {
                    EnsureHooksInstalled();
                    _watchdogTimer.Start();
                }
                NotifyZOrderPossiblyChanged(immediate: true);
            }
            else
            {
                _debounceTimer.Stop();
                _settlingTimer.Stop();
                _settlingStage = 0;
                _watchdogTimer.Stop();
                UnhookEvents();
            }
        }

        public void NotifyZOrderPossiblyChanged(bool immediate = false, bool deferToDispatcher = false)
        {
            if (_disposed || !_isActive) return;

            if (deferToDispatcher || !_dispatcher.CheckAccess())
            {
                _dispatcher.BeginInvoke(DispatcherPriority.Send, () => NotifyZOrderPossiblyChanged(immediate, deferToDispatcher: false));
                return;
            }

            if (immediate)
            {
                _debounceTimer.Stop();
                _backoffUntilTick = 0;
                EnsureOnTopIfNeeded();
                ArmSettlingBurst();
            }
            else
            {
                _debounceTimer.Stop();
                _debounceTimer.Start();
            }
        }

        private void ArmSettlingBurst()
        {
            _settlingStage = 0;
            _settlingTimer.Stop();
            _settlingTimer.Interval = TimeSpan.FromMilliseconds(60);
            _settlingTimer.Start();
        }

        private void OnDebounceTick(object? sender, EventArgs e)
        {
            _debounceTimer.Stop();
            if (!_isActive || _disposed) return;

            EnsureOnTopIfNeeded();
            ArmSettlingBurst();
        }

        private void OnSettlingTick(object? sender, EventArgs e)
        {
            if (!_isActive || _disposed)
            {
                _settlingTimer.Stop();
                _settlingStage = 0;
                return;
            }

            EnsureOnTopIfNeeded();

            if (_settlingStage == 0)
            {
                _settlingStage = 1;
                _settlingTimer.Interval = TimeSpan.FromMilliseconds(160);
            }
            else
            {
                _settlingTimer.Stop();
                _settlingStage = 0;
            }
        }

        private void OnWatchdogTick(object? sender, EventArgs e)
        {
            if (!_isActive || _disposed) return;

            long nowTick = Environment.TickCount64;
            if (nowTick < _backoffUntilTick)
            {
                return;
            }

            EnsureOnTopIfNeeded();
        }

        private void EnsureOnTopIfNeeded()
        {
            if (!_isActive || _disposed) return;

            try
            {
                IntPtr hwnd = _targetHwndProvider();
                if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd))
                {
                    return;
                }

                // Only yield to our own other windows (e.g., SettingsWindow when user is editing settings)
                IntPtr fg = GetForegroundWindow();
                if (fg != IntPtr.Zero)
                {
                    _ = GetWindowThreadProcessId(fg, out uint fgPid);
                    if (fgPid == _currentProcessId && fg != hwnd)
                    {
                        return;
                    }
                }

                if (!NeedsTopmostReassert(hwnd))
                {
                    _backoffUntilTick = 0;
                    return;
                }

                IsAssertingTopmost = true;
                try
                {
                    // Pass 1: Direct HWND_TOPMOST bump (fastest, zero flicker)
                    SetWindowPos(
                        hwnd,
                        HWND_TOPMOST,
                        0,
                        0,
                        0,
                        0,
                        SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);

                    // Pass 2: Windows 10/11 can ignore HWND_TOPMOST if WS_EX_TOPMOST is already set
                    // while another topmost window or Shell_TrayWnd holds focus. Atomically re-promote.
                    if (NeedsTopmostReassert(hwnd))
                    {
                        SetWindowPos(
                            hwnd,
                            HWND_NOTOPMOST,
                            0,
                            0,
                            0,
                            0,
                            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER | SWP_NOREDRAW);

                        SetWindowPos(
                            hwnd,
                            HWND_TOPMOST,
                            0,
                            0,
                            0,
                            0,
                            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
                    }
                }
                finally
                {
                    IsAssertingTopmost = false;
                }

                // If Windows still keeps an elevated topmost or higher-band window above us, back off briefly
                if (NeedsTopmostReassert(hwnd))
                {
                    _backoffUntilTick = Environment.TickCount64 + 800;
                }
                else
                {
                    _backoffUntilTick = 0;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[TaskbarOverlayGuardService] Guard check failed: {ex.Message}");
            }
        }

        private bool NeedsTopmostReassert(IntPtr hwnd)
        {
            long exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            if ((exStyle & WS_EX_TOPMOST) == 0)
            {
                return true;
            }

            bool hasIslandRect = GetWindowRect(hwnd, out RECT islandRect);

            IntPtr cur = GetWindow(hwnd, GW_HWNDPREV);
            for (int i = 0; i < MaxZOrderWalk && cur != IntPtr.Zero && cur != hwnd; i++)
            {
                if (IsWindowVisible(cur) && !IsIconic(cur))
                {
                    _ = GetWindowThreadProcessId(cur, out uint pid);
                    if (pid != _currentProcessId && !IsWindowCloaked(cur))
                    {
                        string cls = GetWindowClassName(cur);
                        if (IsTaskbarClass(cls))
                        {
                            if (_includeTaskbar)
                            {
                                return true;
                            }
                        }
                        else if (!IsHigherBandShellClass(cls))
                        {
                            // Ignore pure click-through overlays (e.g. screen tint / cursor highlighters)
                            long curExStyle = GetWindowLongPtr(cur, GWL_EXSTYLE).ToInt64();
                            bool isClickThroughOverlay = (curExStyle & (WS_EX_TRANSPARENT | WS_EX_LAYERED)) == (WS_EX_TRANSPARENT | WS_EX_LAYERED);
                            if (!isClickThroughOverlay &&
                                GetWindowRect(cur, out RECT otherRect) &&
                                otherRect.Right > otherRect.Left &&
                                otherRect.Bottom > otherRect.Top &&
                                (!hasIslandRect || RectsIntersect(islandRect, otherRect)))
                            {
                                return true;
                            }
                        }
                    }
                }

                cur = GetWindow(cur, GW_HWNDPREV);
            }

            return false;
        }

        private static bool IsWindowCloaked(IntPtr hwnd)
        {
            return DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0;
        }

        private static bool RectsIntersect(RECT a, RECT b) =>
            a.Left < b.Right && a.Right > b.Left && a.Top < b.Bottom && a.Bottom > b.Top;

        private string GetWindowClassName(IntPtr hwnd)
        {
            _classNameBuffer.Clear();
            int len = GetClassName(hwnd, _classNameBuffer, _classNameBuffer.Capacity);
            return len > 0 ? _classNameBuffer.ToString() : string.Empty;
        }

        private static bool IsTaskbarClass(string className) =>
            string.Equals(className, "Shell_TrayWnd", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(className, "Shell_SecondaryTrayWnd", StringComparison.OrdinalIgnoreCase);

        private static bool IsHigherBandShellClass(string className) =>
            string.Equals(className, "Windows.UI.Core.CoreWindow", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(className, "XamlExplorerHostIslandWindow", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(className, "MultitaskingViewFrame", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(className, "Shell_InputSwitchTopLevelWindow", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(className, "MSCTFIME UI", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(className, "IME", StringComparison.OrdinalIgnoreCase);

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

            if (_menuPopupEndHook == IntPtr.Zero)
            {
                _menuPopupEndHook = SetWinEventHook(
                    EVENT_SYSTEM_MENUPOPUPEND,
                    EVENT_SYSTEM_MENUPOPUPEND,
                    IntPtr.Zero,
                    _winEventDelegate,
                    0,
                    0,
                    flags);
            }

            if (_captureEndHook == IntPtr.Zero)
            {
                _captureEndHook = SetWinEventHook(
                    EVENT_SYSTEM_CAPTUREEND,
                    EVENT_SYSTEM_CAPTUREEND,
                    IntPtr.Zero,
                    _winEventDelegate,
                    0,
                    0,
                    flags);
            }

            if (_switchEndHook == IntPtr.Zero)
            {
                _switchEndHook = SetWinEventHook(
                    EVENT_SYSTEM_SWITCHEND,
                    EVENT_SYSTEM_SWITCHEND,
                    IntPtr.Zero,
                    _winEventDelegate,
                    0,
                    0,
                    flags);
            }

            if (_minimizeEndHook == IntPtr.Zero)
            {
                _minimizeEndHook = SetWinEventHook(
                    EVENT_SYSTEM_MINIMIZEEND,
                    EVENT_SYSTEM_MINIMIZEEND,
                    IntPtr.Zero,
                    _winEventDelegate,
                    0,
                    0,
                    flags);
            }

            if (_reorderHook == IntPtr.Zero)
            {
                _reorderHook = SetWinEventHook(
                    EVENT_OBJECT_REORDER,
                    EVENT_OBJECT_REORDER,
                    IntPtr.Zero,
                    _winEventDelegate,
                    0,
                    0,
                    flags);
            }
        }

        private void UnhookEvents()
        {
            Unhook(ref _foregroundHook);
            Unhook(ref _menuPopupEndHook);
            Unhook(ref _captureEndHook);
            Unhook(ref _switchEndHook);
            Unhook(ref _minimizeEndHook);
            Unhook(ref _reorderHook);
        }

        private static void Unhook(ref IntPtr hook)
        {
            if (hook != IntPtr.Zero)
            {
                UnhookWinEvent(hook);
                hook = IntPtr.Zero;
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
            if (_disposed || !_isActive) return;

            if (eventType == EVENT_OBJECT_REORDER &&
                (idObject != OBJID_WINDOW || idChild != CHILDID_SELF))
            {
                return;
            }

            NotifyZOrderPossiblyChanged(immediate: false);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _isActive = false;

            _debounceTimer.Stop();
            _settlingTimer.Stop();
            _watchdogTimer.Stop();
            _debounceTimer.Tick -= OnDebounceTick;
            _settlingTimer.Tick -= OnSettlingTick;
            _watchdogTimer.Tick -= OnWatchdogTick;

            UnhookEvents();
        }

        #region Win32 P/Invoke

        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TOPMOST = 0x00000008;
        private const long WS_EX_TRANSPARENT = 0x00000020;
        private const long WS_EX_LAYERED = 0x00080000;
        private const uint GW_HWNDPREV = 3;
        private const int DWMWA_CLOAKED = 14;

        private static readonly IntPtr HWND_TOPMOST = new(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new(-2);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOREDRAW = 0x0008;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_NOOWNERZORDER = 0x0200;

        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint EVENT_SYSTEM_MENUPOPUPEND = 0x0007;
        private const uint EVENT_SYSTEM_CAPTUREEND = 0x0009;
        private const uint EVENT_SYSTEM_SWITCHEND = 0x0015;
        private const uint EVENT_SYSTEM_MINIMIZEEND = 0x0017;
        private const uint EVENT_OBJECT_REORDER = 0x8004;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
        private const int OBJID_WINDOW = 0;
        private const int CHILDID_SELF = 0;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private delegate void WinEventDelegate(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime);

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

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int X,
            int Y,
            int cx,
            int cy,
            uint uFlags);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong", SetLastError = true)]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
            IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : (IntPtr)GetWindowLong32(hWnd, nIndex);

        #endregion
    }
}
