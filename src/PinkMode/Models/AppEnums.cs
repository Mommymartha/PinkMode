namespace PinkMode.Models
{
    public enum DesktopMode
    {
        Unknown = 0,
        Pink = 1,
        Work = 2,
        Original = 3
    }

    public enum RainmeterSwitchStrategy
    {
        /// <summary>
        /// Sends !Hide / !Show bangs. Keeps Rainmeter running, preserves widget positions, Active=1, and HWiNFO polling.
        /// </summary>
        HideShow = 0,

        /// <summary>
        /// Sends !DeactivateConfig / !ActivateConfig bangs. Unloads skins in Work Mode and reloads saved skin list in Pink Mode.
        /// </summary>
        UnloadLoad = 1,

        /// <summary>
        /// Cleanly sends !Quit in Work Mode (flushes positions/Active=1 to Rainmeter.ini) and relaunches Rainmeter.exe in Pink Mode.
        /// </summary>
        StopStart = 2
    }

    public enum BackupCategory
    {
        Original = 0,
        PinkMode = 1,
        WorkMode = 2,
        Snapshot = 3,
        AutoPreSwitch = 4
    }

    public enum StartupRestoreMode
    {
        DoNotAutoSwitch = 0,
        LastActiveMode = 1,
        PinkMode = 2,
        WorkMode = 3
    }

    public enum SupportLevel
    {
        Supported = 0,
        PartiallySupported = 1,
        UnsupportedManual = 2
    }

    public enum StepStatus
    {
        Pending = 0,
        Running = 1,
        Succeeded = 2,
        Warning = 3,
        Skipped = 4,
        Failed = 5,
        RolledBack = 6
    }

    public enum LogLevel
    {
        Info = 0,
        Warning = 1,
        Error = 2,
        Success = 3
    }
}
