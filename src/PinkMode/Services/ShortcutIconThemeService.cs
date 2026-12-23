using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using PinkMode.Helpers;
using PinkMode.Models;

namespace PinkMode.Services
{
    public class ShortcutIconBackupEntry
    {
        public string ShortcutPath { get; set; } = string.Empty;
        public string OriginalIconLocation { get; set; } = string.Empty;
        public string AppliedPinkIconPath { get; set; } = string.Empty;
    }

    /// <summary>
    /// Safely backs up and applies matching pink .ico icons to desktop .lnk shortcuts using Windows Shell COM (WScript.Shell).
    /// Never modifies folders, PDFs, or shortcuts without a coordinated matching pink icon.
    /// </summary>
    public class ShortcutIconThemeService
    {
        private readonly DirectoryService _directories;
        private readonly ILogger _logger;
        private readonly ISystemAppearanceService _appearance;

        private string BackupFilePath
        {
            get { return Path.Combine(_directories.BackupsDirectory, "DesktopShortcutIcons.json"); }
        }

        private static readonly Dictionary<string, string> KnownIconMatches = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Google Chrome.lnk", "Chrome.ico" },
            { "Visual Studio Code.lnk", "VS_Code.ico" },
            { "Discord.lnk", "Discord.ico" },
            { "Spotify.lnk", "Spotify.ico" },
            { "Control Panel.lnk", "Control_Panel.ico" }
        };

        public ShortcutIconThemeService(DirectoryService directories, ILogger logger, ISystemAppearanceService appearance)
        {
            _directories = directories;
            _logger = logger;
            _appearance = appearance;
        }

        public int ApplyMatchingPinkIcons(string pinkIconsFolder, out string message)
        {
            if (string.IsNullOrWhiteSpace(pinkIconsFolder) || !Directory.Exists(pinkIconsFolder))
            {
                message = "Pink Icons folder not found: " + pinkIconsFolder;
                return 0;
            }

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!Directory.Exists(desktop))
            {
                message = "Desktop folder not found.";
                return 0;
            }

            var backups = LoadBackupEntries();
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                message = "Windows Script Host COM interface is unavailable.";
                return 0;
            }

            object shell = Activator.CreateInstance(shellType);
            int applied = 0;

            try
            {
                foreach (var kv in KnownIconMatches)
                {
                    string lnkPath = Path.Combine(desktop, kv.Key);
                    string icoPath = Path.Combine(pinkIconsFolder, kv.Value);
                    if (!File.Exists(lnkPath) || !File.Exists(icoPath)) continue;

                    dynamic shortcut = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                    string currentIcon = (string)shortcut.IconLocation ?? string.Empty;

                    // Only save original icon the first time (never overwrite original backup with pink!)
                    if (!backups.Any(b => string.Equals(b.ShortcutPath, lnkPath, StringComparison.OrdinalIgnoreCase)))
                    {
                        backups.Add(new ShortcutIconBackupEntry
                        {
                            ShortcutPath = lnkPath,
                            OriginalIconLocation = currentIcon,
                            AppliedPinkIconPath = icoPath
                        });
                    }

                    shortcut.IconLocation = icoPath + ",0";
                    shortcut.Save();
                    applied++;
                    _logger.Info("ShortcutIcons", "Applied " + kv.Value + " to " + kv.Key);
                }

                SaveBackupEntries(backups);
                if (applied > 0)
                {
                    _appearance.RefreshShellIcons();
                }

                message = applied > 0
                    ? "Applied coordinated pink icons to " + applied + " matching desktop shortcut(s) (originals backed up)."
                    : "No matching desktop shortcuts found for available Pink Icons.";
                return applied;
            }
            catch (Exception ex)
            {
                message = "Could not apply shortcut icons: " + ex.Message;
                _logger.Error("ShortcutIcons", message);
                return applied;
            }
            finally
            {
                try { Marshal.ReleaseComObject(shell); } catch { }
            }
        }

        public int RestoreOriginalIcons(out string message)
        {
            var backups = LoadBackupEntries();
            if (backups.Count == 0)
            {
                message = "No backed-up shortcut icon changes found.";
                return 0;
            }

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                message = "Windows Script Host COM interface is unavailable.";
                return 0;
            }

            object shell = Activator.CreateInstance(shellType);
            int restored = 0;

            try
            {
                foreach (var entry in backups)
                {
                    if (!File.Exists(entry.ShortcutPath)) continue;
                    dynamic shortcut = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { entry.ShortcutPath });
                    shortcut.IconLocation = entry.OriginalIconLocation ?? ",0";
                    shortcut.Save();
                    restored++;
                }

                if (restored > 0)
                {
                    _appearance.RefreshShellIcons();
                }

                message = "Restored original icons on " + restored + " desktop shortcut(s).";
                _logger.Success("ShortcutIcons", message);
                return restored;
            }
            catch (Exception ex)
            {
                message = "Could not restore shortcut icons: " + ex.Message;
                _logger.Error("ShortcutIcons", message);
                return restored;
            }
            finally
            {
                try { Marshal.ReleaseComObject(shell); } catch { }
            }
        }

        private List<ShortcutIconBackupEntry> LoadBackupEntries()
        {
            if (!File.Exists(BackupFilePath)) return new List<ShortcutIconBackupEntry>();
            try
            {
                return JsonHelper.LoadFromFile<List<ShortcutIconBackupEntry>>(BackupFilePath) ?? new List<ShortcutIconBackupEntry>();
            }
            catch
            {
                return new List<ShortcutIconBackupEntry>();
            }
        }

        private void SaveBackupEntries(List<ShortcutIconBackupEntry> entries)
        {
            JsonHelper.SaveToFile(BackupFilePath, entries);
        }
    }
}
