using System.Collections.Generic;

namespace PinkMode.Models
{
    public class BackupManifest
    {
        public string BackupId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public BackupCategory Category { get; set; } = BackupCategory.Snapshot;
        public DesktopMode ModeAtCapture { get; set; } = DesktopMode.Unknown;
        public string CreatedUtc { get; set; } = string.Empty;
        public string AppVersion { get; set; } = "1.0.0.0";
        public string FolderPath { get; set; } = string.Empty;
        public CapturedSystemState SystemState { get; set; } = new CapturedSystemState();
        public List<BackupFileEntry> Files { get; set; } = new List<BackupFileEntry>();
        public long TotalSizeBytes { get; set; } = 0;

        // UI helper fields (not strictly required in manifest)
        public bool IsValid { get; set; } = true;
        public string ValidationSummary { get; set; } = "Valid";
    }

    public class BackupFileEntry
    {
        public string LogicalType { get; set; } = string.Empty; // Wallpaper, RainmeterIni, RainmeterSkin, Icon, Config
        public string OriginalPath { get; set; } = string.Empty;
        public string RelativeBackupPath { get; set; } = string.Empty;
        public string Sha256 { get; set; } = string.Empty;
        public long SizeBytes { get; set; } = 0;
    }

    public class CapturedSystemState
    {
        public string WallpaperPath { get; set; } = string.Empty;
        public string WallpaperStyle { get; set; } = "10";
        public string TileWallpaper { get; set; } = "0";
        public bool? DesktopIconsHidden { get; set; }
        public int? SystemUsesLightTheme { get; set; }
        public int? AppsUseLightTheme { get; set; }
        public int? EnableTransparency { get; set; }
        public int? ColorPrevalence { get; set; }
        public int? DwmAccentColor { get; set; }
        public int? DwmColorizationColor { get; set; }
        public string ExplorerAccentPaletteBase64 { get; set; } = string.Empty;
        public int? ExplorerAccentColorMenu { get; set; }
        public int? ExplorerStartColorMenu { get; set; }
        public bool RainmeterWasRunning { get; set; }
        public string RainmeterExePath { get; set; } = string.Empty;
        public string RainmeterIniPath { get; set; } = string.Empty;
        public List<string> ActiveRainmeterSkins { get; set; } = new List<string>();
        public CursorSchemeSnapshot CursorScheme { get; set; } = new CursorSchemeSnapshot();
        public ClsidIconSnapshot SystemIcons { get; set; } = new ClsidIconSnapshot();
        public List<DesktopShortcutSnapshot> DesktopShortcuts { get; set; } = new List<DesktopShortcutSnapshot>();
    }

    public class CursorSchemeSnapshot
    {
        public string SchemeName { get; set; } = string.Empty;
        public Dictionary<string, string> Values { get; set; } = new Dictionary<string, string>();
    }

    public class ClsidIconSnapshot
    {
        public string ThisPcDefaultIcon { get; set; } = string.Empty;
        public bool ThisPcKeyExisted { get; set; }
        public string RecycleBinDefaultIcon { get; set; } = string.Empty;
        public string RecycleBinEmptyIcon { get; set; } = string.Empty;
        public string RecycleBinFullIcon { get; set; } = string.Empty;
        public bool RecycleBinKeyExisted { get; set; }
    }

    public class DesktopShortcutSnapshot
    {
        public string FullPath { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public bool WasHidden { get; set; }
    }

    public class PendingTransaction
    {
        public string TransactionId { get; set; } = string.Empty;
        public DesktopMode TargetMode { get; set; } = DesktopMode.Unknown;
        public DesktopMode PreviousMode { get; set; } = DesktopMode.Unknown;
        public string PreSwitchBackupId { get; set; } = string.Empty;
        public string StartedUtc { get; set; } = string.Empty;
        public List<string> CompletedSteps { get; set; } = new List<string>();
        public string Status { get; set; } = "InProgress";
    }

    public class BackupValidationResult
    {
        public bool IsValid { get; set; }
        public string BackupId { get; set; } = string.Empty;
        public int CheckedFiles { get; set; }
        public int MissingFiles { get; set; }
        public int CorruptedFiles { get; set; }
        public List<string> Issues { get; set; } = new List<string>();
        public string Summary { get; set; } = string.Empty;
    }
}
