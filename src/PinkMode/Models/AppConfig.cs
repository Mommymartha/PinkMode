using System;
using System.Collections.Generic;
using System.IO;

namespace PinkMode.Models
{
    public class AppConfig
    {
        public int ConfigVersion { get; set; } = 1;

        // Directories
        public string BackupRootDirectory { get; set; } = DefaultBackupRoot();

        // Wallpapers
        public string PinkWallpaperPath { get; set; } = string.Empty;
        public string WorkWallpaperPath { get; set; } = string.Empty;
        public string WallpaperStyle { get; set; } = "10"; // Fill (best for 1920x1080)
        public bool TileWallpaper { get; set; } = false;

        // Rainmeter
        public bool ManageRainmeter { get; set; } = true;
        public RainmeterSwitchStrategy RainmeterStrategy { get; set; } = RainmeterSwitchStrategy.UnloadLoad;
        public string RainmeterExePath { get; set; } = string.Empty;
        public string RainmeterIniPath { get; set; } = string.Empty;
        public string RainmeterSkinsDirectory { get; set; } = string.Empty;
        public bool ManageAllActiveSkins { get; set; } = true;
        public List<string> PinkSkinsToShow { get; set; } = new List<string>();
        public List<string> WorkSkinsToHide { get; set; } = new List<string>();

        // Wallpaper Engine (optional CLI pause/play)
        public bool ControlWallpaperEngine { get; set; } = false;
        public string WallpaperEngineExePath { get; set; } = string.Empty;

        // Desktop Icons & Shortcuts
        public bool HideAllDesktopIconsInWorkMode { get; set; } = false;
        public bool HideSelectedShortcutsInWorkMode { get; set; } = true;
        public List<string> ShortcutsToHideInWorkMode { get; set; } = new List<string>();
        public List<string> CustomIconDirectories { get; set; } = new List<string>();

        // Optional CLSID desktop icons (This PC & Recycle Bin)
        public bool ApplyCustomSystemIcons { get; set; } = false;
        public string PinkThisPcIconPath { get; set; } = string.Empty;
        public string PinkRecycleBinEmptyIconPath { get; set; } = string.Empty;
        public string PinkRecycleBinFullIconPath { get; set; } = string.Empty;
        public string WorkThisPcIconPath { get; set; } = string.Empty;
        public string WorkRecycleBinEmptyIconPath { get; set; } = string.Empty;
        public string WorkRecycleBinFullIconPath { get; set; } = string.Empty;

        // Windows Appearance (Personalize registry)
        public bool ApplyThemeMode { get; set; } = true;
        public bool PinkUseDarkMode { get; set; } = true;
        public bool WorkUseDarkMode { get; set; } = false;
        public bool ApplyTransparency { get; set; } = true;
        public bool PinkEnableTransparency { get; set; } = true;
        public bool WorkEnableTransparency { get; set; } = false;

        // Partially supported: Taskbar Accent Color tint
        public bool ApplyTaskbarAccent { get; set; } = false;
        public bool PinkShowAccentOnTaskbar { get; set; } = true;
        public bool WorkShowAccentOnTaskbar { get; set; } = false;
        public string PinkAccentColorHex { get; set; } = "#FF4D94";
        public string WorkAccentColorHex { get; set; } = "#3F4C5A";

        // Partially supported: Mouse Cursor Scheme (opt-in only)
        public bool ApplyCursorScheme { get; set; } = false;
        public string PinkCursorSchemeName { get; set; } = string.Empty;
        public string WorkCursorSchemeName { get; set; } = "Windows Default";
        public Dictionary<string, string> PinkCursorFiles { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> WorkCursorFiles { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Startup & App UI
        public bool LaunchWithWindows { get; set; } = false;
        public StartupRestoreMode StartupRestoreMode { get; set; } = StartupRestoreMode.DoNotAutoSwitch;
        public string AppAccentHex { get; set; } = "#FF4D94";
        public string AppAccentName { get; set; } = "Luxury Rose";
        public bool ConfirmBeforeSwitching { get; set; } = false;
        public bool AutoBackupBeforeEverySwitch { get; set; } = true;
        public bool BackupRainmeterSkinsFolder { get; set; } = true;
        public bool BackupCustomIconFolders { get; set; } = true;
        public bool BackupWallpapers { get; set; } = true;

        public static string DefaultBackupRoot()
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(profile, "PinkMode");
        }
    }
}
