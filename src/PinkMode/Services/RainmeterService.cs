using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using PinkMode.Models;

namespace PinkMode.Services
{
    public class RainmeterService : IRainmeterService
    {
        private static readonly HashSet<string> ReservedIniSections = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Rainmeter", "TrayMeasure", "Variables", "Metadata"
        };

        private readonly ILogger _logger;

        public RainmeterService(ILogger logger)
        {
            _logger = logger;
        }

        public bool IsRunning()
        {
            return Process.GetProcessesByName("Rainmeter").Length > 0;
        }

        public RainmeterDetectionResult Detect(AppConfig config)
        {
            var result = new RainmeterDetectionResult();
            string exePath = string.Empty;
            string source = "Not detected";

            // 1. User-configured explicit path takes priority if valid
            if (config != null && !string.IsNullOrWhiteSpace(config.RainmeterExePath) && File.Exists(config.RainmeterExePath))
            {
                exePath = Path.GetFullPath(config.RainmeterExePath);
                source = "Configured path";
            }

            // 2. Running process
            if (string.IsNullOrEmpty(exePath))
            {
                var procs = Process.GetProcessesByName("Rainmeter");
                foreach (var p in procs)
                {
                    try
                    {
                        string mainPath = p.MainModule?.FileName;
                        if (!string.IsNullOrEmpty(mainPath) && File.Exists(mainPath))
                        {
                            exePath = mainPath;
                            source = "Running process";
                            break;
                        }
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
            }

            // 3. Registry uninstall / Rainmeter keys
            if (string.IsNullOrEmpty(exePath))
            {
                exePath = FindExeInRegistry();
                if (!string.IsNullOrEmpty(exePath))
                {
                    source = "Windows Registry";
                }
            }

            // 4. Common install locations
            if (string.IsNullOrEmpty(exePath))
            {
                string[] candidates =
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Rainmeter", "Rainmeter.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Rainmeter", "Rainmeter.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Rainmeter", "Rainmeter.exe")
                };
                foreach (string c in candidates)
                {
                    if (!string.IsNullOrWhiteSpace(c) && File.Exists(c))
                    {
                        exePath = c;
                        source = "Standard install folder";
                        break;
                    }
                }
            }

            result.IsRunning = IsRunning();
            result.ExePath = exePath;
            result.IsInstalled = !string.IsNullOrEmpty(exePath);
            result.DetectionSource = source;

            // Locate Rainmeter.ini (user-configured -> portable next to exe -> %APPDATA%\Rainmeter\Rainmeter.ini)
            string iniPath = string.Empty;
            if (config != null && !string.IsNullOrWhiteSpace(config.RainmeterIniPath) && File.Exists(config.RainmeterIniPath))
            {
                iniPath = Path.GetFullPath(config.RainmeterIniPath);
            }
            else
            {
                if (!string.IsNullOrEmpty(exePath))
                {
                    string portableIni = Path.Combine(Path.GetDirectoryName(exePath), "Rainmeter.ini");
                    if (File.Exists(portableIni))
                    {
                        iniPath = portableIni;
                    }
                }
                if (string.IsNullOrEmpty(iniPath))
                {
                    string appDataIni = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Rainmeter", "Rainmeter.ini");
                    if (File.Exists(appDataIni))
                    {
                        iniPath = appDataIni;
                    }
                }
            }
            result.IniPath = iniPath;

            // Locate Skins directory (user-configured -> SkinPath inside Rainmeter.ini -> %USERPROFILE%\Documents\Rainmeter\Skins -> portable)
            string skinsDir = string.Empty;
            if (config != null && !string.IsNullOrWhiteSpace(config.RainmeterSkinsDirectory) && Directory.Exists(config.RainmeterSkinsDirectory))
            {
                skinsDir = Path.GetFullPath(config.RainmeterSkinsDirectory);
            }
            else if (!string.IsNullOrEmpty(iniPath) && File.Exists(iniPath))
            {
                skinsDir = ParseSkinPathFromIni(iniPath);
            }

            if (string.IsNullOrEmpty(skinsDir))
            {
                string docsSkins = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Rainmeter", "Skins");
                if (Directory.Exists(docsSkins))
                {
                    skinsDir = docsSkins;
                }
                else if (!string.IsNullOrEmpty(exePath))
                {
                    string portableSkins = Path.Combine(Path.GetDirectoryName(exePath), "Skins");
                    if (Directory.Exists(portableSkins))
                    {
                        skinsDir = portableSkins;
                    }
                }
            }
            result.SkinsDirectory = skinsDir;

            // Read active skins read-only
            List<string> activeConfigs = !string.IsNullOrEmpty(iniPath) && File.Exists(iniPath)
                ? ParseActiveSkinsFromIni(iniPath)
                : new List<string>();

            var activeSet = new HashSet<string>(activeConfigs, StringComparer.OrdinalIgnoreCase);

            foreach (string cfg in activeConfigs)
            {
                string fullSkinPath = ResolveSkinPath(skinsDir, cfg);
                result.ActiveSkins.Add(new RainmeterSkinInfo
                {
                    ConfigName = cfg,
                    IniFileName = Path.GetFileName(fullSkinPath ?? cfg),
                    FullPath = fullSkinPath ?? string.Empty,
                    IsCurrentlyActive = true,
                    FileExists = !string.IsNullOrEmpty(fullSkinPath) && File.Exists(fullSkinPath)
                });
            }

            if (!string.IsNullOrEmpty(skinsDir) && Directory.Exists(skinsDir))
            {
                result.InstalledSkins = EnumerateInstalledSkins(skinsDir, activeSet);
            }

            return result;
        }

        public List<string> ParseActiveSkinsFromIni(string iniPath)
        {
            var active = new List<string>();
            if (string.IsNullOrWhiteSpace(iniPath) || !File.Exists(iniPath))
            {
                return active;
            }

            try
            {
                string content = ReadIniTextReadOnly(iniPath);
                string currentSection = null;
                bool isActive = false;

                using (var reader = new StringReader(content))
                {
                    string rawLine;
                    while ((rawLine = reader.ReadLine()) != null)
                    {
                        string line = rawLine.Trim();
                        if (string.IsNullOrEmpty(line) || line.StartsWith(";"))
                        {
                            continue;
                        }

                        if (line.StartsWith("[") && line.EndsWith("]"))
                        {
                            if (!string.IsNullOrEmpty(currentSection) && isActive && !ReservedIniSections.Contains(currentSection))
                            {
                                active.Add(currentSection);
                            }
                            currentSection = line.Substring(1, line.Length - 2).Trim();
                            isActive = false;
                        }
                        else if (!string.IsNullOrEmpty(currentSection))
                        {
                            int eq = line.IndexOf('=');
                            if (eq > 0)
                            {
                                string key = line.Substring(0, eq).Trim();
                                string val = line.Substring(eq + 1).Trim();
                                if (string.Equals(key, "Active", StringComparison.OrdinalIgnoreCase))
                                {
                                    int activeVal;
                                    if (int.TryParse(val, out activeVal) && activeVal > 0)
                                    {
                                        isActive = true;
                                    }
                                }
                            }
                        }
                    }
                }

                if (!string.IsNullOrEmpty(currentSection) && isActive && !ReservedIniSections.Contains(currentSection))
                {
                    active.Add(currentSection);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Rainmeter", "Failed to read Rainmeter.ini read-only: " + ex.Message);
            }

            return active.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public List<RainmeterSkinInfo> EnumerateInstalledSkins(string skinsDirectory, IEnumerable<string> activeConfigs)
        {
            var list = new List<RainmeterSkinInfo>();
            if (string.IsNullOrWhiteSpace(skinsDirectory) || !Directory.Exists(skinsDirectory))
            {
                return list;
            }

            var activeSet = new HashSet<string>(activeConfigs ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);

            try
            {
                string[] iniFiles = Directory.GetFiles(skinsDirectory, "*.ini", SearchOption.AllDirectories);
                foreach (string ini in iniFiles)
                {
                    string folder = Path.GetDirectoryName(ini);
                    if (string.IsNullOrEmpty(folder)) continue;

                    // Ignore @Resources folders
                    if (folder.IndexOf("@Resources", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        folder.IndexOf("@Vault", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }

                    string relFolder = Helpers.PathValidator.GetRelativePathSafe(skinsDirectory, folder);
                    if (string.IsNullOrWhiteSpace(relFolder) || relFolder == ".")
                    {
                        continue;
                    }

                    bool isActive = activeSet.Contains(relFolder);
                    if (!list.Any(s => string.Equals(s.ConfigName, relFolder, StringComparison.OrdinalIgnoreCase)))
                    {
                        list.Add(new RainmeterSkinInfo
                        {
                            ConfigName = relFolder,
                            IniFileName = Path.GetFileName(ini),
                            FullPath = ini,
                            IsCurrentlyActive = isActive,
                            FileExists = true,
                            ShowInPink = isActive,
                            HideInWork = isActive
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Rainmeter", "Could not scan Rainmeter skins folder: " + ex.Message);
            }

            return list.OrderByDescending(s => s.IsCurrentlyActive)
                       .ThenBy(s => s.ConfigName, StringComparer.OrdinalIgnoreCase)
                       .ToList();
        }

        public bool Launch(string exePath, int timeoutMs, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            {
                error = "Rainmeter executable not found: " + exePath;
                return false;
            }

            if (IsRunning())
            {
                return true;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    WorkingDirectory = Path.GetDirectoryName(exePath),
                    UseShellExecute = true
                });

                int waited = 0;
                const int step = 200;
                while (waited < timeoutMs)
                {
                    Thread.Sleep(step);
                    waited += step;
                    if (IsRunning())
                    {
                        // Small settle delay for Rainmeter IPC window to accept bangs
                        Thread.Sleep(700);
                        _logger.Success("Rainmeter", "Started Rainmeter cleanly (" + waited + " ms).");
                        return true;
                    }
                }

                error = "Rainmeter launch timed out after " + timeoutMs + " ms.";
                return false;
            }
            catch (Exception ex)
            {
                error = "Failed to start Rainmeter: " + ex.Message;
                _logger.Error("Rainmeter", error);
                return false;
            }
        }

        public bool Quit(string exePath, int timeoutMs, out string error)
        {
            error = string.Empty;
            if (!IsRunning())
            {
                return true;
            }

            try
            {
                if (!string.IsNullOrWhiteSpace(exePath) && File.Exists(exePath))
                {
                    SendBang(exePath, "!Quit");
                }
                else
                {
                    foreach (var p in Process.GetProcessesByName("Rainmeter"))
                    {
                        p.CloseMainWindow();
                        p.Dispose();
                    }
                }

                int waited = 0;
                const int step = 200;
                while (waited < timeoutMs)
                {
                    Thread.Sleep(step);
                    waited += step;
                    if (!IsRunning())
                    {
                        _logger.Success("Rainmeter", "Stopped Rainmeter cleanly via !Quit (positions preserved).");
                        return true;
                    }
                }

                error = "Rainmeter did not exit gracefully within " + timeoutMs + " ms.";
                return false;
            }
            catch (Exception ex)
            {
                error = "Failed to close Rainmeter: " + ex.Message;
                _logger.Error("Rainmeter", error);
                return false;
            }
        }

        public bool HideSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount)
        {
            return ExecuteSkinBangBatch(exePath, configs, "!Hide", "Hidden", out detail, out affectedCount);
        }

        public bool ShowSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount)
        {
            return ExecuteSkinBangBatch(exePath, configs, "!Show", "Shown", out detail, out affectedCount);
        }

        public bool DeactivateSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount)
        {
            return ExecuteSkinBangBatch(exePath, configs, "!DeactivateConfig", "Unloaded", out detail, out affectedCount);
        }

        public bool ActivateSkins(string exePath, IEnumerable<string> configs, out string detail, out int affectedCount)
        {
            return ExecuteSkinBangBatch(exePath, configs, "!ActivateConfig", "Loaded", out detail, out affectedCount);
        }

        private bool ExecuteSkinBangBatch(string exePath, IEnumerable<string> configs, string bang, string verbPast, out string detail, out int affectedCount)
        {
            affectedCount = 0;
            detail = string.Empty;

            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            {
                detail = "Rainmeter.exe path is missing or invalid.";
                _logger.Warn("Rainmeter", detail);
                return false;
            }

            if (!IsRunning())
            {
                detail = "Rainmeter is not currently running.";
                _logger.Warn("Rainmeter", detail);
                return false;
            }

            var list = (configs ?? Enumerable.Empty<string>())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (list.Count == 0)
            {
                detail = "No Rainmeter skins selected.";
                _logger.Warn("Rainmeter", detail);
                return true;
            }

            var errors = new List<string>();
            foreach (string cfg in list)
            {
                string args = string.Format("{0} \"{1}\"", bang, cfg);
                string err;
                if (SendBangRaw(exePath, args, out err))
                {
                    affectedCount++;
                    _logger.Info("Rainmeter", "Executed bang: " + args);
                }
                else
                {
                    errors.Add(cfg + " (" + err + ")");
                }
                Thread.Sleep(60); // Gentle pacing so Rainmeter processes every bang cleanly
            }

            if (errors.Count == 0)
            {
                detail = verbPast + " " + affectedCount + " skin(s) cleanly.";
                _logger.Success("Rainmeter", detail);
                return true;
            }

            detail = verbPast + " " + affectedCount + " of " + list.Count + " skin(s). Issues: " + string.Join("; ", errors);
            _logger.Warn("Rainmeter", detail);
            return affectedCount > 0;
        }

        private void SendBang(string exePath, string bang)
        {
            string err;
            SendBangRaw(exePath, bang, out err);
        }

        private bool SendBangRaw(string exePath, string arguments, out string error)
        {
            error = string.Empty;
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

                using (var proc = Process.Start(psi))
                {
                    if (proc != null)
                    {
                        proc.WaitForExit(3000);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                _logger.Warn("Rainmeter", "Bang failed (" + arguments + "): " + ex.Message);
                return false;
            }
        }

        private string ParseSkinPathFromIni(string iniPath)
        {
            try
            {
                string content = ReadIniTextReadOnly(iniPath);
                using (var reader = new StringReader(content))
                {
                    string line;
                    bool inRainmeter = false;
                    while ((line = reader.ReadLine()) != null)
                    {
                        string trimmed = line.Trim();
                        if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
                        {
                            inRainmeter = string.Equals(trimmed, "[Rainmeter]", StringComparison.OrdinalIgnoreCase);
                        }
                        else if (inRainmeter && trimmed.StartsWith("SkinPath=", StringComparison.OrdinalIgnoreCase))
                        {
                            string path = trimmed.Substring("SkinPath=".Length).Trim().Trim('"');
                            if (Directory.Exists(path))
                            {
                                return path;
                            }
                        }
                    }
                }
            }
            catch { }
            return string.Empty;
        }

        private static string ReadIniTextReadOnly(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(fs, Encoding.Default, true))
            {
                return reader.ReadToEnd();
            }
        }

        private static string ResolveSkinPath(string skinsDir, string configName)
        {
            if (string.IsNullOrWhiteSpace(skinsDir) || string.IsNullOrWhiteSpace(configName))
            {
                return null;
            }

            string folder = Path.Combine(skinsDir, configName.Replace('/', Path.DirectorySeparatorChar));
            if (Directory.Exists(folder))
            {
                string[] inis = Directory.GetFiles(folder, "*.ini", SearchOption.TopDirectoryOnly);
                if (inis.Length > 0)
                {
                    return inis[0];
                }
            }
            return null;
        }

        private static string FindExeInRegistry()
        {
            RegistryKey[] roots = { Registry.LocalMachine, Registry.CurrentUser };
            string[] subKeys =
            {
                @"SOFTWARE\Rainmeter",
                @"SOFTWARE\WOW6432Node\Rainmeter",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Rainmeter",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Rainmeter"
            };

            foreach (var root in roots)
            {
                foreach (var sub in subKeys)
                {
                    try
                    {
                        using (var key = root.OpenSubKey(sub, false))
                        {
                            if (key == null) continue;
                            string installDir = key.GetValue(string.Empty) as string
                                ?? key.GetValue("InstallLocation") as string;
                            if (!string.IsNullOrWhiteSpace(installDir))
                            {
                                string candidate = Path.Combine(installDir.Trim('"'), "Rainmeter.exe");
                                if (File.Exists(candidate)) return candidate;
                            }

                            string displayIcon = key.GetValue("DisplayIcon") as string;
                            if (!string.IsNullOrWhiteSpace(displayIcon))
                            {
                                string cleaned = displayIcon.Split(',')[0].Trim('"');
                                if (File.Exists(cleaned)) return cleaned;
                            }
                        }
                    }
                    catch { }
                }
            }
            return string.Empty;
        }
    }
}
