using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using PinkMode.Models;

namespace PinkMode.Services
{
    public class SystemClockProvider : IClockProvider
    {
        public DateTime UtcNow { get { return DateTime.UtcNow; } }
        public DateTime LocalNow { get { return DateTime.Now; } }
    }

    public class LoggerService : ILogger
    {
        private readonly object _lock = new object();
        private readonly string _logsDirectory;
        private readonly IClockProvider _clock;
        private readonly int _maxUiEntries;

        public ObservableCollection<LogEntry> Entries { get; } = new ObservableCollection<LogEntry>();

        public string CurrentLogFilePath
        {
            get
            {
                string fileName = "pinkmode-" + _clock.LocalNow.ToString("yyyy-MM-dd") + ".log";
                return Path.Combine(_logsDirectory, fileName);
            }
        }

        public LoggerService(string logsDirectory, IClockProvider clock = null, int maxUiEntries = 500)
        {
            _logsDirectory = logsDirectory;
            _clock = clock ?? new SystemClockProvider();
            _maxUiEntries = maxUiEntries;

            try
            {
                if (!Directory.Exists(_logsDirectory))
                {
                    Directory.CreateDirectory(_logsDirectory);
                }
            }
            catch
            {
                // Logging should never crash app startup.
            }
        }

        public void Info(string category, string message) { Log(LogLevel.Info, category, message); }
        public void Success(string category, string message) { Log(LogLevel.Success, category, message); }
        public void Warn(string category, string message) { Log(LogLevel.Warning, category, message); }
        public void Error(string category, string message) { Log(LogLevel.Error, category, message); }

        public void Log(LogLevel level, string category, string message)
        {
            var entry = new LogEntry
            {
                Timestamp = _clock.LocalNow.ToString("yyyy-MM-dd HH:mm:ss"),
                Level = level,
                Category = string.IsNullOrWhiteSpace(category) ? "App" : category,
                Message = message ?? string.Empty
            };

            string line = string.Format("[{0}] [{1,-7}] [{2}] {3}{4}",
                entry.Timestamp, entry.Level.ToString().ToUpperInvariant(), entry.Category, entry.Message, Environment.NewLine);

            lock (_lock)
            {
                try
                {
                    if (!Directory.Exists(_logsDirectory))
                    {
                        Directory.CreateDirectory(_logsDirectory);
                    }
                    File.AppendAllText(CurrentLogFilePath, line, new UTF8Encoding(false));
                }
                catch
                {
                    // Swallow IO errors during logging to stay resilient.
                }
            }

            Action appendAction = () =>
            {
                Entries.Insert(0, entry);
                while (Entries.Count > _maxUiEntries)
                {
                    Entries.RemoveAt(Entries.Count - 1);
                }
            };

            if (Application.Current != null && Application.Current.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
            {
                Application.Current.Dispatcher.BeginInvoke(appendAction);
            }
            else
            {
                appendAction();
            }
        }
    }
}
