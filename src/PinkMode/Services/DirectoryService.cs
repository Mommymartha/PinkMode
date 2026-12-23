using System;
using System.Diagnostics;
using System.IO;

namespace PinkMode.Services
{
    public class DirectoryService
    {
        public string RootDirectory { get; private set; }

        public string BackupsDirectory { get { return Path.Combine(RootDirectory, "Backups"); } }
        public string OriginalBackupsDirectory { get { return Path.Combine(BackupsDirectory, "Original"); } }
        public string PinkBackupsDirectory { get { return Path.Combine(BackupsDirectory, "PinkMode"); } }
        public string WorkBackupsDirectory { get { return Path.Combine(BackupsDirectory, "WorkMode"); } }
        public string SnapshotsDirectory { get { return Path.Combine(BackupsDirectory, "Snapshots"); } }
        public string AutoBackupsDirectory { get { return Path.Combine(BackupsDirectory, "Auto"); } }
        public string WallpapersDirectory { get { return Path.Combine(RootDirectory, "Wallpapers"); } }
        public string IconsDirectory { get { return Path.Combine(RootDirectory, "Icons"); } }
        public string RainmeterDirectory { get { return Path.Combine(RootDirectory, "Rainmeter"); } }
        public string ConfigDirectory { get { return Path.Combine(RootDirectory, "Config"); } }
        public string LogsDirectory { get { return Path.Combine(RootDirectory, "Logs"); } }
        public string RecoveryDirectory { get { return Path.Combine(RootDirectory, "Recovery"); } }

        public string ConfigFilePath { get { return Path.Combine(ConfigDirectory, "config.json"); } }
        public string StateFilePath { get { return Path.Combine(ConfigDirectory, "state.json"); } }
        public string PendingTransactionPath { get { return Path.Combine(RecoveryDirectory, "pending-transaction.json"); } }

        public DirectoryService(string rootDirectory)
        {
            RootDirectory = string.IsNullOrWhiteSpace(rootDirectory)
                ? Models.AppConfig.DefaultBackupRoot()
                : Path.GetFullPath(rootDirectory);
            EnsureStructure();
        }

        public void UpdateRoot(string newRootDirectory)
        {
            if (string.IsNullOrWhiteSpace(newRootDirectory))
            {
                throw new ArgumentException("Backup root directory cannot be empty.", nameof(newRootDirectory));
            }
            RootDirectory = Path.GetFullPath(newRootDirectory);
            EnsureStructure();
        }

        public void EnsureStructure()
        {
            string[] dirs =
            {
                RootDirectory,
                BackupsDirectory,
                OriginalBackupsDirectory,
                PinkBackupsDirectory,
                WorkBackupsDirectory,
                SnapshotsDirectory,
                AutoBackupsDirectory,
                WallpapersDirectory,
                IconsDirectory,
                RainmeterDirectory,
                ConfigDirectory,
                LogsDirectory,
                RecoveryDirectory
            };

            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
            }
        }

        public void OpenInExplorer(string directoryPath)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                directoryPath = BackupsDirectory;
            }
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "\"" + directoryPath + "\"",
                UseShellExecute = true
            });
        }
    }
}
