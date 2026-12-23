using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using PinkMode.Helpers;
using PinkMode.Models;

namespace PinkMode.Services
{
    public class SwitchingEngine
    {
        private readonly DirectoryService _directories;
        private readonly ConfigService _configService;
        private readonly BackupService _backupService;
        private readonly ISystemAppearanceService _appearance;
        private readonly IRainmeterService _rainmeter;
        private readonly IWallpaperEngineService _wallpaperEngine;
        private readonly ILogger _logger;
        private readonly IClockProvider _clock;

        public SwitchingEngine(
            DirectoryService directories,
            ConfigService configService,
            BackupService backupService,
            ISystemAppearanceService appearance,
            IRainmeterService rainmeter,
            IWallpaperEngineService wallpaperEngine,
            ILogger logger,
            IClockProvider clock = null)
        {
            _directories = directories;
            _configService = configService;
            _backupService = backupService;
            _appearance = appearance;
            _rainmeter = rainmeter;
            _wallpaperEngine = wallpaperEngine;
            _logger = logger;
            _clock = clock ?? new SystemClockProvider();
        }

        public PendingTransaction GetPendingTransaction()
        {
            string path = _directories.PendingTransactionPath;
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return JsonHelper.LoadFromFile<PendingTransaction>(path);
            }
            catch
            {
                return null;
            }
        }

        public void ClearPendingTransaction()
        {
            try
            {
                if (File.Exists(_directories.PendingTransactionPath))
                {
                    File.Delete(_directories.PendingTransactionPath);
                }
            }
            catch { }
        }

        /// <summary>
        /// Ensures the selected mode is only remembered for the current Windows boot session.
        /// After every Windows reboot (boot time differs by > 2 minutes), defaults back to Normal (Work) Mode.
        /// </summary>
        public bool ResetSessionModeIfRebooted(AppState state, DateTime currentBootUtc)
        {
            if (state == null) return false;

            bool rebooted = false;
            DateTime storedBoot;
            if (string.IsNullOrWhiteSpace(state.SessionBootUtc) ||
                !DateTime.TryParse(state.SessionBootUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out storedBoot))
            {
                rebooted = true;
            }
            else if (Math.Abs((currentBootUtc - storedBoot.ToUniversalTime()).TotalMinutes) > 2.0)
            {
                rebooted = true;
            }

            if (rebooted)
            {
                DesktopMode oldMode = state.CurrentMode;
                state.CurrentMode = DesktopMode.Work;
                state.SessionBootUtc = currentBootUtc.ToString("o");
                state.LastActiveRainmeterSkins = new List<string>();
                _configService.SaveState(state);
                _logger.Info("Session", string.Format("New Windows session detected (was {0}) — defaulted to Normal (Work) Mode.", oldMode));
                return true;
            }

            return false;
        }

        public SwitchResult SwitchToMode(
            DesktopMode targetMode,
            AppConfig config,
            AppState state,
            Action<SwitchStepResult> onStepUpdate = null)
        {
            if (targetMode != DesktopMode.Pink && targetMode != DesktopMode.Work)
            {
                throw new ArgumentException("Target mode must be Pink or Work.", nameof(targetMode));
            }

            var sw = Stopwatch.StartNew();
            var result = new SwitchResult
            {
                TargetMode = targetMode,
                ResultingMode = state.CurrentMode
            };

            DesktopMode previousMode = state.CurrentMode;
            BackupManifest preSwitchBackup = null;

            _logger.Info("Switch", "=== Starting switch: " + previousMode + " -> " + targetMode + " ===");

            // Step 1: Validate configuration
            var validateStep = CreateStep("Validate configuration", onStepUpdate);
            string targetWallpaper = targetMode == DesktopMode.Pink ? config.PinkWallpaperPath : config.WorkWallpaperPath;
            string wpError = string.Empty;
            bool hasValidWallpaper = !string.IsNullOrWhiteSpace(targetWallpaper) && PathValidator.IsValidWallpaper(targetWallpaper, out wpError);
            if (!string.IsNullOrWhiteSpace(targetWallpaper) && !hasValidWallpaper)
            {
                FinishStep(validateStep, StepStatus.Warning, "Wallpaper issue: " + wpError, onStepUpdate);
                result.HadWarnings = true;
            }
            else if (string.IsNullOrWhiteSpace(targetWallpaper))
            {
                FinishStep(validateStep, StepStatus.Warning, "No " + targetMode + " wallpaper selected; wallpaper step will be skipped.", onStepUpdate);
                result.HadWarnings = true;
            }
            else
            {
                FinishStep(validateStep, StepStatus.Succeeded, "Configuration validated.", onStepUpdate);
            }
            result.Steps.Add(validateStep);

            // Step 2: Baseline & Pre-switch Backup
            var backupStep = CreateStep("Create safety backup", onStepUpdate);
            try
            {
                if (!state.OriginalBaselineCreated)
                {
                    var original = _backupService.CreateBackup(
                        BackupCategory.Original,
                        "Original_Windows_Baseline",
                        "Automatic untouchable baseline captured before first mode switch.",
                        previousMode,
                        config,
                        includeHeavyFolders: true);
                    state.OriginalBaselineCreated = true;
                    state.OriginalBaselineBackupId = original.BackupId;
                    state.LastBackupId = original.BackupId;
                    state.LastBackupUtc = original.CreatedUtc;
                }

                if (config.AutoBackupBeforeEverySwitch)
                {
                    preSwitchBackup = _backupService.CreateBackup(
                        BackupCategory.AutoPreSwitch,
                        "PreSwitch_" + previousMode + "_to_" + targetMode,
                        "Automatic rollback snapshot before switching to " + targetMode + " Mode.",
                        previousMode,
                        config,
                        includeHeavyFolders: false);
                    state.LastAutoPreSwitchBackupId = preSwitchBackup.BackupId;
                    state.LastBackupId = preSwitchBackup.BackupId;
                    state.LastBackupUtc = preSwitchBackup.CreatedUtc;
                    result.BackupIdCreated = preSwitchBackup.BackupId;
                }

                // Also keep separate mode-specific backups on first capture or explicit switch
                if (previousMode == DesktopMode.Pink)
                {
                    var modeBackup = _backupService.CreateBackup(
                        BackupCategory.PinkMode,
                        "PinkMode_State",
                        "Saved automatically before leaving Pink Mode.",
                        DesktopMode.Pink,
                        config,
                        includeHeavyFolders: false);
                    state.LastPinkBackupId = modeBackup.BackupId;
                }
                else if (previousMode == DesktopMode.Work)
                {
                    var modeBackup = _backupService.CreateBackup(
                        BackupCategory.WorkMode,
                        "WorkMode_State",
                        "Saved automatically before leaving Work Mode.",
                        DesktopMode.Work,
                        config,
                        includeHeavyFolders: false);
                    state.LastWorkBackupId = modeBackup.BackupId;
                }

                _configService.SaveState(state);
                FinishStep(backupStep, StepStatus.Succeeded,
                    preSwitchBackup != null ? "Rollback backup saved (" + preSwitchBackup.BackupId + ")." : "Original baseline verified.",
                    onStepUpdate);
            }
            catch (Exception ex)
            {
                FinishStep(backupStep, StepStatus.Failed, "Backup failed: " + ex.Message + ". Switch aborted for safety.", onStepUpdate);
                result.Steps.Add(backupStep);
                result.Success = false;
                result.Summary = "Switch aborted because the safety backup could not be created.";
                sw.Stop();
                result.DurationMs = sw.ElapsedMilliseconds;
                return result;
            }
            result.Steps.Add(backupStep);

            // Record pending transaction so crash/interruption recovery works automatically
            var tx = new PendingTransaction
            {
                TransactionId = Guid.NewGuid().ToString("N"),
                TargetMode = targetMode,
                PreviousMode = previousMode,
                PreSwitchBackupId = preSwitchBackup?.BackupId ?? state.OriginalBaselineBackupId,
                StartedUtc = _clock.UtcNow.ToString("o"),
                Status = "InProgress"
            };
            JsonHelper.SaveToFile(_directories.PendingTransactionPath, tx);

            // Step 3: Optional Wallpaper Engine pause/resume
            var weStep = CreateStep("Check Wallpaper Engine", onStepUpdate);
            string weExe;
            bool weRunning = _wallpaperEngine.IsRunning(out weExe);
            if (!weRunning)
            {
                FinishStep(weStep, StepStatus.Skipped, "Wallpaper Engine is not running.", onStepUpdate);
            }
            else if (config.ControlWallpaperEngine)
            {
                string weErr;
                string exeToUse = !string.IsNullOrWhiteSpace(config.WallpaperEngineExePath) ? config.WallpaperEngineExePath : weExe;
                if (targetMode == DesktopMode.Work)
                {
                    if (_wallpaperEngine.Pause(exeToUse, out weErr))
                    {
                        state.WallpaperEnginePausedByApp = true;
                        FinishStep(weStep, StepStatus.Succeeded, "Wallpaper Engine paused for Work Mode.", onStepUpdate);
                    }
                    else
                    {
                        result.HadWarnings = true;
                        FinishStep(weStep, StepStatus.Warning, weErr, onStepUpdate);
                    }
                }
                else
                {
                    if (state.WallpaperEnginePausedByApp)
                    {
                        if (_wallpaperEngine.Resume(exeToUse, out weErr))
                        {
                            state.WallpaperEnginePausedByApp = false;
                            FinishStep(weStep, StepStatus.Succeeded, "Wallpaper Engine resumed for Pink Mode.", onStepUpdate);
                        }
                        else
                        {
                            result.HadWarnings = true;
                            FinishStep(weStep, StepStatus.Warning, weErr, onStepUpdate);
                        }
                    }
                    else
                    {
                        FinishStep(weStep, StepStatus.Skipped, "Wallpaper Engine was not paused by PinkMode.", onStepUpdate);
                    }
                }
            }
            else
            {
                result.HadWarnings = true;
                FinishStep(weStep, StepStatus.Warning, "Wallpaper Engine is running — it may cover static wallpaper changes.", onStepUpdate);
            }
            result.Steps.Add(weStep);
            tx.CompletedSteps.Add("WallpaperEngine");
            JsonHelper.SaveToFile(_directories.PendingTransactionPath, tx);

            // Step 4: Apply Wallpaper (critical step if configured and valid)
            var wpStep = CreateStep(targetMode == DesktopMode.Pink ? "Apply Pink Mode wallpaper" : "Apply Work Mode wallpaper", onStepUpdate);
            bool criticalFailure = false;
            if (hasValidWallpaper)
            {
                string applyErr;
                if (_appearance.SetWallpaper(targetWallpaper, config.WallpaperStyle, config.TileWallpaper, out applyErr))
                {
                    FinishStep(wpStep, StepStatus.Succeeded, "Verified: " + Path.GetFileName(targetWallpaper), onStepUpdate);
                }
                else
                {
                    FinishStep(wpStep, StepStatus.Failed, applyErr, onStepUpdate);
                    criticalFailure = true;
                }
            }
            else
            {
                FinishStep(wpStep, StepStatus.Skipped,
                    string.IsNullOrWhiteSpace(targetWallpaper) ? "No wallpaper configured." : "Skipped missing/invalid wallpaper file.",
                    onStepUpdate);
            }
            result.Steps.Add(wpStep);

            if (criticalFailure)
            {
                return RollbackSwitch(preSwitchBackup, result, state, onStepUpdate, sw, "Wallpaper change failed and triggered automatic rollback.");
            }
            tx.CompletedSteps.Add("Wallpaper");
            JsonHelper.SaveToFile(_directories.PendingTransactionPath, tx);

            // Step 5: Rainmeter widgets
            var rmStep = CreateStep(targetMode == DesktopMode.Pink ? "Restore Rainmeter widgets" : "Hide Rainmeter widgets", onStepUpdate);
            if (!config.ManageRainmeter)
            {
                FinishStep(rmStep, StepStatus.Skipped, "Rainmeter management is disabled in Settings.", onStepUpdate);
            }
            else
            {
                ApplyRainmeterStep(targetMode, config, state, rmStep, result, onStepUpdate);
            }
            result.Steps.Add(rmStep);
            tx.CompletedSteps.Add("Rainmeter");
            JsonHelper.SaveToFile(_directories.PendingTransactionPath, tx);

            // Step 6: Windows appearance settings (theme, transparency, optional taskbar accent)
            var themeStep = CreateStep("Apply Windows appearance settings", onStepUpdate);
            var themeWarnings = new List<string>();
            var themeChanges = new List<string>();

            if (config.ApplyThemeMode)
            {
                bool dark = targetMode == DesktopMode.Pink ? config.PinkUseDarkMode : config.WorkUseDarkMode;
                string err;
                if (_appearance.SetThemeMode(dark, out err))
                {
                    themeChanges.Add(dark ? "Dark mode" : "Light mode");
                }
                else
                {
                    themeWarnings.Add(err);
                }
            }

            if (config.ApplyTransparency)
            {
                bool enableTrans = targetMode == DesktopMode.Pink ? config.PinkEnableTransparency : config.WorkEnableTransparency;
                string err;
                if (_appearance.SetTransparency(enableTrans, out err))
                {
                    themeChanges.Add("Transparency " + (enableTrans ? "On" : "Off"));
                }
                else
                {
                    themeWarnings.Add(err);
                }
            }

            if (config.ApplyTaskbarAccent)
            {
                bool showAccent = targetMode == DesktopMode.Pink ? config.PinkShowAccentOnTaskbar : config.WorkShowAccentOnTaskbar;
                string hex = targetMode == DesktopMode.Pink ? config.PinkAccentColorHex : config.WorkAccentColorHex;
                string err;
                if (_appearance.SetTaskbarAccent(showAccent, hex, out err))
                {
                    themeChanges.Add("Taskbar accent " + (showAccent ? "On" : "Off"));
                }
                else
                {
                    themeWarnings.Add(err);
                }
            }

            if (themeChanges.Count == 0 && themeWarnings.Count == 0)
            {
                FinishStep(themeStep, StepStatus.Skipped, "No appearance toggles enabled.", onStepUpdate);
            }
            else if (themeWarnings.Count > 0)
            {
                result.HadWarnings = true;
                FinishStep(themeStep, StepStatus.Warning, string.Join(", ", themeChanges) + " | Warning: " + string.Join("; ", themeWarnings), onStepUpdate);
            }
            else
            {
                FinishStep(themeStep, StepStatus.Succeeded, "Verified: " + string.Join(", ", themeChanges) + ".", onStepUpdate);
            }
            result.Steps.Add(themeStep);
            tx.CompletedSteps.Add("Appearance");
            JsonHelper.SaveToFile(_directories.PendingTransactionPath, tx);

            // Step 7: Desktop icons & selected shortcuts
            var iconsStep = CreateStep("Update desktop icon visibility", onStepUpdate);
            ApplyDesktopIconsStep(targetMode, config, state, preSwitchBackup, iconsStep, result, onStepUpdate);
            result.Steps.Add(iconsStep);
            tx.CompletedSteps.Add("DesktopIcons");
            JsonHelper.SaveToFile(_directories.PendingTransactionPath, tx);

            // Step 8: Optional Cursor Scheme & CLSID System Icons (This PC / Recycle Bin)
            if (config.ApplyCursorScheme || config.ApplyCustomSystemIcons)
            {
                var extraStep = CreateStep("Apply optional cursors & system icons", onStepUpdate);
                var extraNotes = new List<string>();
                var extraWarnings = new List<string>();

                if (config.ApplyCursorScheme)
                {
                    string scheme = targetMode == DesktopMode.Pink ? config.PinkCursorSchemeName : config.WorkCursorSchemeName;
                    var files = targetMode == DesktopMode.Pink ? config.PinkCursorFiles : config.WorkCursorFiles;
                    string err;
                    if (_appearance.ApplyCursorScheme(scheme, files, out err))
                    {
                        extraNotes.Add("Cursor scheme updated");
                    }
                    else
                    {
                        extraWarnings.Add(err);
                    }
                }

                if (config.ApplyCustomSystemIcons)
                {
                    string thisPc = targetMode == DesktopMode.Pink ? config.PinkThisPcIconPath : config.WorkThisPcIconPath;
                    string empty = targetMode == DesktopMode.Pink ? config.PinkRecycleBinEmptyIconPath : config.WorkRecycleBinEmptyIconPath;
                    string full = targetMode == DesktopMode.Pink ? config.PinkRecycleBinFullIconPath : config.WorkRecycleBinFullIconPath;
                    string err;

                    if (targetMode == DesktopMode.Work &&
                        string.IsNullOrWhiteSpace(thisPc) &&
                        string.IsNullOrWhiteSpace(empty) &&
                        string.IsNullOrWhiteSpace(full))
                    {
                        // Work Mode with no custom Work icons selected: restore original Windows icons from baseline backup!
                        var origBackup = _backupService.GetLatestValidBackup(BackupCategory.Original);
                        var origIcons = origBackup?.SystemState?.SystemIcons ?? new ClsidIconSnapshot
                        {
                            ThisPcKeyExisted = true,
                            ThisPcDefaultIcon = @"C:\Windows\System32\imageres.dll,-109",
                            RecycleBinKeyExisted = true,
                            RecycleBinDefaultIcon = @"C:\Windows\System32\imageres.dll,-54",
                            RecycleBinEmptyIcon = @"C:\Windows\System32\imageres.dll,-55",
                            RecycleBinFullIcon = @"C:\Windows\System32\imageres.dll,-54"
                        };

                        if (_appearance.RestoreSystemIcons(origIcons, out err))
                        {
                            extraNotes.Add("Original Windows This PC & Recycle Bin icons restored");
                        }
                        else
                        {
                            extraWarnings.Add(err);
                        }
                    }
                    else if (_appearance.ApplySystemIcons(thisPc, empty, full, out err))
                    {
                        extraNotes.Add("System icons updated");
                    }
                    else
                    {
                        extraWarnings.Add(err);
                    }

                    // Also apply/restore coordinated pink desktop shortcut icons reversibly!
                    try
                    {
                        var shortcutIconSvc = new ShortcutIconThemeService(_directories, _logger, _appearance);
                        string scMsg;
                        if (targetMode == DesktopMode.Pink)
                        {
                            string iconFolder = Path.Combine(_directories.IconsDirectory, "Defaults");
                            if (!string.IsNullOrWhiteSpace(thisPc) && File.Exists(thisPc))
                            {
                                iconFolder = Path.GetDirectoryName(thisPc);
                            }
                            else if (config.CustomIconDirectories != null && config.CustomIconDirectories.Count > 0 && Directory.Exists(config.CustomIconDirectories[0]))
                            {
                                iconFolder = config.CustomIconDirectories[0];
                            }

                            int appliedSc = shortcutIconSvc.ApplyMatchingPinkIcons(iconFolder, out scMsg);
                            if (appliedSc > 0) extraNotes.Add("Pink shortcut icons applied (" + appliedSc + ")");
                        }
                        else
                        {
                            int restoredSc = shortcutIconSvc.RestoreOriginalIcons(out scMsg);
                            if (restoredSc > 0) extraNotes.Add("Original shortcut icons restored (" + restoredSc + ")");
                        }
                    }
                    catch (Exception scEx)
                    {
                        extraWarnings.Add("Shortcut icon sync warning: " + scEx.Message);
                    }
                }

                if (extraWarnings.Count > 0)
                {
                    result.HadWarnings = true;
                    FinishStep(extraStep, StepStatus.Warning, string.Join("; ", extraWarnings), onStepUpdate);
                }
                else
                {
                    FinishStep(extraStep, StepStatus.Succeeded, string.Join(", ", extraNotes) + ".", onStepUpdate);
                }
                result.Steps.Add(extraStep);
            }

            // Commit state & clear pending transaction!
            sw.Stop();
            state.CurrentMode = targetMode;
            state.SessionBootUtc = WindowsInterop.GetCurrentBootUtcIso();
            state.LastSuccessfulSwitchUtc = _clock.UtcNow.ToString("o");
            state.LastSwitchDirection = previousMode + " -> " + targetMode;
            state.LastSwitchDurationMs = sw.ElapsedMilliseconds;
            state.TotalSwitches++;
            _configService.SaveState(state);
            ClearPendingTransaction();

            result.Success = true;
            result.ResultingMode = targetMode;
            result.DurationMs = sw.ElapsedMilliseconds;
            result.Summary = result.HadWarnings
                ? string.Format("Switched to {0} Mode with minor warnings ({1} ms).", targetMode, result.DurationMs)
                : string.Format("Successfully switched to {0} Mode ({1} ms).", targetMode, result.DurationMs);

            _logger.Success("Switch", "=== " + result.Summary + " ===");
            return result;
        }

        public SwitchResult RestoreFromBackup(
            BackupManifest backup,
            AppConfig config,
            AppState state,
            DesktopMode? modeLabelOverride = null,
            Action<SwitchStepResult> onStepUpdate = null)
        {
            var sw = Stopwatch.StartNew();
            var result = new SwitchResult
            {
                TargetMode = modeLabelOverride ?? backup?.ModeAtCapture ?? DesktopMode.Unknown,
                ResultingMode = state.CurrentMode
            };

            // Step 1: Validate backup integrity BEFORE touching anything
            var validateStep = CreateStep("Validate backup integrity", onStepUpdate);
            var validation = _backupService.ValidateBackup(backup);
            if (!validation.IsValid)
            {
                FinishStep(validateStep, StepStatus.Failed, "Backup validation failed: " + validation.Summary, onStepUpdate);
                result.Steps.Add(validateStep);
                result.Success = false;
                result.Summary = "Restoration aborted because the selected backup failed integrity validation.";
                sw.Stop();
                result.DurationMs = sw.ElapsedMilliseconds;
                return result;
            }
            FinishStep(validateStep, StepStatus.Succeeded, validation.Summary, onStepUpdate);
            result.Steps.Add(validateStep);

            CapturedSystemState snap = backup.SystemState;

            // Step 2: Restore wallpaper
            var wpStep = CreateStep("Restore wallpaper", onStepUpdate);
            if (!string.IsNullOrWhiteSpace(snap.WallpaperPath))
            {
                string wpToApply = File.Exists(snap.WallpaperPath)
                    ? snap.WallpaperPath
                    : _backupService.ResolveBackedUpFile(backup, snap.WallpaperPath);

                if (!string.IsNullOrWhiteSpace(wpToApply))
                {
                    string err;
                    bool tile = snap.TileWallpaper == "1";
                    if (_appearance.SetWallpaper(wpToApply, snap.WallpaperStyle, tile, out err))
                    {
                        FinishStep(wpStep, StepStatus.Succeeded, "Restored: " + Path.GetFileName(wpToApply), onStepUpdate);
                    }
                    else
                    {
                        result.HadWarnings = true;
                        FinishStep(wpStep, StepStatus.Warning, err, onStepUpdate);
                    }
                }
                else
                {
                    result.HadWarnings = true;
                    FinishStep(wpStep, StepStatus.Warning, "Original wallpaper file is no longer available.", onStepUpdate);
                }
            }
            else
            {
                FinishStep(wpStep, StepStatus.Skipped, "No wallpaper recorded in snapshot.", onStepUpdate);
            }
            result.Steps.Add(wpStep);

            // Step 3: Restore Windows appearance values
            var themeStep = CreateStep("Restore theme & transparency", onStepUpdate);
            var notes = new List<string>();
            var warnings = new List<string>();

            if (snap.SystemUsesLightTheme.HasValue)
            {
                string err;
                if (_appearance.SetThemeMode(snap.SystemUsesLightTheme.Value == 0, out err))
                {
                    notes.Add(snap.SystemUsesLightTheme.Value == 0 ? "Dark mode" : "Light mode");
                }
                else warnings.Add(err);
            }
            if (snap.EnableTransparency.HasValue)
            {
                string err;
                if (_appearance.SetTransparency(snap.EnableTransparency.Value == 1, out err))
                {
                    notes.Add("Transparency " + (snap.EnableTransparency.Value == 1 ? "On" : "Off"));
                }
                else warnings.Add(err);
            }
            if (snap.ColorPrevalence.HasValue)
            {
                string err;
                if (_appearance.SetTaskbarAccent(snap.ColorPrevalence.Value == 1, null, out err))
                {
                    notes.Add("Taskbar accent restored");
                }
                else warnings.Add(err);
            }

            if (warnings.Count > 0)
            {
                result.HadWarnings = true;
                FinishStep(themeStep, StepStatus.Warning, string.Join("; ", warnings), onStepUpdate);
            }
            else if (notes.Count > 0)
            {
                FinishStep(themeStep, StepStatus.Succeeded, string.Join(", ", notes), onStepUpdate);
            }
            else
            {
                FinishStep(themeStep, StepStatus.Skipped, "No theme values recorded.", onStepUpdate);
            }
            result.Steps.Add(themeStep);

            // Step 4: Restore desktop icons & shortcut Hidden flags
            var iconStep = CreateStep("Restore desktop icons & shortcuts", onStepUpdate);
            var iconWarns = new List<string>();
            if (snap.DesktopIconsHidden.HasValue)
            {
                string err;
                if (!_appearance.SetDesktopIconsHidden(snap.DesktopIconsHidden.Value, out err))
                {
                    iconWarns.Add(err);
                }
            }
            if (snap.DesktopShortcuts != null)
            {
                foreach (var sc in snap.DesktopShortcuts)
                {
                    if (!File.Exists(sc.FullPath)) continue;
                    bool prev;
                    string err;
                    if (!_appearance.SetShortcutHidden(sc.FullPath, sc.WasHidden, out prev, out err))
                    {
                        iconWarns.Add(err);
                    }
                }
            }
            if (snap.SystemIcons != null && config.ApplyCustomSystemIcons)
            {
                string err;
                if (!_appearance.RestoreSystemIcons(snap.SystemIcons, out err))
                {
                    iconWarns.Add(err);
                }
                try
                {
                    var shortcutIconSvc = new ShortcutIconThemeService(_directories, _logger, _appearance);
                    string scMsg;
                    shortcutIconSvc.RestoreOriginalIcons(out scMsg);
                }
                catch { }
            }
            if (iconWarns.Count > 0)
            {
                result.HadWarnings = true;
                FinishStep(iconStep, StepStatus.Warning, string.Join("; ", iconWarns), onStepUpdate);
            }
            else
            {
                FinishStep(iconStep, StepStatus.Succeeded, "Desktop icon visibility restored.", onStepUpdate);
            }
            result.Steps.Add(iconStep);

            // Step 5: Restore Rainmeter running state & active skins
            var rmStep = CreateStep("Restore Rainmeter state", onStepUpdate);
            if (!string.IsNullOrWhiteSpace(snap.RainmeterExePath) && File.Exists(snap.RainmeterExePath))
            {
                if (snap.RainmeterWasRunning)
                {
                    string err;
                    if (_rainmeter.Launch(snap.RainmeterExePath, 8000, out err))
                    {
                        int count = 0;
                        string detail = "Rainmeter restored.";
                        if (snap.ActiveRainmeterSkins != null && snap.ActiveRainmeterSkins.Count > 0)
                        {
                            _rainmeter.ActivateSkins(snap.RainmeterExePath, snap.ActiveRainmeterSkins, out detail, out count);
                            _rainmeter.ShowSkins(snap.RainmeterExePath, snap.ActiveRainmeterSkins, out detail, out count);
                        }
                        FinishStep(rmStep, StepStatus.Succeeded, detail, onStepUpdate);
                    }
                    else
                    {
                        result.HadWarnings = true;
                        FinishStep(rmStep, StepStatus.Warning, err, onStepUpdate);
                    }
                }
                else
                {
                    if (_rainmeter.IsRunning())
                    {
                        string err;
                        _rainmeter.Quit(snap.RainmeterExePath, 5000, out err);
                    }
                    FinishStep(rmStep, StepStatus.Succeeded, "Rainmeter returned to stopped state.", onStepUpdate);
                }
            }
            else
            {
                FinishStep(rmStep, StepStatus.Skipped, "No Rainmeter executable recorded in snapshot.", onStepUpdate);
            }
            result.Steps.Add(rmStep);

            // Step 6: Restore cursor scheme if recorded and opted in
            if (config.ApplyCursorScheme && snap.CursorScheme != null && snap.CursorScheme.Values.Count > 0)
            {
                var curStep = CreateStep("Restore cursor scheme", onStepUpdate);
                string err;
                if (_appearance.ApplyCursorScheme(snap.CursorScheme.SchemeName, snap.CursorScheme.Values, out err))
                {
                    FinishStep(curStep, StepStatus.Succeeded, "Restored cursor scheme '" + snap.CursorScheme.SchemeName + "'.", onStepUpdate);
                }
                else
                {
                    result.HadWarnings = true;
                    FinishStep(curStep, StepStatus.Warning, err, onStepUpdate);
                }
                result.Steps.Add(curStep);
            }

            ClearPendingTransaction();
            sw.Stop();

            state.CurrentMode = modeLabelOverride ?? backup.ModeAtCapture;
            state.LastSuccessfulSwitchUtc = _clock.UtcNow.ToString("o");
            state.LastSwitchDirection = "Restore (" + backup.Name + ")";
            state.LastSwitchDurationMs = sw.ElapsedMilliseconds;
            _configService.SaveState(state);

            result.Success = true;
            result.ResultingMode = state.CurrentMode;
            result.DurationMs = sw.ElapsedMilliseconds;
            result.Summary = string.Format("Restored from backup '{0}' ({1} ms).", backup.Name, result.DurationMs);
            _logger.Success("Recovery", result.Summary);
            return result;
        }

        private void ApplyRainmeterStep(
            DesktopMode targetMode,
            AppConfig config,
            AppState state,
            SwitchStepResult step,
            SwitchResult result,
            Action<SwitchStepResult> onStepUpdate)
        {
            var detected = _rainmeter.Detect(config);
            if (!detected.IsInstalled)
            {
                result.HadWarnings = true;
                FinishStep(step, StepStatus.Warning, "Rainmeter not detected. Select Rainmeter.exe in Settings if installed.", onStepUpdate);
                return;
            }

            string exe = detected.ExePath;
            var activeNow = detected.ActiveSkins.Select(s => s.ConfigName).ToList();

            if (targetMode == DesktopMode.Work)
            {
                // Save active skins before hiding/unloading so Pink Mode restores exact same set!
                if (activeNow.Count > 0)
                {
                    state.LastActiveRainmeterSkins = activeNow;
                }

                if (!detected.IsRunning)
                {
                    _logger.Info("Rainmeter", "Rainmeter is not running (already hidden).");
                    FinishStep(step, StepStatus.Skipped, "Rainmeter is not running (already hidden).", onStepUpdate);
                    return;
                }

                var targets = new List<string>();
                if (config.WorkSkinsToHide != null && config.WorkSkinsToHide.Count > 0 && !config.ManageAllActiveSkins)
                {
                    targets.AddRange(config.WorkSkinsToHide);
                }
                else
                {
                    targets.AddRange(activeNow);
                    // Also hide any user-checked Pink skins or previously activated skins even if Rainmeter hasn't flushed Rainmeter.ini yet
                    if (state.LastActiveRainmeterSkins != null && state.LastActiveRainmeterSkins.Count > 0)
                    {
                        targets.AddRange(state.LastActiveRainmeterSkins);
                    }
                    if (targets.Count == 0 && config.PinkSkinsToShow != null && config.PinkSkinsToShow.Count > 0)
                    {
                        targets.AddRange(config.PinkSkinsToShow);
                    }
                }
                targets = targets.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                if (config.RainmeterStrategy == RainmeterSwitchStrategy.StopStart ||
                    config.RainmeterStrategy == RainmeterSwitchStrategy.UnloadLoad)
                {
                    // Collect EVERY active + known skin so Active=0 is guaranteed in Rainmeter.ini on exit
                    var allToUnload = new HashSet<string>(targets, StringComparer.OrdinalIgnoreCase);
                    foreach (string a in activeNow) allToUnload.Add(a);
                    if (config.WorkSkinsToHide != null)
                    {
                        foreach (string w in config.WorkSkinsToHide) allToUnload.Add(w);
                    }
                    if (config.PinkSkinsToShow != null)
                    {
                        foreach (string p in config.PinkSkinsToShow) allToUnload.Add(p);
                    }
                    if (state.LastActiveRainmeterSkins != null)
                    {
                        foreach (string l in state.LastActiveRainmeterSkins) allToUnload.Add(l);
                    }

                    string detail;
                    int count;
                    bool okDeact = _rainmeter.DeactivateSkins(exe, allToUnload.ToList(), out detail, out count);
                    System.Threading.Thread.Sleep(250);

                    string quitErr;
                    bool okQuit = _rainmeter.Quit(exe, 6000, out quitErr);
                    state.LastActiveRainmeterSkins = new List<string>();

                    if (okQuit)
                    {
                        FinishStep(step, StepStatus.Succeeded,
                            string.Format("Unloaded {0} skin(s) and stopped Rainmeter cleanly (Normal Mode stays widget-free after reboot).", count),
                            onStepUpdate);
                    }
                    else
                    {
                        result.HadWarnings = true;
                        FinishStep(step, StepStatus.Warning, detail + " | " + quitErr, onStepUpdate);
                    }
                }
                else
                {
                    string detail;
                    int count;
                    bool ok = _rainmeter.HideSkins(exe, targets, out detail, out count);
                    if (!ok) result.HadWarnings = true;
                    FinishStep(step, ok ? StepStatus.Succeeded : StepStatus.Warning, detail, onStepUpdate);
                }
            }
            else // Pink Mode
            {
                bool wasRunning = detected.IsRunning;
                if (!wasRunning)
                {
                    string launchErr;
                    if (!_rainmeter.Launch(exe, 8000, out launchErr))
                    {
                        result.HadWarnings = true;
                        FinishStep(step, StepStatus.Warning, launchErr, onStepUpdate);
                        return;
                    }
                }

                // Determine exact skins to restore without touching any .ini file
                var targets = new List<string>();
                if (!config.ManageAllActiveSkins && config.PinkSkinsToShow != null && config.PinkSkinsToShow.Count > 0)
                {
                    targets.AddRange(config.PinkSkinsToShow);
                }
                else if (state.LastActiveRainmeterSkins != null && state.LastActiveRainmeterSkins.Count > 0)
                {
                    targets.AddRange(state.LastActiveRainmeterSkins);
                }
                else if (activeNow.Count > 0)
                {
                    targets.AddRange(activeNow);
                }
                else if (config.PinkSkinsToShow != null && config.PinkSkinsToShow.Count > 0)
                {
                    // Fallback when Rainmeter.ini has Active=0 for everything but the user selected skins in Settings!
                    targets.AddRange(config.PinkSkinsToShow);
                }

                // Filter out missing skins gracefully instead of failing the switch
                var installedNames = new HashSet<string>(detected.InstalledSkins.Select(s => s.ConfigName), StringComparer.OrdinalIgnoreCase);
                var existingTargets = new List<string>();
                var missingSkins = new List<string>();
                foreach (string t in targets.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (installedNames.Count == 0 || installedNames.Contains(t))
                    {
                        existingTargets.Add(t);
                    }
                    else
                    {
                        missingSkins.Add(t);
                        _logger.Warn("Rainmeter", "Configured skin was not found and was skipped: " + t);
                    }
                }

                if (config.RainmeterStrategy == RainmeterSwitchStrategy.StopStart)
                {
                    string msg = wasRunning ? "Rainmeter already running with your saved layout." : "Rainmeter launched with your exact saved layout.";
                    if (missingSkins.Count > 0)
                    {
                        result.HadWarnings = true;
                        FinishStep(step, StepStatus.Warning, msg + " Missing skins skipped: " + missingSkins.Count, onStepUpdate);
                    }
                    else
                    {
                        FinishStep(step, StepStatus.Succeeded, msg, onStepUpdate);
                    }
                }
                else if (config.RainmeterStrategy == RainmeterSwitchStrategy.UnloadLoad)
                {
                    // Deactivate any leftover non-target skins (e.g. default illustro) without deleting files
                    var targetSet = new HashSet<string>(existingTargets, StringComparer.OrdinalIgnoreCase);
                    var extrasToDeactivate = activeNow.Where(a => !targetSet.Contains(a)).ToList();
                    if (extrasToDeactivate.Count > 0)
                    {
                        string exDetail;
                        int exCount;
                        _rainmeter.DeactivateSkins(exe, extrasToDeactivate, out exDetail, out exCount);
                    }

                    string detail;
                    int count;
                    bool ok = _rainmeter.ActivateSkins(exe, existingTargets, out detail, out count);
                    if (ok && existingTargets.Count > 0)
                    {
                        System.Threading.Thread.Sleep(200);
                        string showDetail;
                        int showCount;
                        _rainmeter.ShowSkins(exe, existingTargets, out showDetail, out showCount);
                        state.LastActiveRainmeterSkins = existingTargets.ToList();
                    }
                    if (!ok || missingSkins.Count > 0) result.HadWarnings = true;
                    if (missingSkins.Count > 0) detail += " (Skipped missing: " + string.Join(", ", missingSkins) + ")";
                    FinishStep(step, (ok && missingSkins.Count == 0) ? StepStatus.Succeeded : StepStatus.Warning, detail, onStepUpdate);
                }
                else
                {
                    // IMPORTANT: !Show only reveals skins that are already loaded (Active=1).
                    // If a target skin isn't currently active in Rainmeter.ini, activate it first so it actually appears!
                    var activeSet = new HashSet<string>(activeNow, StringComparer.OrdinalIgnoreCase);
                    var needActivate = existingTargets.Where(t => !activeSet.Contains(t)).ToList();
                    if (needActivate.Count > 0)
                    {
                        string actDetail;
                        int actCount;
                        _rainmeter.ActivateSkins(exe, needActivate, out actDetail, out actCount);
                    }

                    if (existingTargets.Count > 0)
                    {
                        state.LastActiveRainmeterSkins = existingTargets.ToList();
                    }

                    string detail;
                    int count;
                    bool ok = _rainmeter.ShowSkins(exe, existingTargets, out detail, out count);

                    // Auto-arrange PinkPrincess widgets neatly so they never stack at (0, 0) on Pink Mode activation!
                    if (existingTargets.Any(t => t.StartsWith(@"PinkPrincess\", StringComparison.OrdinalIgnoreCase)))
                    {
                        try
                        {
                            System.Threading.Thread.Sleep(350);
                            var studio = new PinkPrincessStudioService(_logger, _rainmeter);
                            var layout = PinkPrincessStudioService.GetDefaultWidgets()
                                .Where(w => existingTargets.Contains(w.ConfigName, StringComparer.OrdinalIgnoreCase))
                                .ToList();
                            foreach (var w in layout)
                            {
                                w.IsVisible = true;
                            }
                            string arrangeMsg;
                            studio.ActivateAndArrange(config, layout, false, out arrangeMsg);
                        }
                        catch { }
                    }

                    if (!ok || missingSkins.Count > 0) result.HadWarnings = true;
                    if (missingSkins.Count > 0) detail += " (Skipped missing: " + string.Join(", ", missingSkins) + ")";
                    FinishStep(step, (ok && missingSkins.Count == 0) ? StepStatus.Succeeded : StepStatus.Warning, detail, onStepUpdate);
                }
            }
        }

        private void ApplyDesktopIconsStep(
            DesktopMode targetMode,
            AppConfig config,
            AppState state,
            BackupManifest preSwitchBackup,
            SwitchStepResult step,
            SwitchResult result,
            Action<SwitchStepResult> onStepUpdate)
        {
            var notes = new List<string>();
            var warnings = new List<string>();

            if (config.HideAllDesktopIconsInWorkMode)
            {
                bool shouldHide = targetMode == DesktopMode.Work;
                string err;
                if (_appearance.SetDesktopIconsHidden(shouldHide, out err))
                {
                    notes.Add(shouldHide ? "All desktop icons hidden" : "Desktop icons shown");
                }
                else
                {
                    warnings.Add(err);
                }
            }

            if (config.HideSelectedShortcutsInWorkMode && config.ShortcutsToHideInWorkMode != null && config.ShortcutsToHideInWorkMode.Count > 0)
            {
                if (targetMode == DesktopMode.Work)
                {
                    var recorded = new List<DesktopShortcutSnapshot>();
                    int hiddenCount = 0;
                    foreach (string scPath in config.ShortcutsToHideInWorkMode)
                    {
                        if (!File.Exists(scPath))
                        {
                            warnings.Add("Missing shortcut: " + Path.GetFileName(scPath));
                            continue;
                        }
                        bool prev;
                        string err;
                        if (_appearance.SetShortcutHidden(scPath, true, out prev, out err))
                        {
                            recorded.Add(new DesktopShortcutSnapshot
                            {
                                FullPath = scPath,
                                FileName = Path.GetFileName(scPath),
                                WasHidden = prev
                            });
                            hiddenCount++;
                        }
                        else
                        {
                            warnings.Add(err);
                        }
                    }
                    state.LastDesktopShortcutStates = recorded;
                    notes.Add("Hidden " + hiddenCount + " selected shortcut(s)");
                }
                else // Pink Mode: restore exact prior Hidden attribute
                {
                    var toRestore = (state.LastDesktopShortcutStates != null && state.LastDesktopShortcutStates.Count > 0)
                        ? state.LastDesktopShortcutStates
                        : config.ShortcutsToHideInWorkMode.Select(p => new DesktopShortcutSnapshot { FullPath = p, WasHidden = false }).ToList();

                    int restoredCount = 0;
                    foreach (var sc in toRestore)
                    {
                        if (!File.Exists(sc.FullPath)) continue;
                        bool prev;
                        string err;
                        if (_appearance.SetShortcutHidden(sc.FullPath, sc.WasHidden, out prev, out err))
                        {
                            restoredCount++;
                        }
                        else
                        {
                            warnings.Add(err);
                        }
                    }
                    notes.Add("Restored " + restoredCount + " shortcut(s)");
                }
            }

            if (notes.Count == 0 && warnings.Count == 0)
            {
                FinishStep(step, StepStatus.Skipped, "No desktop icon visibility changes configured.", onStepUpdate);
            }
            else if (warnings.Count > 0)
            {
                result.HadWarnings = true;
                FinishStep(step, StepStatus.Warning, string.Join(", ", notes) + " | Warning: " + string.Join("; ", warnings), onStepUpdate);
            }
            else
            {
                FinishStep(step, StepStatus.Succeeded, string.Join(", ", notes) + ".", onStepUpdate);
            }
        }

        private SwitchResult RollbackSwitch(
            BackupManifest preSwitchBackup,
            SwitchResult result,
            AppState state,
            Action<SwitchStepResult> onStepUpdate,
            Stopwatch sw,
            string reason)
        {
            _logger.Warn("Rollback", reason);
            var rbStep = CreateStep("Automatic rollback", onStepUpdate);

            if (preSwitchBackup != null && preSwitchBackup.SystemState != null)
            {
                var snap = preSwitchBackup.SystemState;
                string wpErr;
                bool ok = string.IsNullOrWhiteSpace(snap.WallpaperPath)
                    || _appearance.SetWallpaper(snap.WallpaperPath, snap.WallpaperStyle, snap.TileWallpaper == "1", out wpErr);

                if (ok)
                {
                    result.RolledBack = true;
                    FinishStep(rbStep, StepStatus.RolledBack, "Previous desktop state restored safely.", onStepUpdate);
                }
                else
                {
                    FinishStep(rbStep, StepStatus.Failed, "Automatic rollback could not fully restore wallpaper. Use Recovery tab.", onStepUpdate);
                }
            }
            else
            {
                FinishStep(rbStep, StepStatus.Warning, "No pre-switch snapshot available for automatic rollback.", onStepUpdate);
            }

            result.Steps.Add(rbStep);
            ClearPendingTransaction();
            sw.Stop();
            result.DurationMs = sw.ElapsedMilliseconds;
            result.Success = false;
            result.ResultingMode = state.CurrentMode;
            result.Summary = reason + (result.RolledBack ? " Previous state was restored." : "");
            return result;
        }

        private static SwitchStepResult CreateStep(string name, Action<SwitchStepResult> onStepUpdate)
        {
            var step = new SwitchStepResult { Name = name, Status = StepStatus.Running, Detail = "In progress..." };
            onStepUpdate?.Invoke(step);
            return step;
        }

        private static void FinishStep(SwitchStepResult step, StepStatus status, string detail, Action<SwitchStepResult> onStepUpdate)
        {
            step.Status = status;
            step.Detail = detail ?? string.Empty;
            onStepUpdate?.Invoke(step);
        }
    }
}
