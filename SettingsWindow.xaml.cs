using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using DynamicIslandMedia.ViewModels;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace DynamicIslandMedia
{
    public partial class SettingsWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private bool _flushedOnClose;

        public SettingsWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            DataContext = _viewModel;
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.ResetAllSettingsToDefault();
        }

        private void DoneButton_Click(object sender, RoutedEventArgs e)
        {
            FlushOnce();
            Close();
        }

        private void Window_Closing(object? sender, CancelEventArgs e)
        {
            FlushOnce();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        }

        private void FlushOnce()
        {
            if (_flushedOnClose)
            {
                return;
            }

            _flushedOnClose = true;
            _viewModel.FlushPendingSaves(syncStartupRegistry: true);
        }
    }
}
