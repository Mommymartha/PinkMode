using System;
using System.Windows;
using System.Windows.Interop;
using PinkMode.Services;

namespace PinkMode
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            SourceInitialized += OnSourceInitialized;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                int dark = 1;
                WindowsInterop.DwmSetWindowAttribute(hwnd, WindowsInterop.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int rounded = WindowsInterop.DWMWCP_ROUND;
                WindowsInterop.DwmSetWindowAttribute(hwnd, WindowsInterop.DWMWA_WINDOW_CORNER_PREFERENCE, ref rounded, sizeof(int));
            }
            catch
            {
                // Graceful no-op on older builds
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
