using System.Collections.Generic;

namespace PinkMode.Models
{
    public class AppState
    {
        public DesktopMode CurrentMode { get; set; } = DesktopMode.Unknown;
        /// <summary>
        /// UTC timestamp of the Windows boot session in which CurrentMode was set.
        /// If a reboot occurs, PinkMode defaults back to Normal (Work) Mode automatically.
        /// </summary>
        public string SessionBootUtc { get; set; } = string.Empty;
        public string LastSuccessfulSwitchUtc { get; set; } = string.Empty;
        public string LastSwitchDirection { get; set; } = string.Empty;
        public long LastSwitchDurationMs { get; set; } = 0;
        public int TotalSwitches { get; set; } = 0;

        public bool OriginalBaselineCreated { get; set; } = false;
        public string OriginalBaselineBackupId { get; set; } = string.Empty;
        public string LastBackupId { get; set; } = string.Empty;
        public string LastBackupUtc { get; set; } = string.Empty;
        public string LastAutoPreSwitchBackupId { get; set; } = string.Empty;
        public string LastPinkBackupId { get; set; } = string.Empty;
        public string LastWorkBackupId { get; set; } = string.Empty;

        /// <summary>
        /// Skins known to be active right before Work Mode unloaded/hid them, so Pink Mode can restore them verbatim.
        /// </summary>
        public List<string> LastActiveRainmeterSkins { get; set; } = new List<string>();

        /// <summary>
        /// Tracks whether PinkMode paused Wallpaper Engine so it can resume symmetrically.
        /// </summary>
        public bool WallpaperEnginePausedByApp { get; set; } = false;

        /// <summary>
        /// Tracks original Hidden attributes for desktop shortcuts modified by Work Mode.
        /// </summary>
        public List<DesktopShortcutSnapshot> LastDesktopShortcutStates { get; set; } = new List<DesktopShortcutSnapshot>();
    }
}
