using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using PinkMode.Models;

namespace PinkMode.Services
{
    public interface ILogger
    {
        ObservableCollection<LogEntry> Entries { get; }
        void Log(LogLevel level, string category, string message);
        void Info(string category, string message);
        void Success(string category, string message);
        void Warn(string category, string message);
        void Error(string category, string message);
        string CurrentLogFilePath { get; }
    }

    public interface IClockProvider
    {
        DateTime UtcNow { get; }
        DateTime LocalNow { get; }
    }

    public interface ISystemAppearanceService
    {
        CapturedSystemState CaptureCurrentState(AppConfig config);
        string GetWallpaperPath();
        bool SetWallpaper(string path, string style, bool tile, out string error);
        bool GetDesktopIconsHidden(out bool isHidden);
        bool SetDesktopIconsHidden(bool hide, out string error);
        List<DesktopShortcutItem> GetDesktopShortcuts();
        bool SetShortcutHidden(string fullPath, bool hide, out bool previousHidden, out string error);
        bool SetThemeMode(bool useDarkMode, out string error);
        bool SetTransparency(bool enable, out string error);
        bool SetTaskbarAccent(bool showOnTaskbar, string colorHex, out string error);
        bool ApplyCursorScheme(string schemeName, Dictionary<string, string> cursorFiles, out string error);
        bool ApplySystemIcons(string thisPcIcon, string recycleEmptyIcon, string recycleFullIcon, out string error);
        bool RestoreSystemIcons(ClsidIconSnapshot snapshot, out string error);
        void RefreshShellIcons();
    }

    public interface IRainmeterService
    {
        RainmeterDetectionResult Detect(AppConfig config);
        bool IsRunning();
        List<string> ParseActiveSkinsFromIni(string iniPath);
        List<RainmeterSkinInfo> EnumerateInstalledSkins(string skinsDirectory, IEnumerable<string> activeConfigs);
        bool Launch(string exePath, int timeoutMs, out string error);
        bool Quit(string exePath, int timeoutMs, out string error);
        bool HideSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount);
        bool ShowSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount);
        bool DeactivateSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount);
        bool ActivateSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount);
    }

    public interface IWallpaperEngineService
    {
        bool IsRunning(out string exePath);
        bool Pause(string exePath, out string error);
        bool Resume(string exePath, out string error);
    }

    public interface IStartupService
    {
        bool IsEnabled();
        bool Enable(string executablePath, out string error);
        bool Disable(out string error);
    }
}
