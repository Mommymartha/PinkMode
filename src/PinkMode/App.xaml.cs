using System;
using System.Linq;
using System.Windows;
using PinkMode.Models;
using PinkMode.Services;
using PinkMode.ViewModels;

namespace PinkMode
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Fast headless CLI mode for Rainmeter Music Player controls (zero window flash!)
            if (e.Args != null && e.Args.Length > 0)
            {
                string first = (e.Args[0] ?? string.Empty).Trim().ToLowerInvariant();
                if (first == "--media-playpause" || first == "--media-next" || first == "--media-prev" || first == "--media-sync")
                {
                    var dirs = new DirectoryService(AppConfig.DefaultBackupRoot());
                    var logger = new LoggerService(dirs.LogsDirectory);
                    var cfg = new ConfigService(dirs, logger).LoadConfig();
                    var media = new MediaBridgeService(logger);

                    if (first == "--media-playpause") media.ExecuteMediaCommand("playpause");
                    else if (first == "--media-next") media.ExecuteMediaCommand("next");
                    else if (first == "--media-prev") media.ExecuteMediaCommand("prev");

                    // Brief settle then refresh media.txt + cover.png immediately
                    if (first != "--media-sync") System.Threading.Thread.Sleep(220);
                    media.QueryAndSync(cfg);
                    Shutdown(0);
                    return;
                }
            }

            // Global safety net so unexpected UI exceptions show a friendly message instead of crashing silently
            DispatcherUnhandledException += (sender, args) =>
            {
                MessageBox.Show(
                    "PinkMode encountered an unexpected error:\n\n" + args.Exception.Message +
                    "\n\nYour customization files and backups remain completely safe.",
                    "PinkMode Safety Notice",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                args.Handled = true;
            };

            bool isStartupLaunch = e.Args != null && e.Args.Any(a => string.Equals(a, "--startup", StringComparison.OrdinalIgnoreCase));

            var mainWindow = new MainWindow
            {
                DataContext = new MainViewModel(isStartupLaunch)
            };
            MainWindow = mainWindow;
            mainWindow.Show();
        }
    }
}
