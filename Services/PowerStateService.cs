using System;
using System.Runtime.InteropServices;
using DynamicIslandMedia.Models;
using Microsoft.Win32;

namespace DynamicIslandMedia.Services
{
    public sealed class PowerStateService : IDisposable
    {
        private bool _disposed;

        public event EventHandler<bool>? PowerStateChanged;

        public bool IsOnBattery { get; private set; }

        public string PowerSourceLabel => IsOnBattery ? "On Battery" : "AC Power";

        public PowerStateService()
        {
            IsOnBattery = QueryIsOnBattery();
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
        }

        public PerformanceMode ResolveEffectiveMode(PerformanceMode configured, bool autoEcoOnBattery)
        {
            if (autoEcoOnBattery && IsOnBattery)
            {
                return PerformanceMode.Eco;
            }

            return configured;
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (_disposed) return;

            bool currentOnBattery = QueryIsOnBattery();
            if (currentOnBattery != IsOnBattery)
            {
                IsOnBattery = currentOnBattery;
                PowerStateChanged?.Invoke(this, currentOnBattery);
            }
        }

        private static bool QueryIsOnBattery()
        {
            if (GetSystemPowerStatus(out SYSTEM_POWER_STATUS status))
            {
                // ACLineStatus: 0 = Offline (Battery), 1 = Online (AC), 255 = Unknown
                return status.ACLineStatus == 0;
            }

            return false;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        }

        #region Win32 P/Invoke

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public int BatteryLifeTime;
            public int BatteryFullLifeTime;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

        #endregion
    }
}
