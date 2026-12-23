using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using PinkMode.Helpers;
using PinkMode.Models;

namespace PinkMode.Services
{
    public class PinkThemePreset : ObservableObject
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string SwatchPrimaryHex { get; set; } = "#FF4D94";
        public string SwatchBgHex { get; set; } = "#2A081A";
        public string AppAccentHex { get; set; } = "#FF4D94";
    }

    public class StudioWidgetItem : ObservableObject
    {
        private bool _isVisible = true;
        public string Id { get; set; } = string.Empty;
        public string ConfigName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int TargetX { get; set; }
        public int TargetY { get; set; }

        public bool IsVisible
        {
            get { return _isVisible; }
            set { SetProperty(ref _isVisible, value); }
        }
    }

    public class TodoTaskItem : ObservableObject
    {
        private bool _isDone;
        private string _text = string.Empty;

        public bool IsDone
        {
            get { return _isDone; }
            set { SetProperty(ref _isDone, value); }
        }

        public string Text
        {
            get { return _text; }
            set { SetProperty(ref _text, value); }
        }
    }

    public class PinkPrincessStudioService
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RainmeterRunValueName = "Rainmeter";

        private static readonly string[] DefaultIllustroConfigs =
        {
            @"illustro\Clock",
            @"illustro\Disk",
            @"illustro\Google",
            @"illustro\Network",
            @"illustro\Recycle Bin",
            @"illustro\System",
            @"illustro\Welcome"
        };

        private static readonly string[] LegacyCherryConfigs =
        {
            @"CherryLuxury\Clock",
            @"CherryLuxury\Network",
            @"CherryLuxury\System"
        };

        private readonly ILogger _logger;
        private readonly IRainmeterService _rainmeter;

        public PinkPrincessStudioService(ILogger logger, IRainmeterService rainmeter)
        {
            _logger = logger;
            _rainmeter = rainmeter;
        }

        public static List<PinkThemePreset> GetThemes()
        {
            return new List<PinkThemePreset>
            {
                new PinkThemePreset
                {
                    Id = "CherryVelvet",
                    DisplayName = "Cherry Velvet",
                    Description = "Dark cherry glass, hot rose neon & burgundy glow",
                    FileName = "CherryVelvet.inc",
                    SwatchPrimaryHex = "#FF5FAC",
                    SwatchBgHex = "#2A081A",
                    AppAccentHex = "#FF4D94"
                },
                new PinkThemePreset
                {
                    Id = "CoquettePearl",
                    DisplayName = "Coquette Pearl",
                    Description = "Soft blush pearl glass, champagne white & satin rose",
                    FileName = "CoquettePearl.inc",
                    SwatchPrimaryHex = "#DA4A8E",
                    SwatchBgHex = "#F5D7E6",
                    AppAccentHex = "#F284B6"
                },
                new PinkThemePreset
                {
                    Id = "MidnightRose",
                    DisplayName = "Midnight Rose",
                    Description = "Obsidian plum glass with diamond orchid highlights",
                    FileName = "MidnightRose.inc",
                    SwatchPrimaryHex = "#EE70CA",
                    SwatchBgHex = "#1B0B24",
                    AppAccentHex = "#D966D9"
                },
                new PinkThemePreset
                {
                    Id = "StrawberryMilk",
                    DisplayName = "Strawberry Milk",
                    Description = "Creamy pastel pink glass & sweet berry typography",
                    FileName = "StrawberryMilk.inc",
                    SwatchPrimaryHex = "#EB487E",
                    SwatchBgHex = "#FFE3EC",
                    AppAccentHex = "#F43F7A"
                }
            };
        }

        public static List<StudioWidgetItem> GetDefaultWidgets()
        {
            // Dynamic DPI-aware working area (e.g. 1536x816 at 125% scaling, 1920x1032 at 100%)
            int workW = 1536;
            int workH = 816;
            try
            {
                var wa = System.Windows.SystemParameters.WorkArea;
                if (wa.Width >= 800) workW = (int)Math.Round(wa.Width);
                if (wa.Height >= 600) workH = (int)Math.Round(wa.Height);
            }
            catch { }

            int rightColX = Math.Max(304, workW - 304);
            int secondColX = Math.Max(260, workW - 604);
            int clockX = Math.Max(220, Math.Min(secondColX - 400, (workW / 2) - 300));
            int accentX = secondColX + 46;
            int musicY = 262;
            int todoY = Math.Min(workH - 242, 478);

            return new List<StudioWidgetItem>
            {
                new StudioWidgetItem { Id = "Clock", ConfigName = @"PinkPrincess\Clock", DisplayName = "Clock & Date", Description = "Refined serif clock with soft pink glow, date & greeting", TargetX = clockX, TargetY = 36, IsVisible = true },
                new StudioWidgetItem { Id = "System", ConfigName = @"PinkPrincess\System", DisplayName = "System Monitor", Description = "CPU, exact RAM GB/%, honest RTX 3050 HWiNFO64 GPU & fixed Disk C:", TargetX = secondColX, TargetY = 28, IsVisible = true },
                new StudioWidgetItem { Id = "Network", ConfigName = @"PinkPrincess\Network", DisplayName = "Network Monitor", Description = "Auto adapter, true Mbps, smooth dual graph (no public IP)", TargetX = rightColX, TargetY = 28, IsVisible = true },
                new StudioWidgetItem { Id = "Music", ConfigName = @"PinkPrincess\Music", DisplayName = "Music Player", Description = "Real Spotify & Windows 11 media art, track info & controls", TargetX = rightColX, TargetY = musicY, IsVisible = true },
                new StudioWidgetItem { Id = "Todo", ConfigName = @"PinkPrincess\Todo", DisplayName = "To-Do List", Description = "Persistent desktop checklist with toggle, add & delete (×)", TargetX = rightColX, TargetY = todoY, IsVisible = true },
                new StudioWidgetItem { Id = "Accent", ConfigName = @"PinkPrincess\Accent", DisplayName = "Theme Switcher Pill", Description = "Click to cycle Cherry Velvet / Coquette Pearl / Midnight Rose / Strawberry Milk", TargetX = accentX, TargetY = 316, IsVisible = true }
            };
        }

        public string GetSuiteRoot(AppConfig config)
        {
            string skinsDir = config?.RainmeterSkinsDirectory;
            if (string.IsNullOrWhiteSpace(skinsDir))
            {
                skinsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Rainmeter", "Skins");
            }
            return Path.Combine(skinsDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), "PinkPrincess");
        }

        public bool IsSuiteInstalled(AppConfig config)
        {
            string root = GetSuiteRoot(config);
            return Directory.Exists(root) && File.Exists(Path.Combine(root, "@Resources", "ActiveTheme.inc"));
        }

        public bool ApplyTheme(AppConfig config, PinkThemePreset preset, out string message)
        {
            if (preset == null)
            {
                message = "No theme selected.";
                return false;
            }

            string suiteRoot = GetSuiteRoot(config);
            string themePath = Path.Combine(suiteRoot, "@Resources", "Themes", preset.FileName);
            string activePath = Path.Combine(suiteRoot, "@Resources", "ActiveTheme.inc");

            if (!File.Exists(themePath))
            {
                message = "Theme file not found: " + themePath;
                _logger.Warn("Studio", message);
                return false;
            }

            try
            {
                string content = File.ReadAllText(themePath, Encoding.UTF8);
                File.WriteAllText(activePath, content, new UTF8Encoding(true));

                string exe = ResolveRainmeterExe(config);
                if (!string.IsNullOrEmpty(exe) && _rainmeter.IsRunning())
                {
                    SendBang(exe, "!RefreshGroup \"PinkPrincess\"");
                }

                message = "Applied '" + preset.DisplayName + "' theme across all PinkPrincess widgets.";
                _logger.Success("Studio", message);
                return true;
            }
            catch (Exception ex)
            {
                message = "Could not apply theme: " + ex.Message;
                _logger.Error("Studio", message);
                return false;
            }
        }

        public bool ActivateAndArrange(AppConfig config, IEnumerable<StudioWidgetItem> widgets, bool disableIllustro, out string message)
        {
            string exe = ResolveRainmeterExe(config);
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
            {
                message = "Rainmeter.exe not found. Detect or select it in Settings first.";
                return false;
            }

            if (!_rainmeter.IsRunning())
            {
                string launchErr;
                if (!_rainmeter.Launch(exe, 8000, out launchErr))
                {
                    message = "Could not launch Rainmeter: " + launchErr;
                    return false;
                }
            }

            if (disableIllustro)
            {
                string detail;
                int cnt;
                _rainmeter.DeactivateSkins(exe, DefaultIllustroConfigs, out detail, out cnt);
                _rainmeter.DeactivateSkins(exe, LegacyCherryConfigs, out detail, out cnt);
            }

            int shown = 0;
            int hidden = 0;
            var freshPositions = GetDefaultWidgets().ToDictionary(x => x.ConfigName, StringComparer.OrdinalIgnoreCase);

            // First pass: activate/deactivate
            var toPosition = new List<StudioWidgetItem>();
            foreach (var w in widgets)
            {
                if (w.IsVisible)
                {
                    if (freshPositions.ContainsKey(w.ConfigName))
                    {
                        w.TargetX = freshPositions[w.ConfigName].TargetX;
                        w.TargetY = freshPositions[w.ConfigName].TargetY;
                    }
                    SendBang(exe, string.Format("!ActivateConfig \"{0}\"", w.ConfigName));
                    toPosition.Add(w);
                    shown++;
                }
                else
                {
                    SendBang(exe, string.Format("!DeactivateConfig \"{0}\"", w.ConfigName));
                    hidden++;
                }
            }

            // Let newly created Rainmeter skin windows finish initializing before sending !Move
            Thread.Sleep(450);

            foreach (var w in toPosition)
            {
                SendBang(exe, string.Format("!Move {0} {1} \"{2}\"", w.TargetX, w.TargetY, w.ConfigName));
                SendBang(exe, string.Format("!Show \"{0}\"", w.ConfigName));
                _logger.Info("Studio", string.Format("Positioned {0} at ({1}, {2})", w.ConfigName, w.TargetX, w.TargetY));
            }

            message = string.Format("Arranged {0} widget(s) neatly across your screen ({1} hidden).", shown, hidden);
            _logger.Success("Studio", message);
            return true;
        }

        public bool SetWidgetVisibility(AppConfig config, StudioWidgetItem widget, out string message)
        {
            string exe = ResolveRainmeterExe(config);
            if (string.IsNullOrEmpty(exe) || !_rainmeter.IsRunning())
            {
                message = "Widget preference updated (will apply when Rainmeter runs).";
                return true;
            }

            if (widget.IsVisible)
            {
                SendBang(exe, string.Format("!ActivateConfig \"{0}\"", widget.ConfigName));
                Thread.Sleep(90);
                SendBang(exe, string.Format("!Move {0} {1} \"{2}\"", widget.TargetX, widget.TargetY, widget.ConfigName));
                SendBang(exe, string.Format("!Show \"{0}\"", widget.ConfigName));
                message = "Shown " + widget.DisplayName + ".";
            }
            else
            {
                SendBang(exe, string.Format("!DeactivateConfig \"{0}\"", widget.ConfigName));
                message = "Hidden " + widget.DisplayName + ".";
            }
            _logger.Info("Studio", message);
            return true;
        }

        public bool DisableDuplicateIllustro(AppConfig config, out string message)
        {
            string exe = ResolveRainmeterExe(config);
            if (string.IsNullOrEmpty(exe) || !_rainmeter.IsRunning())
            {
                message = "Rainmeter is not running right now.";
                return false;
            }

            string detail;
            int count;
            _rainmeter.DeactivateSkins(exe, DefaultIllustroConfigs, out detail, out count);
            _rainmeter.DeactivateSkins(exe, LegacyCherryConfigs, out detail, out count);
            message = "Deactivated default illustro and legacy stacked widgets (files preserved safely).";
            _logger.Success("Studio", message);
            return true;
        }

        public bool RollbackToCherryLuxury(AppConfig config, out string message)
        {
            string exe = ResolveRainmeterExe(config);
            if (string.IsNullOrEmpty(exe) || !_rainmeter.IsRunning())
            {
                message = "Start Rainmeter first to switch back to CherryLuxury.";
                return false;
            }

            string detail;
            int count;
            _rainmeter.DeactivateSkins(exe, GetDefaultWidgets().Select(w => w.ConfigName), out detail, out count);
            _rainmeter.ActivateSkins(exe, LegacyCherryConfigs, out detail, out count);
            message = "Rolled back to your untouched original CherryLuxury widgets.";
            _logger.Success("Studio", message);
            return true;
        }

        public List<TodoTaskItem> LoadTasks(AppConfig config)
        {
            var list = new List<TodoTaskItem>();
            string path = Path.Combine(GetSuiteRoot(config), "@Resources", "tasks.txt");
            if (!File.Exists(path)) return list;

            try
            {
                foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = rawLine.Trim('\uFEFF', '\r', '\n');
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    int pipe = line.IndexOf('|');
                    if (pipe == 1 && (line[0] == '0' || line[0] == '1'))
                    {
                        list.Add(new TodoTaskItem
                        {
                            IsDone = line[0] == '1',
                            Text = line.Substring(2)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Studio", "Could not read tasks.txt: " + ex.Message);
            }
            return list;
        }

        public bool SaveTasks(AppConfig config, IEnumerable<TodoTaskItem> tasks, out string message)
        {
            string path = Path.Combine(GetSuiteRoot(config), "@Resources", "tasks.txt");
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                var lines = (tasks ?? Enumerable.Empty<TodoTaskItem>())
                    .Where(t => !string.IsNullOrWhiteSpace(t.Text))
                    .Select(t => (t.IsDone ? "1" : "0") + "|" + t.Text.Replace("|", "/").Trim())
                    .ToArray();

                File.WriteAllLines(path, lines, new UTF8Encoding(false));

                string exe = ResolveRainmeterExe(config);
                if (!string.IsNullOrEmpty(exe) && _rainmeter.IsRunning())
                {
                    SendBang(exe, "!CommandMeasure MeasureTodoScript \"ReloadFromDisk()\" \"PinkPrincess\\Todo\"");
                }

                message = "Saved " + lines.Length + " task(s) and synced to desktop.";
                _logger.Success("Studio", message);
                return true;
            }
            catch (Exception ex)
            {
                message = "Failed to save tasks: " + ex.Message;
                _logger.Error("Studio", message);
                return false;
            }
        }

        public bool IsRainmeterAutoStartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    object val = key?.GetValue(RainmeterRunValueName);
                    return val != null && !string.IsNullOrWhiteSpace(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public bool SetRainmeterAutoStart(AppConfig config, bool enable, out string message)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null)
                    {
                        message = "Could not open HKCU Run registry key.";
                        return false;
                    }

                    if (enable)
                    {
                        string exe = ResolveRainmeterExe(config);
                        if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
                        {
                            message = "Rainmeter.exe not found. Set its path in Settings first.";
                            return false;
                        }
                        key.SetValue(RainmeterRunValueName, "\"" + exe + "\"", RegistryValueKind.String);
                        message = "Enabled Rainmeter auto-launch with Windows.";
                    }
                    else
                    {
                        key.DeleteValue(RainmeterRunValueName, false);
                        message = "Disabled Rainmeter auto-launch with Windows.";
                    }
                }
                _logger.Success("Startup", message);
                return true;
            }
            catch (Exception ex)
            {
                message = "Could not update Rainmeter startup setting: " + ex.Message;
                _logger.Error("Startup", message);
                return false;
            }
        }

        private string ResolveRainmeterExe(AppConfig config)
        {
            if (config != null && !string.IsNullOrWhiteSpace(config.RainmeterExePath) && File.Exists(config.RainmeterExePath))
            {
                return config.RainmeterExePath;
            }
            return _rainmeter.Detect(config)?.ExePath ?? string.Empty;
        }

        private void SendBang(string exePath, string arguments)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments,
                    WorkingDirectory = Path.GetDirectoryName(exePath),
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    p?.WaitForExit(3000);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Studio", "Rainmeter bang failed (" + arguments + "): " + ex.Message);
            }
        }
    }
}
