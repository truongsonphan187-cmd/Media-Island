using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace DynamicIslandMedia.Services
{
    /// <summary>
    /// Low-level keyboard hook (WH_KEYBOARD_LL) that intercepts hardware Volume Up/Down/Mute keys
    /// so Windows' native bottom-center Volume OSD never appears, forwarding adjustments directly
    /// to the Dynamic Island Volume HUD. Zero Admin rights required.
    /// Dispatches work off the hook callback via ThreadPool so WH_KEYBOARD_LL returns in &lt;0.01ms
    /// and is never dropped by Windows' LowLevelHooksTimeout.
    /// </summary>
    public sealed class VolumeKeyHookService : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private const int VK_VOLUME_MUTE = 0xAD;
        private const int VK_VOLUME_DOWN = 0xAE;
        private const int VK_VOLUME_UP = 0xAF;

        private readonly LowLevelKeyboardProc _hookProc;
        private IntPtr _hookHandle;
        private volatile bool _isEnabled;
        private bool _disposed;

        public event Action<float>? VolumeStepRequested;
        public event Action? MuteToggleRequested;

        public VolumeKeyHookService()
        {
            _hookProc = HookCallback;
        }

        public void SetEnabled(bool enabled, bool forceReinstall = false)
        {
            if (_disposed) return;

            _isEnabled = enabled;

            if (!enabled)
            {
                Stop();
                return;
            }

            if (forceReinstall)
            {
                Reinstall();
            }
            else
            {
                Start();
            }
        }

        public void Start()
        {
            if (_disposed || _hookHandle != IntPtr.Zero) return;

            _isEnabled = true;
            IntPtr moduleHandle = GetModuleHandle(null);
            _hookHandle = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, moduleHandle, 0);
            if (_hookHandle == IntPtr.Zero)
            {
                Debug.WriteLine($"[VolumeKeyHookService] SetWindowsHookEx failed: {Marshal.GetLastWin32Error()}");
            }
        }

        public void Stop()
        {
            _isEnabled = false;
            if (_hookHandle != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
            }
        }

        /// <summary>
        /// Safely reinstalls the low-level keyboard hook (e.g. after Windows Lock/Unlock or UAC switch)
        /// so volume keys never silently stop working after prolonged sessions.
        /// </summary>
        public void Reinstall()
        {
            if (_disposed || !_isEnabled) return;

            if (_hookHandle != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
            }

            Start();
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && !_disposed && _isEnabled)
            {
                int msg = wParam.ToInt32();
                int vkCode = Marshal.ReadInt32(lParam);

                if (vkCode == VK_VOLUME_UP || vkCode == VK_VOLUME_DOWN || vkCode == VK_VOLUME_MUTE)
                {
                    if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                    {
                        if (vkCode == VK_VOLUME_UP)
                        {
                            var handler = VolumeStepRequested;
                            if (handler != null) ThreadPool.QueueUserWorkItem(_ => handler(0.02f));
                        }
                        else if (vkCode == VK_VOLUME_DOWN)
                        {
                            var handler = VolumeStepRequested;
                            if (handler != null) ThreadPool.QueueUserWorkItem(_ => handler(-0.02f));
                        }
                        else
                        {
                            var handler = MuteToggleRequested;
                            if (handler != null) ThreadPool.QueueUserWorkItem(_ => handler());
                        }
                    }

                    // Swallow both keydown and keyup so ShellHost/Explorer never spawns the native OSD
                    if (msg == WM_KEYDOWN || msg == WM_KEYUP || msg == WM_SYSKEYDOWN || msg == WM_SYSKEYUP)
                    {
                        return (IntPtr)1;
                    }
                }
            }

            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_hookHandle != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
            }
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string? lpModuleName);
    }
}
