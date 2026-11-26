using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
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
        private Mutex? _appMutex;
        private WindowsMediaService? _mediaService;
        private PowerStateService? _powerStateService;
        private SystemVolumeService? _volumeService;
        private TrayIconService? _trayIconService;
        private MainViewModel? _viewModel;
        private MainWindow? _mainWindow;
        private SettingsWindow? _settingsWindow;

        protected override async void OnStartup(StartupEventArgs e)
        {
            _appMutex = new Mutex(true, AppMutexName, out bool createdNew);
            if (!createdNew)
            {
                MessageBox.Show("Media Island is already running in the system tray.", "Media Island", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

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
            _viewModel?.FlushPendingSaves(syncStartupRegistry: false);
            _trayIconService?.Dispose();
            _viewModel?.Dispose();
            _mediaService?.Dispose();
            _powerStateService?.Dispose();
            _volumeService?.Dispose();
            IconHelper.Cleanup();

            if (_appMutex != null)
            {
                try
                {
                    _appMutex.ReleaseMutex();
                }
                catch
                {
                    // Ignore mutex release errors on app exit
                }
                _appMutex.Dispose();
            }

            base.OnExit(e);
        }
    }
}
