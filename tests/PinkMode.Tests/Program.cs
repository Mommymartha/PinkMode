using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using PinkMode.Helpers;
using PinkMode.Models;
using PinkMode.Services;

namespace PinkMode.Tests
{
    internal class FakeSystemAppearance : ISystemAppearanceService
    {
        public string CurrentWallpaper { get; set; } = string.Empty;
        public string WallpaperStyle { get; set; } = "10";
        public bool TileWallpaper { get; set; }
        public bool DesktopIconsHidden { get; set; }
        public bool DarkMode { get; set; } = true;
        public bool Transparency { get; set; } = true;
        public bool TaskbarAccent { get; set; }
        public bool FailNextWallpaper { get; set; }
        public string RainmeterExePath { get; set; } = string.Empty;
        public string RainmeterIniPath { get; set; } = string.Empty;
        public List<string> ActiveSkins { get; set; } = new List<string>();
        public bool RainmeterRunning { get; set; }
        public Dictionary<string, bool> ShortcutHiddenMap { get; } = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        public int ApplySystemIconsCalls { get; private set; }
        public int RestoreSystemIconsCalls { get; private set; }
        public ClsidIconSnapshot LastRestoredIcons { get; private set; }
        public ClsidIconSnapshot CurrentSystemIcons { get; set; } = new ClsidIconSnapshot
        {
            ThisPcKeyExisted = true,
            ThisPcDefaultIcon = @"C:\Windows\System32\imageres.dll,-109",
            RecycleBinKeyExisted = true,
            RecycleBinDefaultIcon = @"C:\Windows\System32\imageres.dll,-54",
            RecycleBinEmptyIcon = @"C:\Windows\System32\imageres.dll,-55",
            RecycleBinFullIcon = @"C:\Windows\System32\imageres.dll,-54"
        };

        public CapturedSystemState CaptureCurrentState(AppConfig config)
        {
            return new CapturedSystemState
            {
                WallpaperPath = CurrentWallpaper,
                WallpaperStyle = WallpaperStyle,
                TileWallpaper = TileWallpaper ? "1" : "0",
                DesktopIconsHidden = DesktopIconsHidden,
                SystemUsesLightTheme = DarkMode ? 0 : 1,
                AppsUseLightTheme = DarkMode ? 0 : 1,
                EnableTransparency = Transparency ? 1 : 0,
                ColorPrevalence = TaskbarAccent ? 1 : 0,
                RainmeterWasRunning = RainmeterRunning,
                RainmeterExePath = RainmeterExePath,
                RainmeterIniPath = RainmeterIniPath,
                ActiveRainmeterSkins = ActiveSkins.ToList(),
                SystemIcons = CurrentSystemIcons,
                DesktopShortcuts = ShortcutHiddenMap.Select(kv => new DesktopShortcutSnapshot
                {
                    FullPath = kv.Key,
                    FileName = Path.GetFileName(kv.Key),
                    WasHidden = kv.Value
                }).ToList()
            };
        }

        public string GetWallpaperPath() { return CurrentWallpaper; }

        public bool SetWallpaper(string path, string style, bool tile, out string error)
        {
            if (FailNextWallpaper)
            {
                FailNextWallpaper = false;
                error = "Simulated wallpaper failure.";
                return false;
            }
            if (!File.Exists(path))
            {
                error = "Wallpaper file missing: " + path;
                return false;
            }
            CurrentWallpaper = Path.GetFullPath(path);
            WallpaperStyle = style;
            TileWallpaper = tile;
            error = string.Empty;
            return true;
        }

        public bool GetDesktopIconsHidden(out bool isHidden)
        {
            isHidden = DesktopIconsHidden;
            return true;
        }

        public bool SetDesktopIconsHidden(bool hide, out string error)
        {
            DesktopIconsHidden = hide;
            error = string.Empty;
            return true;
        }

        public List<DesktopShortcutItem> GetDesktopShortcuts()
        {
            return ShortcutHiddenMap.Select(kv => new DesktopShortcutItem
            {
                FullPath = kv.Key,
                FileName = Path.GetFileName(kv.Key),
                IsCurrentlyHidden = kv.Value
            }).ToList();
        }

        public bool SetShortcutHidden(string fullPath, bool hide, out bool previousHidden, out string error)
        {
            string ext = Path.GetExtension(fullPath);
            if (!string.Equals(ext, ".lnk", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(ext, ".url", StringComparison.OrdinalIgnoreCase))
            {
                previousHidden = false;
                error = "Refused non-shortcut file";
                return false;
            }
            previousHidden = ShortcutHiddenMap.ContainsKey(fullPath) && ShortcutHiddenMap[fullPath];
            ShortcutHiddenMap[fullPath] = hide;
            error = string.Empty;
            return true;
        }

        public bool SetThemeMode(bool useDarkMode, out string error) { DarkMode = useDarkMode; error = string.Empty; return true; }
        public bool SetTransparency(bool enable, out string error) { Transparency = enable; error = string.Empty; return true; }
        public bool SetTaskbarAccent(bool showOnTaskbar, string colorHex, out string error) { TaskbarAccent = showOnTaskbar; error = string.Empty; return true; }
        public bool ApplyCursorScheme(string schemeName, Dictionary<string, string> cursorFiles, out string error) { error = string.Empty; return true; }
        public bool ApplySystemIcons(string thisPcIcon, string recycleEmptyIcon, string recycleFullIcon, out string error)
        {
            ApplySystemIconsCalls++;
            error = string.Empty;
            return true;
        }
        public bool RestoreSystemIcons(ClsidIconSnapshot snapshot, out string error)
        {
            RestoreSystemIconsCalls++;
            LastRestoredIcons = snapshot;
            error = string.Empty;
            return true;
        }
        public void RefreshShellIcons() { }
    }

    internal class FakeRainmeter : IRainmeterService
    {
        public bool Installed { get; set; } = true;
        public bool Running { get; set; } = true;
        public string ExePath { get; set; } = string.Empty;
        public string IniPath { get; set; } = string.Empty;
        public string SkinsDir { get; set; } = string.Empty;
        public List<string> ActiveSkins { get; set; } = new List<string>();
        public List<string> InstalledSkinNames { get; set; } = new List<string>();
        public List<string> ExecutedActions { get; } = new List<string>();

        public RainmeterDetectionResult Detect(AppConfig config)
        {
            return new RainmeterDetectionResult
            {
                IsInstalled = Installed,
                IsRunning = Running,
                ExePath = ExePath,
                IniPath = IniPath,
                SkinsDirectory = SkinsDir,
                DetectionSource = "Simulated",
                ActiveSkins = ActiveSkins.Select(s => new RainmeterSkinInfo { ConfigName = s, IsCurrentlyActive = true, FileExists = true }).ToList(),
                InstalledSkins = InstalledSkinNames.Select(s => new RainmeterSkinInfo { ConfigName = s, IsCurrentlyActive = ActiveSkins.Contains(s), FileExists = true }).ToList()
            };
        }

        public bool IsRunning() { return Running; }
        public List<string> ParseActiveSkinsFromIni(string iniPath) { return ActiveSkins.ToList(); }
        public List<RainmeterSkinInfo> EnumerateInstalledSkins(string skinsDirectory, IEnumerable<string> activeConfigs)
        {
            return InstalledSkinNames.Select(s => new RainmeterSkinInfo { ConfigName = s, FileExists = true }).ToList();
        }

        public bool Launch(string exePath, int timeoutMs, out string error)
        {
            ExecutedActions.Add("LAUNCH");
            Running = true;
            error = string.Empty;
            return true;
        }

        public bool Quit(string exePath, int timeoutMs, out string error)
        {
            ExecutedActions.Add("QUIT");
            Running = false;
            error = string.Empty;
            return true;
        }

        public bool HideSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount)
        {
            var list = configs.ToList();
            affectedCount = list.Count;
            ExecutedActions.Add("HIDE:" + string.Join(",", list));
            detail = "Hidden " + affectedCount + " skin(s).";
            return true;
        }

        public bool ShowSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount)
        {
            var list = configs.ToList();
            affectedCount = list.Count;
            ExecutedActions.Add("SHOW:" + string.Join(",", list));
            detail = "Shown " + affectedCount + " skin(s).";
            return true;
        }

        public bool DeactivateSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount)
        {
            var list = configs.ToList();
            affectedCount = list.Count;
            ExecutedActions.Add("DEACTIVATE:" + string.Join(",", list));
            ActiveSkins.Clear();
            detail = "Unloaded " + affectedCount + " skin(s).";
            return true;
        }

        public bool ActivateSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount)
        {
            var list = configs.ToList();
            affectedCount = list.Count;
            ExecutedActions.Add("ACTIVATE:" + string.Join(",", list));
            ActiveSkins = list;
            detail = "Loaded " + affectedCount + " skin(s).";
            return true;
        }
    }

    internal class FakeWallpaperEngine : IWallpaperEngineService
    {
        public bool Running { get; set; }
        public bool Paused { get; set; }
        public bool IsRunning(out string exePath) { exePath = "C:\\Fake\\wallpaper64.exe"; return Running; }
        public bool Pause(string exePath, out string error) { Paused = true; error = string.Empty; return true; }
        public bool Resume(string exePath, out string error) { Paused = false; error = string.Empty; return true; }
    }

    internal class Program
    {
        private static int _passed;
        private static int _failed;

        static int Main(string[] args)
        {
            string testRoot = Path.Combine(Path.GetTempPath(), "PinkModeTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(testRoot);

            Console.WriteLine("Running PinkMode Automated Test Suite...");
            Console.WriteLine("Isolated sandbox: " + testRoot);
            Console.WriteLine();

            try
            {
                RunTest("01. Switch Pink -> Work mode", () => TestPinkToWork(testRoot));
                RunTest("02. Switch Work -> Pink mode & preserve state", () => TestWorkToPink(testRoot));
                RunTest("03. Repeated switching (5 cycles)", () => TestRepeatedSwitching(testRoot));
                RunTest("04. Switch when Rainmeter is already running", () => TestRainmeterAlreadyRunning(testRoot));
                RunTest("05. Switch when Rainmeter is NOT running", () => TestRainmeterNotRunning(testRoot));
                RunTest("06. Missing wallpaper file handled gracefully", () => TestMissingWallpaper(testRoot));
                RunTest("07. Missing Rainmeter skin skipped gracefully", () => TestMissingSkin(testRoot));
                RunTest("08. Backup creation, SHA-256 tamper detection & restore", () => TestBackupIntegrityAndRestore(testRoot));
                RunTest("09. Interrupted switch rollback & pending tx recovery", () => TestInterruptedSwitchRollback(testRoot));
                RunTest("10. Persistence across simulated app restart", () => TestRestartPersistence(testRoot));
                RunTest("11. Real Rainmeter.ini UTF-16 read-only parsing (file untouched)", () => TestRainmeterIniReadOnlyParsing(testRoot));
                RunTest("12. Shortcut safety guard refuses non-shortcut files", () => TestShortcutSafetyGuard(testRoot));
                RunTest("13. Neutral 1920x1080 Work Mode wallpaper generator", () => TestNeutralWallpaperGenerator(testRoot));
                RunTest("14. StopStart & UnloadLoad Rainmeter strategies", () => TestAllRainmeterStrategies(testRoot));
                RunTest("15. Limitations catalog & JSON round-trip integrity", () => TestCatalogAndJsonRoundTrip(testRoot));
                RunTest("16. Work Mode restores original This PC & Recycle Bin icons", () => TestWorkModeRestoresSystemIcons(testRoot));
                RunTest("17. Pink Mode activates unloaded (Active=0) Rainmeter skins", () => TestPinkModeActivatesUnloadedSkins(testRoot));
                RunTest("18. PinkPrincess INI suite validation & privacy/sensor audit", () => TestPinkPrincessSuiteValidation());
                RunTest("19. PinkPrincess Studio theme switch & tasks.txt persistence", () => TestPinkPrincessStudioService(testRoot));
                RunTest("20. Work Mode (UnloadLoad) deactivates all skins & quits Rainmeter", () => TestWorkModeUnloadsAllAndQuits(testRoot));
                RunTest("21. Session mode resets to Normal Mode after simulated reboot", () => TestSessionResetAfterReboot(testRoot));
                RunTest("22. Pink Mode loads complete CherryLuxury layout & clears illustro", () => TestPinkModeLoadsCherryLuxuryCleanly(testRoot));
                RunTest("23. Bundled Pink default wallpaper & 16 icons exist and are complete", () => TestBundledDefaultAssetsExist());
            }
            finally
            {
                try { Directory.Delete(testRoot, true); } catch { }
            }

            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine(string.Format("RESULTS: {0} passed, {1} failed", _passed, _failed));
            Console.WriteLine("========================================");
            return _failed == 0 ? 0 : 1;
        }

        private static void RunTest(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write("[PASS] ");
                Console.ResetColor();
                Console.WriteLine(name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Write("[FAIL] ");
                Console.ResetColor();
                Console.WriteLine(name + " -> " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception("Assertion failed: " + message);
        }

        private class Harness
        {
            public string Root;
            public string PinkWp;
            public string WorkWp;
            public string FakeShortcut;
            public string FakeRmIni;
            public DirectoryService Dirs;
            public LoggerService Logger;
            public ConfigService ConfigSvc;
            public FakeSystemAppearance Appearance;
            public FakeRainmeter Rainmeter;
            public FakeWallpaperEngine We;
            public BackupService BackupSvc;
            public SwitchingEngine Engine;
            public AppConfig Config;
            public AppState State;

            public Harness(string baseDir, string name)
            {
                Root = Path.Combine(baseDir, name);
                Directory.CreateDirectory(Root);
                string assets = Path.Combine(Root, "user_assets");
                Directory.CreateDirectory(assets);
                PinkWp = Path.Combine(assets, "pink_luxury.jpg");
                WorkWp = Path.Combine(assets, "work_neutral.png");
                File.WriteAllText(PinkWp, "PINK_WALLPAPER_BYTES");
                File.WriteAllText(WorkWp, "WORK_WALLPAPER_BYTES");
                FakeShortcut = Path.Combine(assets, "HelloKitty.lnk");
                File.WriteAllText(FakeShortcut, "LNK");
                FakeRmIni = Path.Combine(assets, "Rainmeter.ini");
                File.WriteAllText(FakeRmIni, "[Rainmeter]\r\n[PinkClock\\Clock]\r\nActive=1\r\nWindowX=400\r\n", Encoding.Unicode);

                Dirs = new DirectoryService(Path.Combine(Root, "PinkModeData"));
                Logger = new LoggerService(Dirs.LogsDirectory);
                ConfigSvc = new ConfigService(Dirs, Logger);
                Appearance = new FakeSystemAppearance
                {
                    CurrentWallpaper = PinkWp,
                    DarkMode = true,
                    Transparency = true,
                    RainmeterRunning = true,
                    RainmeterExePath = Path.Combine(assets, "Rainmeter.exe"),
                    RainmeterIniPath = FakeRmIni,
                    ActiveSkins = new List<string> { "PinkClock\\Clock", "SysMonitor", "NetMonitor" }
                };
                Appearance.ShortcutHiddenMap[FakeShortcut] = false;
                File.WriteAllText(Appearance.RainmeterExePath, "RM_EXE");

                Rainmeter = new FakeRainmeter
                {
                    Installed = true,
                    Running = true,
                    ExePath = Appearance.RainmeterExePath,
                    IniPath = FakeRmIni,
                    SkinsDir = Path.Combine(assets, "Skins"),
                    ActiveSkins = new List<string> { "PinkClock\\Clock", "SysMonitor", "NetMonitor" },
                    InstalledSkinNames = new List<string> { "PinkClock\\Clock", "SysMonitor", "NetMonitor" }
                };
                Directory.CreateDirectory(Rainmeter.SkinsDir);

                We = new FakeWallpaperEngine();
                BackupSvc = new BackupService(Dirs, Appearance, Logger);
                Engine = new SwitchingEngine(Dirs, ConfigSvc, BackupSvc, Appearance, Rainmeter, We, Logger);

                Config = new AppConfig
                {
                    BackupRootDirectory = Dirs.RootDirectory,
                    PinkWallpaperPath = PinkWp,
                    WorkWallpaperPath = WorkWp,
                    RainmeterExePath = Rainmeter.ExePath,
                    RainmeterIniPath = FakeRmIni,
                    RainmeterSkinsDirectory = Rainmeter.SkinsDir,
                    ManageRainmeter = true,
                    RainmeterStrategy = RainmeterSwitchStrategy.HideShow,
                    HideSelectedShortcutsInWorkMode = true,
                    ShortcutsToHideInWorkMode = new List<string> { FakeShortcut },
                    ApplyThemeMode = true,
                    PinkUseDarkMode = true,
                    WorkUseDarkMode = false,
                    ApplyTransparency = true,
                    PinkEnableTransparency = true,
                    WorkEnableTransparency = false
                };
                State = new AppState { CurrentMode = DesktopMode.Pink };
                ConfigSvc.SaveConfig(Config);
                ConfigSvc.SaveState(State);
            }
        }

        private static void TestPinkToWork(string root)
        {
            var h = new Harness(root, "t01");
            string iniHashBefore = HashHelper.ComputeFileSha256(h.FakeRmIni);
            var res = h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State);
            Assert(res.Success, "Switch to Work Mode failed: " + res.Summary);
            Assert(h.State.CurrentMode == DesktopMode.Work, "State should be Work Mode");
            Assert(string.Equals(h.Appearance.CurrentWallpaper, Path.GetFullPath(h.WorkWp), StringComparison.OrdinalIgnoreCase), "Work wallpaper not applied");
            Assert(!h.Appearance.DarkMode, "Work Mode should switch to Light theme");
            Assert(!h.Appearance.Transparency, "Work Mode should disable transparency");
            Assert(h.Appearance.ShortcutHiddenMap[h.FakeShortcut], "Shortcut should be hidden in Work Mode");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("HIDE:")), "Rainmeter Hide bang expected");
            Assert(h.State.OriginalBaselineCreated, "Original baseline backup must be created before first switch");
            Assert(h.Engine.GetPendingTransaction() == null, "Pending transaction must be cleared after success");
            Assert(HashHelper.ComputeFileSha256(h.FakeRmIni) == iniHashBefore, "Rainmeter.ini must remain unmodified!");
        }

        private static void TestWorkToPink(string root)
        {
            var h = new Harness(root, "t02");
            Assert(h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State).Success, "Work switch failed");
            var res = h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State);
            Assert(res.Success, "Pink switch failed: " + res.Summary);
            Assert(h.State.CurrentMode == DesktopMode.Pink, "State should be Pink Mode");
            Assert(string.Equals(h.Appearance.CurrentWallpaper, Path.GetFullPath(h.PinkWp), StringComparison.OrdinalIgnoreCase), "Pink wallpaper not restored");
            Assert(h.Appearance.DarkMode, "Pink Mode should restore Dark theme");
            Assert(h.Appearance.Transparency, "Pink Mode should restore transparency");
            Assert(!h.Appearance.ShortcutHiddenMap[h.FakeShortcut], "Shortcut should be visible again in Pink Mode");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("SHOW:")), "Rainmeter Show bang expected");
            Assert(File.Exists(h.PinkWp) && File.Exists(h.WorkWp), "Original wallpapers must remain intact");
        }

        private static void TestRepeatedSwitching(string root)
        {
            var h = new Harness(root, "t03");
            for (int i = 0; i < 5; i++)
            {
                Assert(h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State).Success, "Cycle " + i + " Work failed");
                Assert(h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State).Success, "Cycle " + i + " Pink failed");
            }
            Assert(h.State.TotalSwitches == 10, "Expected 10 recorded switches");
            Assert(h.BackupSvc.ListBackups(BackupCategory.Original).Count == 1, "Original baseline must be created exactly once");
            Assert(h.BackupSvc.ListBackups(BackupCategory.AutoPreSwitch).Count == 10, "Backups must never silently overwrite each other");
        }

        private static void TestRainmeterAlreadyRunning(string root)
        {
            var h = new Harness(root, "t04");
            h.Rainmeter.Running = true;
            var res = h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State);
            Assert(res.Success, "Switch failed");
            Assert(!h.Rainmeter.ExecutedActions.Contains("LAUNCH"), "Should not redundantly relaunch running Rainmeter");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("SHOW:")), "Should execute SHOW bang");
        }

        private static void TestRainmeterNotRunning(string root)
        {
            var h = new Harness(root, "t05");
            h.Rainmeter.Running = false;
            var workRes = h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State);
            Assert(workRes.Success, "Work switch should succeed when Rainmeter is stopped");
            var pinkRes = h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State);
            Assert(pinkRes.Success, "Pink switch should succeed and launch Rainmeter");
            Assert(h.Rainmeter.ExecutedActions.Contains("LAUNCH"), "Pink Mode must launch Rainmeter when stopped");
            Assert(h.Rainmeter.Running, "Rainmeter should now be running");
        }

        private static void TestMissingWallpaper(string root)
        {
            var h = new Harness(root, "t06");
            h.Config.WorkWallpaperPath = Path.Combine(h.Root, "does_not_exist.jpg");
            var res = h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State);
            Assert(res.Success, "Missing wallpaper should warn & skip gracefully without crashing");
            Assert(res.HadWarnings, "HadWarnings must be true for missing wallpaper");
            Assert(h.Appearance.CurrentWallpaper == Path.GetFullPath(h.PinkWp), "Wallpaper should remain unchanged when missing");
        }

        private static void TestMissingSkin(string root)
        {
            var h = new Harness(root, "t07");
            h.Config.ManageAllActiveSkins = false;
            h.Config.PinkSkinsToShow = new List<string> { "PinkClock\\Clock", "DeletedMissingSkin" };
            var res = h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State);
            Assert(res.Success, "Missing skin should be skipped gracefully");
            Assert(res.HadWarnings, "HadWarnings should report skipped missing skin");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.Contains("PinkClock\\Clock") && !a.Contains("DeletedMissingSkin")), "Valid skin should still show while missing skin is skipped");
        }

        private static void TestBackupIntegrityAndRestore(string root)
        {
            var h = new Harness(root, "t08");
            var snap = h.BackupSvc.CreateBackup(BackupCategory.Snapshot, "Luxury_Snapshot", "Before tweaks", DesktopMode.Pink, h.Config, true);
            Assert(h.BackupSvc.ValidateBackup(snap).IsValid, "Fresh backup should pass SHA-256 validation");

            // Change state to Work Mode, then restore Snapshot
            h.Appearance.CurrentWallpaper = h.WorkWp;
            h.Appearance.DarkMode = false;
            var restoreRes = h.Engine.RestoreFromBackup(snap, h.Config, h.State);
            Assert(restoreRes.Success, "Restore from valid backup should succeed");
            Assert(string.Equals(h.Appearance.CurrentWallpaper, Path.GetFullPath(h.PinkWp), StringComparison.OrdinalIgnoreCase), "Wallpaper restored");
            Assert(h.Appearance.DarkMode, "Dark mode restored");

            // Tamper with a backed-up file and confirm validation catches it & refuses restore
            var fileEntry = snap.Files.First();
            string backedUpFile = Path.Combine(snap.FolderPath, "files", fileEntry.RelativeBackupPath);
            File.AppendAllText(backedUpFile, "CORRUPTED");
            var tamperedVal = h.BackupSvc.ValidateBackup(snap);
            Assert(!tamperedVal.IsValid && tamperedVal.CorruptedFiles == 1, "SHA-256 check must detect tampered backup");
            var refusedRestore = h.Engine.RestoreFromBackup(snap, h.Config, h.State);
            Assert(!refusedRestore.Success, "Restore MUST abort if backup integrity fails");
        }

        private static void TestInterruptedSwitchRollback(string root)
        {
            var h = new Harness(root, "t09");
            h.Appearance.FailNextWallpaper = true;
            var res = h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State);
            Assert(!res.Success, "Failed wallpaper should fail the switch");
            Assert(res.RolledBack, "Switch must automatically roll back");
            Assert(h.State.CurrentMode == DesktopMode.Pink, "Mode must stay Pink after rollback");
            Assert(h.Engine.GetPendingTransaction() == null, "Pending transaction should clear after rollback");

            // Also test simulated crash leaving pending-transaction.json behind
            var fakeTx = new PendingTransaction
            {
                TransactionId = "crash123",
                TargetMode = DesktopMode.Work,
                PreviousMode = DesktopMode.Pink,
                PreSwitchBackupId = h.State.LastAutoPreSwitchBackupId,
                Status = "InProgress"
            };
            JsonHelper.SaveToFile(h.Dirs.PendingTransactionPath, fakeTx);
            Assert(h.Engine.GetPendingTransaction() != null, "Must detect leftover pending transaction after crash");
            h.Engine.ClearPendingTransaction();
            Assert(h.Engine.GetPendingTransaction() == null, "Should clear after recovery");
        }

        private static void TestRestartPersistence(string root)
        {
            var h = new Harness(root, "t10");
            Assert(h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State).Success, "Switch to Work failed");

            // Simulate complete app restart by constructing new ConfigService + loading fresh from disk
            var restartedDirs = new DirectoryService(h.Dirs.RootDirectory);
            var restartedLogger = new LoggerService(restartedDirs.LogsDirectory);
            var restartedConfigSvc = new ConfigService(restartedDirs, restartedLogger);
            var loadedState = restartedConfigSvc.LoadState();
            var loadedConfig = restartedConfigSvc.LoadConfig();

            Assert(loadedState.CurrentMode == DesktopMode.Work, "Persisted mode should survive restart");
            Assert(loadedState.OriginalBaselineCreated, "Baseline flag should survive restart");
            Assert(loadedConfig.PinkWallpaperPath == h.PinkWp, "Pink wallpaper path should survive restart");
            Assert(loadedConfig.StartupRestoreMode == StartupRestoreMode.DoNotAutoSwitch, "Auto-switch on startup must default to disabled");
        }

        private static void TestRainmeterIniReadOnlyParsing(string root)
        {
            string dir = Path.Combine(root, "t11");
            Directory.CreateDirectory(dir);
            string iniPath = Path.Combine(dir, "Rainmeter.ini");
            string sample = "[Rainmeter]\r\nSkinPath=C:\\Skins\\\r\n[PinkClock\\Clock]\r\nActive=1\r\n[SystemMonitor]\r\nActive=1\r\n[InactiveSkin]\r\nActive=0\r\n[Network\\Graph]\r\nActive=1\r\n";
            File.WriteAllText(iniPath, sample, Encoding.Unicode);
            string beforeHash = HashHelper.ComputeFileSha256(iniPath);

            var logger = new LoggerService(Path.Combine(dir, "logs"));
            var rm = new RainmeterService(logger);
            var active = rm.ParseActiveSkinsFromIni(iniPath);
            string afterHash = HashHelper.ComputeFileSha256(iniPath);

            Assert(active.Count == 3, "Expected 3 active skins, got " + active.Count);
            Assert(active.Contains("PinkClock\\Clock") && active.Contains("SystemMonitor") && active.Contains("Network\\Graph"), "Active skin names mismatch");
            Assert(!active.Contains("InactiveSkin"), "Inactive skin should not be included");
            Assert(beforeHash == afterHash, "Rainmeter.ini MUST never be modified during parsing");
        }

        private static void TestShortcutSafetyGuard(string root)
        {
            var h = new Harness(root, "t12");
            string docPath = Path.Combine(h.Root, "ImportantEssay.docx");
            File.WriteAllText(docPath, "MY ESSAY");
            bool prev;
            string err;
            bool ok = h.Appearance.SetShortcutHidden(docPath, true, out prev, out err);
            Assert(!ok, "Must refuse hiding non-shortcut personal files");

            // Also verify real SystemAppearanceService refuses non-shortcut files
            var realAppearance = new SystemAppearanceService(h.Logger, h.Rainmeter);
            bool okReal = realAppearance.SetShortcutHidden(docPath, true, out prev, out err);
            Assert(!okReal, "Real SystemAppearanceService must refuse hiding non-shortcut files");
        }

        private static void TestNeutralWallpaperGenerator(string root)
        {
            string dir = Path.Combine(root, "t13");
            string wp = NeutralWallpaperGenerator.EnsureNeutralWallpaper(dir, false);
            Assert(File.Exists(wp), "Generated wallpaper file should exist");
            using (var img = System.Drawing.Image.FromFile(wp))
            {
                Assert(img.Width == 1920 && img.Height == 1080, "Neutral wallpaper should be 1920x1080");
            }
        }

        private static void TestAllRainmeterStrategies(string root)
        {
            var h = new Harness(root, "t14");
            h.Config.RainmeterStrategy = RainmeterSwitchStrategy.UnloadLoad;
            Assert(h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State).Success, "UnloadLoad Work failed");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("DEACTIVATE:")), "Expected DEACTIVATE bang");
            Assert(h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State).Success, "UnloadLoad Pink failed");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("ACTIVATE:")), "Expected ACTIVATE bang");

            h.Rainmeter.ExecutedActions.Clear();
            h.Config.RainmeterStrategy = RainmeterSwitchStrategy.StopStart;
            Assert(h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State).Success, "StopStart Work failed");
            Assert(h.Rainmeter.ExecutedActions.Contains("QUIT") && !h.Rainmeter.Running, "Expected clean QUIT");
            Assert(h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State).Success, "StopStart Pink failed");
            Assert(h.Rainmeter.ExecutedActions.Contains("LAUNCH") && h.Rainmeter.Running, "Expected clean LAUNCH");
        }

        private static void TestCatalogAndJsonRoundTrip(string root)
        {
            var catalog = LimitationsCatalog.GetAll();
            Assert(catalog.Count >= 10, "Limitations catalog should document all major Win11 features");
            Assert(catalog.Any(c => c.Level == SupportLevel.UnsupportedManual), "Must honestly list unsupported items");
            Assert(catalog.Any(c => c.Level == SupportLevel.PartiallySupported), "Must honestly list partially supported items");

            var cfg = new AppConfig { PinkAccentColorHex = "#FF4D94", AppAccentName = "Luxury Rose" };
            string json = JsonHelper.Serialize(cfg);
            Assert(json.Contains("\n") && json.Contains("Luxury Rose"), "JSON should be pretty-printed");
            var round = JsonHelper.Deserialize<AppConfig>(json);
            Assert(round.PinkAccentColorHex == "#FF4D94" && round.AppAccentName == "Luxury Rose", "JSON round-trip mismatch");
        }

        private static void TestWorkModeRestoresSystemIcons(string root)
        {
            var h = new Harness(root, "t16");
            h.Config.ApplyCustomSystemIcons = true;
            h.Config.PinkThisPcIconPath = h.PinkWp; // just needs non-empty path
            h.Config.WorkThisPcIconPath = string.Empty;
            h.Config.WorkRecycleBinEmptyIconPath = string.Empty;
            h.Config.WorkRecycleBinFullIconPath = string.Empty;
            h.State.CurrentMode = DesktopMode.Unknown;

            Assert(h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State).Success, "Pink switch failed");
            Assert(h.Appearance.ApplySystemIconsCalls == 1, "Pink Mode should apply custom icons");

            Assert(h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State).Success, "Work switch failed");
            Assert(h.Appearance.RestoreSystemIconsCalls == 1, "Work Mode MUST restore original Windows icons when Work icon paths are blank");
            Assert(h.Appearance.LastRestoredIcons != null && h.Appearance.LastRestoredIcons.ThisPcDefaultIcon.Contains("imageres.dll,-109"), "Should restore exact baseline This PC icon");
        }

        private static void TestPinkModeActivatesUnloadedSkins(string root)
        {
            var h = new Harness(root, "t17");
            h.Rainmeter.ActiveSkins.Clear(); // Simulates Active=0 for all skins in Rainmeter.ini
            h.Rainmeter.InstalledSkinNames = new List<string> { "CherryLuxury\\Clock", "CherryLuxury\\System", "CherryLuxury\\Network" };
            h.Config.ManageAllActiveSkins = true;
            h.Config.RainmeterStrategy = RainmeterSwitchStrategy.HideShow;
            h.Config.PinkSkinsToShow = new List<string> { "CherryLuxury\\Clock", "CherryLuxury\\System", "CherryLuxury\\Network" };

            var res = h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State);
            Assert(res.Success, "Pink switch failed");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("ACTIVATE:") && a.Contains("CherryLuxury\\Clock")), "Must call !ActivateConfig for unloaded (Active=0) skins!");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("SHOW:") && a.Contains("CherryLuxury\\Clock")), "Must also call !Show!");
            Assert(h.State.LastActiveRainmeterSkins.Count == 3, "Must remember activated skins for Work Mode hiding!");

            // Now switch to Work Mode when Rainmeter.ini still hasn't flushed Active=1
            h.Rainmeter.ExecutedActions.Clear();
            h.Rainmeter.ActiveSkins.Clear();
            var workRes = h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State);
            Assert(workRes.Success, "Work switch failed");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("HIDE:") && a.Contains("CherryLuxury\\Clock")), "Work Mode must hide remembered skins even if Rainmeter.ini wasn't flushed!");
        }

        private static void TestPinkPrincessSuiteValidation()
        {
            string suiteRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Rainmeter", "Skins", "PinkPrincess");
            if (!Directory.Exists(suiteRoot))
            {
                throw new Exception("PinkPrincess suite folder missing: " + suiteRoot);
            }

            string[] requiredFiles =
            {
                @"@Resources\ActiveTheme.inc",
                @"@Resources\Themes\CherryVelvet.inc",
                @"@Resources\Themes\CoquettePearl.inc",
                @"@Resources\Themes\MidnightRose.inc",
                @"@Resources\Themes\StrawberryMilk.inc",
                @"@Resources\ThemeSwitcher.lua",
                @"@Resources\MediaReader.lua",
                @"@Resources\tasks.txt",
                @"@Resources\Todo.lua",
                @"Clock\Clock.ini",
                @"System\System.ini",
                @"Network\Network.ini",
                @"Music\Music.ini",
                @"Todo\Todo.ini",
                @"Accent\Accent.ini"
            };

            foreach (string rel in requiredFiles)
            {
                string full = Path.Combine(suiteRoot, rel);
                Assert(File.Exists(full), "Missing suite file: " + rel);
                string text = File.ReadAllText(full, Encoding.UTF8);
                Assert(text.IndexOf("ipify", StringComparison.OrdinalIgnoreCase) < 0 &&
                       text.IndexOf("ifconfig", StringComparison.OrdinalIgnoreCase) < 0 &&
                       text.IndexOf("whatismyip", StringComparison.OrdinalIgnoreCase) < 0,
                       "Public IP lookup forbidden in " + rel);
            }

            string sysIni = File.ReadAllText(Path.Combine(suiteRoot, @"System\System.ini"), Encoding.UTF8);
            Assert(sysIni.Contains("SOFTWARE\\HWiNFO64\\VSB"), "Must preserve HWiNFO64 VSB path");
            Assert(sysIni.Contains("ValueRaw0") && sysIni.Contains("ValueRaw1") && sysIni.Contains("ValueRaw2"), "Must preserve GPU Temp/Load/VRAM sensors");
            Assert(!sysIni.Contains("Percentual=1"), "Must eliminate double Percentual=1 Disk/RAM bug");
            Assert(sysIni.Contains("MeasureDiskFreeBytes") && sysIni.Contains("MeasureDiskTotalBytes"), "Must compute exact Disk C: used/total GB");
            Assert(sysIni.Contains("MeasureHWiNFOAvailable") && sysIni.Contains("MeterGPUTempNA") && sysIni.Contains("Label0"), "Must hide fake 0.0°C GPU readings when HWiNFO64 is unavailable");

            string netIni = File.ReadAllText(Path.Combine(suiteRoot, @"Network\Network.ini"), Encoding.UTF8);
            Assert(netIni.Contains("Interface=Best"), "Must use Interface=Best instead of hardcoded index");
            Assert(!netIni.Contains("Interface=11"), "Hardcoded Interface=11 must be gone");
            Assert(netIni.Contains("1000000"), "Must use decimal Mbps conversion");

            string clockIni = File.ReadAllText(Path.Combine(suiteRoot, @"Clock\Clock.ini"), Encoding.UTF8);
            Assert(clockIni.Contains("Good morning") && clockIni.Contains("Good afternoon") && clockIni.Contains("Good evening"), "Clock must have time-aware greeting");
            Assert(clockIni.Contains("Round("), "Clock pulse alpha must be integer-rounded");
            Assert(clockIni.Contains("MeterTimeGlow") && clockIni.Contains("FontSize=50"), "Clock must have refined size and subtle pink glow");

            string musicIni = File.ReadAllText(Path.Combine(suiteRoot, @"Music\Music.ini"), Encoding.UTF8);
            Assert(musicIni.Contains("MediaReader.lua") && musicIni.Contains("--media-playpause"), "Music player must use real Windows 11 SMTC media bridge");

            string todoIni = File.ReadAllText(Path.Combine(suiteRoot, @"Todo\Todo.ini"), Encoding.UTF8);
            Assert(todoIni.Contains("MeterTaskDel1") && todoIni.Contains("DeleteTask(1)"), "To-Do list must support individual task deletion");

            string accentIni = File.ReadAllText(Path.Combine(suiteRoot, @"Accent\Accent.ini"), Encoding.UTF8);
            Assert(accentIni.Contains("ThemeSwitcher.lua") && accentIni.Contains("NextTheme()"), "Floating Pink Princess pill must be a functional theme switcher");
        }

        private static void TestPinkPrincessStudioService(string root)
        {
            string fakeSkins = Path.Combine(root, "t19_skins");
            string themesDir = Path.Combine(fakeSkins, "PinkPrincess", "@Resources", "Themes");
            Directory.CreateDirectory(themesDir);
            File.WriteAllText(Path.Combine(themesDir, "CherryVelvet.inc"), "[Variables]\nThemeName=Cherry Velvet\n");
            File.WriteAllText(Path.Combine(themesDir, "CoquettePearl.inc"), "[Variables]\nThemeName=Coquette Pearl\n");
            File.WriteAllText(Path.Combine(fakeSkins, "PinkPrincess", "@Resources", "ActiveTheme.inc"), "[Variables]\nThemeName=Cherry Velvet\n");

            var logger = new LoggerService(Path.Combine(root, "t19_logs"));
            var rm = new FakeRainmeter { Running = false };
            var studio = new PinkPrincessStudioService(logger, rm);
            var cfg = new AppConfig { RainmeterSkinsDirectory = fakeSkins };

            string msg;
            var pearl = PinkPrincessStudioService.GetThemes().First(t => t.Id == "CoquettePearl");
            Assert(studio.ApplyTheme(cfg, pearl, out msg), "ApplyTheme failed: " + msg);
            string active = File.ReadAllText(Path.Combine(fakeSkins, "PinkPrincess", "@Resources", "ActiveTheme.inc"));
            Assert(active.Contains("Coquette Pearl"), "ActiveTheme.inc was not updated");

            var tasks = new List<TodoTaskItem>
            {
                new TodoTaskItem { IsDone = false, Text = "Test task A" },
                new TodoTaskItem { IsDone = true, Text = "Test task B" }
            };
            Assert(studio.SaveTasks(cfg, tasks, out msg), "SaveTasks failed: " + msg);
            var reloaded = studio.LoadTasks(cfg);
            Assert(reloaded.Count == 2 && !reloaded[0].IsDone && reloaded[1].IsDone, "Tasks round-trip mismatch");
        }

        private static void TestWorkModeUnloadsAllAndQuits(string root)
        {
            var h = new Harness(root, "t20");
            h.Config.RainmeterStrategy = RainmeterSwitchStrategy.UnloadLoad;
            h.Rainmeter.Running = true;
            h.Rainmeter.ActiveSkins = new List<string> { "CherryLuxury\\Clock", "CherryLuxury\\Network", "CherryLuxury\\System", "illustro\\Clock" };

            var res = h.Engine.SwitchToMode(DesktopMode.Work, h.Config, h.State);
            Assert(res.Success, "Work switch failed: " + res.Summary);
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("DEACTIVATE:") && a.Contains("CherryLuxury\\Clock") && a.Contains("illustro\\Clock")),
                "Work Mode must deactivate ALL active skins");
            Assert(h.Rainmeter.ExecutedActions.Contains("QUIT"), "Work Mode must quit Rainmeter cleanly");
            Assert(!h.Rainmeter.Running, "Rainmeter must be stopped in Normal/Work Mode");
            Assert(h.State.LastActiveRainmeterSkins.Count == 0, "Active skin list must be cleared in Normal Mode");
        }

        private static void TestSessionResetAfterReboot(string root)
        {
            var h = new Harness(root, "t21");
            DateTime boot1 = new DateTime(2026, 12, 23, 6, 0, 0, DateTimeKind.Utc);
            DateTime boot2 = boot1.AddHours(3); // Simulated Windows reboot 3 hours later

            h.State.CurrentMode = DesktopMode.Pink;
            h.State.SessionBootUtc = boot1.ToString("o");
            h.ConfigSvc.SaveState(h.State);

            // Same boot session (within 2 minutes) -> remembers Pink Mode
            bool resetSameBoot = h.Engine.ResetSessionModeIfRebooted(h.State, boot1.AddSeconds(20));
            Assert(!resetSameBoot, "Must NOT reset mode within same Windows session");
            Assert(h.State.CurrentMode == DesktopMode.Pink, "Must remember Pink Mode during current session");

            // After reboot -> MUST default back to Normal (Work) Mode!
            bool resetAfterReboot = h.Engine.ResetSessionModeIfRebooted(h.State, boot2);
            Assert(resetAfterReboot, "MUST detect reboot and reset session mode");
            Assert(h.State.CurrentMode == DesktopMode.Work, "MUST default to Normal (Work) Mode after reboot");
            Assert(h.ConfigSvc.LoadState().CurrentMode == DesktopMode.Work, "Reset mode must persist to state.json");
        }

        private static void TestPinkModeLoadsCherryLuxuryCleanly(string root)
        {
            var h = new Harness(root, "t22");
            h.Config.RainmeterStrategy = RainmeterSwitchStrategy.UnloadLoad;
            h.Config.ManageAllActiveSkins = false;
            h.Config.PinkSkinsToShow = new List<string> { "CherryLuxury\\Clock", "CherryLuxury\\Network", "CherryLuxury\\System" };
            h.Rainmeter.InstalledSkinNames = new List<string> { "CherryLuxury\\Clock", "CherryLuxury\\Network", "CherryLuxury\\System", "illustro\\Clock" };
            h.Rainmeter.ActiveSkins = new List<string> { "illustro\\Clock" };
            h.Rainmeter.Running = false;

            var res = h.Engine.SwitchToMode(DesktopMode.Pink, h.Config, h.State);
            Assert(res.Success, "Pink switch failed: " + res.Summary);
            Assert(h.Rainmeter.ExecutedActions.Contains("LAUNCH"), "Pink Mode must launch Rainmeter");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("DEACTIVATE:") && a.Contains("illustro\\Clock")), "Must deactivate stray illustro skins");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("ACTIVATE:") && a.Contains("CherryLuxury\\Clock") && a.Contains("CherryLuxury\\Network") && a.Contains("CherryLuxury\\System")),
                "Must activate complete CherryLuxury layout");
            Assert(h.Rainmeter.ExecutedActions.Any(a => a.StartsWith("SHOW:") && a.Contains("CherryLuxury\\Clock")),
                "Must show CherryLuxury widgets");
        }

        private static void TestBundledDefaultAssetsExist()
        {
            // Locate repo root relative to test binary (tests\PinkMode.Tests\bin\Release\)
            string repoRoot = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", ".."));
            string defaultWp = Path.Combine(repoRoot, "src", "PinkMode", "Assets", DefaultAssetsExtractor.DefaultPinkWallpaperFileName);
            Assert(File.Exists(defaultWp), "Bundled default Pink wallpaper missing: " + defaultWp);
            Assert(new FileInfo(defaultWp).Length > 50000, "Bundled default Pink wallpaper looks empty");

            string iconsDir = Path.Combine(repoRoot, "src", "PinkMode", "Assets", "Icons");
            foreach (string iconName in DefaultAssetsExtractor.DefaultIconFileNames)
            {
                string iconPath = Path.Combine(iconsDir, iconName);
                Assert(File.Exists(iconPath), "Missing bundled pink icon: " + iconName);
                Assert(new FileInfo(iconPath).Length > 10000, "Icon file looks corrupted/empty: " + iconName);
            }
        }
    }
}
