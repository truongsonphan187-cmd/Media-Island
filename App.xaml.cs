using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using DynamicIslandMedia.Helpers;
using DynamicIslandMedia.Models;
using DynamicIslandMedia.Services;
using DynamicIslandMedia.ViewModels;

namespace DynamicIslandMedia
{
    public partial class App : Application
    {
        private const string AppMutexName = "DynamicIslandMedia_SingleInstance_Mutex";
        private const string GpuRecoverArgPrefix = "--gpu-recover=";
        private const string GpuRecoverTsArgPrefix = "--gpu-recover-ts=";
        private const int MaxGpuRecoverAttempts = 3;
        private const int GpuRecoverWindowSeconds = 120;
        private const int GpuRecoverDelayMs = 1800;

        // WPF / DirectX / DXGI render-thread & GPU-reset HRESULTs
        private const int UCEERR_RENDERTHREADFAILURE = unchecked((int)0x88980406);
        private const int MILERR_WIN32ERROR = unchecked((int)0x88980003);
        private const int D3DERR_DEVICELOST = unchecked((int)0x88760868);
        private const int D3DERR_DEVICENOTRESET = unchecked((int)0x88760869);
        private const int D3DERR_DEVICEREMOVED = unchecked((int)0x88760870);
        private const int D3DERR_DEVICEHUNG = unchecked((int)0x88760874);
        private const int DXGI_ERROR_DEVICE_REMOVED = unchecked((int)0x887A0005);
        private const int DXGI_ERROR_DEVICE_HUNG = unchecked((int)0x887A0006);
        private const int DXGI_ERROR_DEVICE_RESET = unchecked((int)0x887A0007);

        private Mutex? _appMutex;
        private bool _ownsMutex;
        private WindowsMediaService? _mediaService;
        private PowerStateService? _powerStateService;
        private SystemVolumeService? _volumeService;
        private TrayIconService? _trayIconService;
        private MainViewModel? _viewModel;
        private MainWindow? _mainWindow;
        private SettingsWindow? _settingsWindow;

        private int _gpuRecoverAttempt;
        private long _gpuRecoverWindowStartTicks;
        private int _isRecoveringFromGpuFailure;

        protected override async void OnStartup(StartupEventArgs e)
        {
            ParseGpuRecoveryArgs(e.Args, out _gpuRecoverAttempt, out _gpuRecoverWindowStartTicks);
            bool isGpuRecoveryLaunch = _gpuRecoverAttempt > 0;

            if (isGpuRecoveryLaunch)
            {
                // Give the graphics driver (e.g. nvlddmkm TDR reset) a moment to finish restarting
                // BEFORE initializing WPF D3D9Ex surfaces, and wait silently for the old mutex.
                await Task.Delay(GpuRecoverDelayMs);
                if (!TryAcquireSingleInstanceMutex(waitTimeoutMs: 6000))
                {
                    Shutdown();
                    return;
                }
            }
            else
            {
                if (!TryAcquireSingleInstanceMutex(waitTimeoutMs: 0))
                {
                    MessageBox.Show("Media Island is already running in the system tray.", "Media Island", MessageBoxButton.OK, MessageBoxImage.Information);
                    Shutdown();
                    return;
                }
            }

            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

            base.OnStartup(e);

            try
            {
                var settings = AppSettings.Load();

                _mediaService = new WindowsMediaService();
                _powerStateService = new PowerStateService();
                _volumeService = new SystemVolumeService();
                _viewModel = new MainViewModel(_mediaService, settings, _powerStateService, _volumeService);
                _mainWindow = new MainWindow(_viewModel);
                _trayIconService = new TrayIconService();

                _trayIconService.ToggleIslandRequested += () =>
                {
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (_viewModel != null)
                        {
                            _viewModel.IsMasterEnabled = !_viewModel.IsMasterEnabled;
                        }
                    });
                };

                _trayIconService.ToggleExpandRequested += () =>
                {
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (_viewModel != null && _viewModel.IsMasterEnabled && _viewModel.IsVisible)
                        {
                            _viewModel.IsExpanded = !_viewModel.IsExpanded;
                        }
                    });
                };

                _trayIconService.ResetPositionRequested += () =>
                {
                    Dispatcher.BeginInvoke(() =>
                    {
                        _viewModel?.ResetPositionToDefault();
                    });
                };

                _trayIconService.ShowSettingsRequested += () =>
                {
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (_viewModel == null) return;

                        if (_settingsWindow == null || !_settingsWindow.IsLoaded)
                        {
                            _settingsWindow = new SettingsWindow(_viewModel);
                            _settingsWindow.Closed += (s, ev) => _settingsWindow = null;
                            _settingsWindow.Show();
                        }
                        else
                        {
                            _settingsWindow.Activate();
                        }
                    });
                };

                _trayIconService.ExitRequested += () =>
                {
                    Dispatcher.BeginInvoke(() => Shutdown());
                };

                _mediaService.MediaChanged += (s, media) =>
                {
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (_trayIconService != null && _viewModel != null)
                        {
                            _trayIconService.UpdateState(media, _viewModel.IsMasterEnabled, _viewModel.IsVisible, _viewModel.IsExpanded);
                        }
                    });
                };

                _viewModel.PropertyChanged += (s, ev) =>
                {
                    if (ev.PropertyName is nameof(MainViewModel.IsMasterEnabled) or nameof(MainViewModel.IsVisible) or nameof(MainViewModel.IsExpanded))
                    {
                        Dispatcher.BeginInvoke(() =>
                        {
                            if (_trayIconService != null && _viewModel != null)
                            {
                                _trayIconService.UpdateState(_viewModel.CurrentMedia, _viewModel.IsMasterEnabled, _viewModel.IsVisible, _viewModel.IsExpanded);
                            }
                        });
                    }
                };

                _trayIconService.UpdateState(_viewModel.CurrentMedia, _viewModel.IsMasterEnabled, _viewModel.IsVisible, _viewModel.IsExpanded);

                _mainWindow.Show();

                await _mediaService.InitializeAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[App Startup Exception] {ex}");
                MessageBox.Show($"Failed to initialize Media Island: {ex.Message}", "Media Island Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            DispatcherUnhandledException -= OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException -= OnDomainUnhandledException;

            _viewModel?.FlushPendingSaves(syncStartupRegistry: false);
            _trayIconService?.Dispose();
            _viewModel?.Dispose();
            _mediaService?.Dispose();
            _powerStateService?.Dispose();
            _volumeService?.Dispose();
            IconHelper.Cleanup();
            ReleaseSingleInstanceMutex();

            base.OnExit(e);
        }

        private bool TryAcquireSingleInstanceMutex(int waitTimeoutMs)
        {
            long deadline = Environment.TickCount64 + Math.Max(0, waitTimeoutMs);
            while (true)
            {
                Mutex? candidate = null;
                try
                {
                    candidate = new Mutex(true, AppMutexName, out bool createdNew);
                    if (createdNew)
                    {
                        _appMutex = candidate;
                        _ownsMutex = true;
                        return true;
                    }

                    // If an exiting crashed instance abandoned the mutex, take ownership cleanly
                    if (waitTimeoutMs > 0)
                    {
                        int remaining = (int)Math.Clamp(deadline - Environment.TickCount64, 0, 200);
                        if (remaining > 0)
                        {
                            try
                            {
                                if (candidate.WaitOne(remaining))
                                {
                                    _appMutex = candidate;
                                    _ownsMutex = true;
                                    return true;
                                }
                            }
                            catch (AbandonedMutexException)
                            {
                                _appMutex = candidate;
                                _ownsMutex = true;
                                return true;
                            }
                        }
                    }

                    candidate.Dispose();
                    if (Environment.TickCount64 >= deadline)
                    {
                        return false;
                    }
                    Thread.Sleep(120);
                }
                catch
                {
                    candidate?.Dispose();
                    if (Environment.TickCount64 >= deadline)
                    {
                        return false;
                    }
                    Thread.Sleep(120);
                }
            }
        }

        private void ReleaseSingleInstanceMutex()
        {
            Mutex? mutex = Interlocked.Exchange(ref _appMutex, null);
            if (mutex == null) return;

            if (_ownsMutex)
            {
                _ownsMutex = false;
                try
                {
                    mutex.ReleaseMutex();
                }
                catch
                {
                    // Ignore mutex release errors on shutdown or cross-thread emergency recovery
                }
            }

            try
            {
                mutex.Dispose();
            }
            catch
            {
                // Ignore mutex dispose errors
            }
        }

        private static void ParseGpuRecoveryArgs(string[] args, out int attempt, out long windowStartTicks)
        {
            attempt = 0;
            windowStartTicks = 0;
            if (args == null || args.Length == 0) return;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i] ?? string.Empty;
                if (arg.StartsWith(GpuRecoverArgPrefix, StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(arg.AsSpan(GpuRecoverArgPrefix.Length), out int parsedAttempt) &&
                    parsedAttempt > 0)
                {
                    attempt = parsedAttempt;
                }
                else if (arg.StartsWith(GpuRecoverTsArgPrefix, StringComparison.OrdinalIgnoreCase) &&
                    long.TryParse(arg.AsSpan(GpuRecoverTsArgPrefix.Length), out long parsedTicks) &&
                    parsedTicks > 0)
                {
                    windowStartTicks = parsedTicks;
                }
            }
        }

        private static bool IsGpuRenderFailure(Exception? ex)
        {
            while (ex != null)
            {
                if (ex is COMException comEx)
                {
                    int hr = comEx.HResult;
                    if (hr == UCEERR_RENDERTHREADFAILURE ||
                        hr == MILERR_WIN32ERROR ||
                        hr == D3DERR_DEVICELOST ||
                        hr == D3DERR_DEVICENOTRESET ||
                        hr == D3DERR_DEVICEREMOVED ||
                        hr == D3DERR_DEVICEHUNG ||
                        hr == DXGI_ERROR_DEVICE_REMOVED ||
                        hr == DXGI_ERROR_DEVICE_HUNG ||
                        hr == DXGI_ERROR_DEVICE_RESET)
                    {
                        return true;
                    }
                }

                if (!string.IsNullOrEmpty(ex.Message) &&
                    (ex.Message.Contains("UCEERR_RENDERTHREADFAILURE", StringComparison.OrdinalIgnoreCase) ||
                     ex.Message.Contains("0x88980406", StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }

                if (ex is AggregateException agg)
                {
                    foreach (Exception inner in agg.InnerExceptions)
                    {
                        if (IsGpuRenderFailure(inner))
                        {
                            return true;
                        }
                    }
                }

                ex = ex.InnerException;
            }

            return false;
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            if (!IsGpuRenderFailure(e.Exception))
            {
                return;
            }

            // Swallow the exception so WPF doesn't trigger a secondary 0xc000041d callback crash
            // while we cleanly hand off to a fresh process after the GPU driver resets.
            e.Handled = true;
            RecoverFromGpuRenderFailure(e.Exception);
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex && IsGpuRenderFailure(ex))
            {
                RecoverFromGpuRenderFailure(ex);
            }
        }

        private void RecoverFromGpuRenderFailure(Exception ex)
        {
            if (Interlocked.Exchange(ref _isRecoveringFromGpuFailure, 1) != 0)
            {
                return;
            }

            Debug.WriteLine($"[App GPU Recovery] Detected WPF/GPU render failure: {ex.Message}");

            // Cleanly release system hooks, tray icon, and mutex WITHOUT touching WPF's poisoned DUCE channel
            try { _viewModel?.FlushPendingSaves(syncStartupRegistry: false); } catch { }
            try { _mainWindow?.EmergencyReleaseSystemHooks(); } catch { }
            try { _trayIconService?.Dispose(); } catch { }
            try { _viewModel?.Dispose(); } catch { }
            try { _mediaService?.Dispose(); } catch { }
            try { _powerStateService?.Dispose(); } catch { }
            try { _volumeService?.Dispose(); } catch { }
            try { IconHelper.Cleanup(); } catch { }
            ReleaseSingleInstanceMutex();

            try
            {
                long nowTicks = DateTime.UtcNow.Ticks;
                bool withinWindow = _gpuRecoverWindowStartTicks > 0 &&
                    (nowTicks - _gpuRecoverWindowStartTicks) <= TimeSpan.FromSeconds(GpuRecoverWindowSeconds).Ticks;

                int nextAttempt = withinWindow ? _gpuRecoverAttempt + 1 : 1;
                long nextWindowStart = withinWindow ? _gpuRecoverWindowStartTicks : nowTicks;

                if (nextAttempt <= MaxGpuRecoverAttempts)
                {
                    string? exePath = Environment.ProcessPath;
                    if (!string.IsNullOrEmpty(exePath))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = exePath,
                            Arguments = $"{GpuRecoverArgPrefix}{nextAttempt} {GpuRecoverTsArgPrefix}{nextWindowStart}",
                            UseShellExecute = false
                        });
                    }
                }
            }
            catch (Exception relaunchEx)
            {
                Debug.WriteLine($"[App GPU Recovery] Relaunch failed: {relaunchEx.Message}");
            }

            // Exit immediately without invoking Application.Shutdown() (which flushes the dead DUCE channel and throws again)
            Environment.Exit(0);
        }
    }
}
