using System;
using Microsoft.Win32;

namespace DynamicIslandMedia.Services
{
    public sealed class WindowsThemeService : IDisposable
    {
        private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        private bool _isLightTheme;
        private bool _disposed;

        public event EventHandler<bool>? LightThemeChanged;

        public bool IsLightTheme => _isLightTheme;

        public WindowsThemeService()
        {
            _isLightTheme = ReadSystemLightTheme();
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (_disposed) return;

            if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)
            {
                bool current = ReadSystemLightTheme();
                if (current != _isLightTheme)
                {
                    _isLightTheme = current;
                    LightThemeChanged?.Invoke(this, _isLightTheme);
                }
            }
        }

        private static bool ReadSystemLightTheme()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath, writable: false);
                if (key != null)
                {
                    object? systemVal = key.GetValue("SystemUsesLightTheme");
                    if (systemVal is int sysInt)
                    {
                        return sysInt != 0;
                    }

                    object? appVal = key.GetValue("AppsUseLightTheme");
                    if (appVal is int appInt)
                    {
                        return appInt != 0;
                    }
                }
            }
            catch
            {
                // Default to dark theme if registry lookup fails
            }

            return false;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        }
    }
}
