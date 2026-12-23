using System.Collections.Generic;
using PinkMode.Helpers;

namespace PinkMode.Models
{
    public class SwitchStepResult : ObservableObject
    {
        private StepStatus _status;
        private string _detail = string.Empty;

        public string Name { get; set; } = string.Empty;

        public StepStatus Status
        {
            get { return _status; }
            set { SetProperty(ref _status, value); }
        }

        public string Detail
        {
            get { return _detail; }
            set { SetProperty(ref _detail, value); }
        }
    }

    public class SwitchResult
    {
        public bool Success { get; set; }
        public bool HadWarnings { get; set; }
        public bool RolledBack { get; set; }
        public DesktopMode TargetMode { get; set; }
        public DesktopMode ResultingMode { get; set; }
        public string BackupIdCreated { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public long DurationMs { get; set; }
        public List<SwitchStepResult> Steps { get; set; } = new List<SwitchStepResult>();
    }

    public class RainmeterDetectionResult
    {
        public bool IsInstalled { get; set; }
        public bool IsRunning { get; set; }
        public string ExePath { get; set; } = string.Empty;
        public string IniPath { get; set; } = string.Empty;
        public string SkinsDirectory { get; set; } = string.Empty;
        public string DetectionSource { get; set; } = "Not detected";
        public List<RainmeterSkinInfo> ActiveSkins { get; set; } = new List<RainmeterSkinInfo>();
        public List<RainmeterSkinInfo> InstalledSkins { get; set; } = new List<RainmeterSkinInfo>();
    }

    public class RainmeterSkinInfo : ObservableObject
    {
        private bool _showInPink = true;
        private bool _hideInWork = true;

        public string ConfigName { get; set; } = string.Empty; // e.g., "PinkClock\\Clock"
        public string IniFileName { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public bool IsCurrentlyActive { get; set; }
        public bool FileExists { get; set; }

        public bool ShowInPink
        {
            get { return _showInPink; }
            set { SetProperty(ref _showInPink, value); }
        }

        public bool HideInWork
        {
            get { return _hideInWork; }
            set { SetProperty(ref _hideInWork, value); }
        }
    }

    public class DesktopShortcutItem : ObservableObject
    {
        private bool _hideInWorkMode;

        public string FileName { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public bool IsCurrentlyHidden { get; set; }

        public bool HideInWorkMode
        {
            get { return _hideInWorkMode; }
            set { SetProperty(ref _hideInWorkMode, value); }
        }
    }

    public class FeatureLimitationItem
    {
        public string Feature { get; set; } = string.Empty;
        public SupportLevel Level { get; set; }
        public string LevelText { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
    }

    public class LogEntry
    {
        public string Timestamp { get; set; } = string.Empty;
        public LogLevel Level { get; set; }
        public string Category { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class AccentPreset
    {
        public string Name { get; set; } = string.Empty;
        public string Hex { get; set; } = string.Empty;
        public string SoftHex { get; set; } = string.Empty;
        public string GlowHex { get; set; } = string.Empty;
    }
}
