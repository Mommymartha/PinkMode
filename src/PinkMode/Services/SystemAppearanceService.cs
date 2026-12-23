using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;
using PinkMode.Helpers;
using PinkMode.Models;

namespace PinkMode.Services
{
    public class SystemAppearanceService : ISystemAppearanceService
    {
        private const string DesktopKeyPath = @"Control Panel\Desktop";
        private const string CursorsKeyPath = @"Control Panel\Cursors";
        private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const string ExplorerAdvancedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        private const string ExplorerAccentKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";
        private const string DwmKeyPath = @"Software\Microsoft\Windows\DWM";
        private const string ThisPcClsidIconPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\DefaultIcon";
        private const string RecycleBinClsidIconPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon";

        private static readonly string[] CursorValueNames =
        {
            "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen",
            "No", "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand",
            "Pin", "Person"
        };

        private readonly ILogger _logger;
        private readonly IRainmeterService _rainmeter;

        public SystemAppearanceService(ILogger logger, IRainmeterService rainmeter)
        {
            _logger = logger;
            _rainmeter = rainmeter;
        }

        public CapturedSystemState CaptureCurrentState(AppConfig config)
        {
            var state = new CapturedSystemState
            {
                WallpaperPath = GetWallpaperPath(),
                WallpaperStyle = ReadStringValue(DesktopKeyPath, "WallpaperStyle") ?? "10",
                TileWallpaper = ReadStringValue(DesktopKeyPath, "TileWallpaper") ?? "0",
                SystemUsesLightTheme = ReadIntValue(PersonalizeKeyPath, "SystemUsesLightTheme"),
                AppsUseLightTheme = ReadIntValue(PersonalizeKeyPath, "AppsUseLightTheme"),
                EnableTransparency = ReadIntValue(PersonalizeKeyPath, "EnableTransparency"),
                ColorPrevalence = ReadIntValue(PersonalizeKeyPath, "ColorPrevalence"),
                DwmAccentColor = ReadIntValue(DwmKeyPath, "AccentColor"),
                DwmColorizationColor = ReadIntValue(DwmKeyPath, "ColorizationColor"),
                ExplorerAccentPaletteBase64 = ReadBytesBase64(ExplorerAccentKeyPath, "AccentPalette"),
                ExplorerAccentColorMenu = ReadIntValue(ExplorerAccentKeyPath, "AccentColorMenu"),
                ExplorerStartColorMenu = ReadIntValue(ExplorerAccentKeyPath, "StartColorMenu"),
                CursorScheme = CaptureCursorScheme(),
                SystemIcons = CaptureClsidIcons()
            };

            bool iconsHidden;
            if (GetDesktopIconsHidden(out iconsHidden))
            {
                state.DesktopIconsHidden = iconsHidden;
            }

            try
            {
                var shortcuts = GetDesktopShortcuts();
                foreach (var s in shortcuts)
                {
                    state.DesktopShortcuts.Add(new DesktopShortcutSnapshot
                    {
                        FullPath = s.FullPath,
                        FileName = s.FileName,
                        WasHidden = s.IsCurrentlyHidden
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Capture", "Could not enumerate desktop shortcuts: " + ex.Message);
            }

            if (_rainmeter != null)
            {
                try
                {
                    var rm = _rainmeter.Detect(config);
                    state.RainmeterWasRunning = rm.IsRunning;
                    state.RainmeterExePath = rm.ExePath;
                    state.RainmeterIniPath = rm.IniPath;
                    state.ActiveRainmeterSkins = rm.ActiveSkins.Select(s => s.ConfigName).ToList();
                }
                catch (Exception ex)
                {
                    _logger.Warn("Capture", "Could not capture Rainmeter status: " + ex.Message);
                }
            }

            return state;
        }

        public string GetWallpaperPath()
        {
            var sb = new StringBuilder(WindowsInterop.MAX_PATH * 2);
            if (WindowsInterop.SystemParametersInfo(WindowsInterop.SPI_GETDESKWALLPAPER, (uint)sb.Capacity, sb, 0))
            {
                return sb.ToString();
            }
            return ReadStringValue(DesktopKeyPath, "WallPaper") ?? string.Empty;
        }

        public bool SetWallpaper(string path, string style, bool tile, out string error)
        {
            error = string.Empty;
            if (!PathValidator.IsValidWallpaper(path, out error))
            {
                return false;
            }

            string fullPath = Path.GetFullPath(path);
            string prevWallpaper = GetWallpaperPath();
            string prevStyle = ReadStringValue(DesktopKeyPath, "WallpaperStyle") ?? "10";
            string prevTile = ReadStringValue(DesktopKeyPath, "TileWallpaper") ?? "0";

            try
            {
                string targetStyle = string.IsNullOrWhiteSpace(style) ? "10" : style;
                string targetTile = tile ? "1" : "0";

                using (var key = Registry.CurrentUser.OpenSubKey(DesktopKeyPath, true))
                {
                    if (key != null)
                    {
                        if (prevStyle != targetStyle)
                        {
                            key.SetValue("WallpaperStyle", targetStyle, RegistryValueKind.String);
                            _logger.Info("Registry", "WallpaperStyle: " + prevStyle + " -> " + targetStyle);
                        }
                        if (prevTile != targetTile)
                        {
                            key.SetValue("TileWallpaper", targetTile, RegistryValueKind.String);
                            _logger.Info("Registry", "TileWallpaper: " + prevTile + " -> " + targetTile);
                        }
                    }
                }

                bool ok = WindowsInterop.SystemParametersInfo(
                    WindowsInterop.SPI_SETDESKWALLPAPER,
                    0,
                    fullPath,
                    WindowsInterop.SPIF_UPDATEINIFILE | WindowsInterop.SPIF_SENDWININICHANGE);

                if (!ok)
                {
                    error = "Windows SystemParametersInfo rejected the wallpaper change.";
                    return false;
                }

                string verified = GetWallpaperPath();
                if (!string.Equals(Path.GetFullPath(verified), fullPath, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Wallpaper change could not be verified. Windows reported '" + verified + "'.";
                    return false;
                }

                _logger.Success("Wallpaper", "Changed wallpaper: '" + prevWallpaper + "' -> '" + fullPath + "' (verified).");
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to apply wallpaper: " + ex.Message;
                _logger.Error("Wallpaper", error);
                return false;
            }
        }

        public bool GetDesktopIconsHidden(out bool isHidden)
        {
            isHidden = false;
            try
            {
                var shellState = new WindowsInterop.SHELLSTATE();
                WindowsInterop.SHGetSetSettings(ref shellState, WindowsInterop.SSF_HIDEICONS, false);
                isHidden = shellState.HideIcons;
                return true;
            }
            catch
            {
                int? val = ReadIntValue(ExplorerAdvancedKeyPath, "HideIcons");
                if (val.HasValue)
                {
                    isHidden = val.Value == 1;
                    return true;
                }
                return false;
            }
        }

        public bool SetDesktopIconsHidden(bool hide, out string error)
        {
            error = string.Empty;
            try
            {
                bool currentlyHidden;
                GetDesktopIconsHidden(out currentlyHidden);
                if (currentlyHidden == hide)
                {
                    _logger.Info("DesktopIcons", "Desktop icons already " + (hide ? "hidden" : "visible") + ".");
                    return true;
                }

                IntPtr defView = WindowsInterop.GetDesktopShellDefView();
                if (defView != IntPtr.Zero)
                {
                    // Official shell toggle command ID (0x7402) only called when state differs from desired!
                    WindowsInterop.SendMessage(defView, WindowsInterop.WM_COMMAND, new IntPtr(0x7402), IntPtr.Zero);
                    System.Threading.Thread.Sleep(150);
                }

                using (var key = Registry.CurrentUser.OpenSubKey(ExplorerAdvancedKeyPath, true))
                {
                    if (key != null)
                    {
                        key.SetValue("HideIcons", hide ? 1 : 0, RegistryValueKind.DWord);
                    }
                }

                WindowsInterop.SHELLSTATE state = new WindowsInterop.SHELLSTATE { HideIcons = hide };
                WindowsInterop.SHGetSetSettings(ref state, WindowsInterop.SSF_HIDEICONS, true);

                bool verifiedHidden;
                if (GetDesktopIconsHidden(out verifiedHidden) && verifiedHidden == hide)
                {
                    _logger.Success("DesktopIcons", "Desktop icons set to " + (hide ? "hidden" : "visible") + " (verified).");
                    return true;
                }

                error = "Desktop icon visibility change could not be verified.";
                return false;
            }
            catch (Exception ex)
            {
                error = "Failed to change desktop icon visibility: " + ex.Message;
                _logger.Error("DesktopIcons", error);
                return false;
            }
        }

        public List<DesktopShortcutItem> GetDesktopShortcuts()
        {
            var items = new List<DesktopShortcutItem>();
            string userDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!Directory.Exists(userDesktop))
            {
                return items;
            }

            foreach (string file in Directory.GetFiles(userDesktop))
            {
                string ext = Path.GetExtension(file);
                if (!string.Equals(ext, ".lnk", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(ext, ".url", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                FileAttributes attrs = File.GetAttributes(file);
                items.Add(new DesktopShortcutItem
                {
                    FileName = Path.GetFileName(file),
                    FullPath = file,
                    IsCurrentlyHidden = (attrs & FileAttributes.Hidden) != 0
                });
            }

            return items.OrderBy(i => i.FileName, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public bool SetShortcutHidden(string fullPath, bool hide, out bool previousHidden, out string error)
        {
            previousHidden = false;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath))
            {
                error = "Shortcut not found: " + fullPath;
                return false;
            }

            // Safety rule: only toggle Hidden attribute on shortcut files (.lnk / .url), never on user folders/documents.
            string ext = Path.GetExtension(fullPath);
            if (!string.Equals(ext, ".lnk", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(ext, ".url", StringComparison.OrdinalIgnoreCase))
            {
                error = "Refused to alter non-shortcut file: " + Path.GetFileName(fullPath);
                return false;
            }

            try
            {
                FileAttributes attrs = File.GetAttributes(fullPath);
                previousHidden = (attrs & FileAttributes.Hidden) != 0;

                FileAttributes updated = hide
                    ? (attrs | FileAttributes.Hidden)
                    : (attrs & ~FileAttributes.Hidden);

                if (updated != attrs)
                {
                    File.SetAttributes(fullPath, updated);
                }

                FileAttributes verifyAttrs = File.GetAttributes(fullPath);
                bool nowHidden = (verifyAttrs & FileAttributes.Hidden) != 0;
                if (nowHidden != hide)
                {
                    error = "Hidden attribute verification failed for " + Path.GetFileName(fullPath);
                    return false;
                }

                _logger.Info("Shortcuts", Path.GetFileName(fullPath) + ": Hidden " + previousHidden + " -> " + nowHidden);
                return true;
            }
            catch (Exception ex)
            {
                error = "Could not update shortcut '" + Path.GetFileName(fullPath) + "': " + ex.Message;
                return false;
            }
        }

        public bool SetThemeMode(bool useDarkMode, out string error)
        {
            error = string.Empty;
            int target = useDarkMode ? 0 : 1; // 0 = Dark, 1 = Light
            try
            {
                int? prevSys = ReadIntValue(PersonalizeKeyPath, "SystemUsesLightTheme");
                int? prevApps = ReadIntValue(PersonalizeKeyPath, "AppsUseLightTheme");

                using (var key = Registry.CurrentUser.CreateSubKey(PersonalizeKeyPath, true))
                {
                    if (key == null)
                    {
                        error = "Could not open Personalize registry key.";
                        return false;
                    }
                    key.SetValue("SystemUsesLightTheme", target, RegistryValueKind.DWord);
                    key.SetValue("AppsUseLightTheme", target, RegistryValueKind.DWord);
                }

                WindowsInterop.BroadcastSettingChange("ImmersiveColorSet");

                int? verifySys = ReadIntValue(PersonalizeKeyPath, "SystemUsesLightTheme");
                int? verifyApps = ReadIntValue(PersonalizeKeyPath, "AppsUseLightTheme");
                if (verifySys != target || verifyApps != target)
                {
                    error = "Theme mode registry verification failed.";
                    return false;
                }

                _logger.Success("Theme", string.Format("Theme mode: sys {0}->{1}, apps {2}->{3} (verified).", prevSys, verifySys, prevApps, verifyApps));
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to switch Windows theme mode: " + ex.Message;
                _logger.Error("Theme", error);
                return false;
            }
        }

        public bool SetTransparency(bool enable, out string error)
        {
            error = string.Empty;
            int target = enable ? 1 : 0;
            try
            {
                int? prev = ReadIntValue(PersonalizeKeyPath, "EnableTransparency");
                using (var key = Registry.CurrentUser.CreateSubKey(PersonalizeKeyPath, true))
                {
                    if (key == null)
                    {
                        error = "Could not open Personalize registry key.";
                        return false;
                    }
                    key.SetValue("EnableTransparency", target, RegistryValueKind.DWord);
                }

                WindowsInterop.BroadcastSettingChange("ImmersiveColorSet");

                int? verify = ReadIntValue(PersonalizeKeyPath, "EnableTransparency");
                if (verify != target)
                {
                    error = "Transparency setting verification failed.";
                    return false;
                }

                _logger.Success("Theme", string.Format("EnableTransparency: {0}->{1} (verified).", prev, verify));
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to switch transparency: " + ex.Message;
                _logger.Error("Theme", error);
                return false;
            }
        }

        public bool SetTaskbarAccent(bool showOnTaskbar, string colorHex, out string error)
        {
            error = string.Empty;
            try
            {
                int targetPrevalence = showOnTaskbar ? 1 : 0;
                int? prevPrev = ReadIntValue(PersonalizeKeyPath, "ColorPrevalence");
                using (var key = Registry.CurrentUser.CreateSubKey(PersonalizeKeyPath, true))
                {
                    if (key == null)
                    {
                        error = "Could not open Personalize registry key.";
                        return false;
                    }
                    key.SetValue("ColorPrevalence", targetPrevalence, RegistryValueKind.DWord);
                }

                if (!string.IsNullOrWhiteSpace(colorHex))
                {
                    int abgr;
                    int argb;
                    byte baseR, baseG, baseB;
                    if (TryParseAccentColor(colorHex, out abgr, out argb, out baseR, out baseG, out baseB))
                    {
                        using (var dwmKey = Registry.CurrentUser.CreateSubKey(DwmKeyPath, true))
                        {
                            if (dwmKey != null)
                            {
                                dwmKey.SetValue("AccentColor", abgr, RegistryValueKind.DWord);
                                dwmKey.SetValue("ColorizationColor", argb, RegistryValueKind.DWord);
                                dwmKey.SetValue("ColorizationAfterglow", argb, RegistryValueKind.DWord);
                            }
                        }

                        // Windows 11 reads the actual taskbar & Start tint from Explorer\Accent\AccentPalette + StartColorMenu + AccentColorMenu!
                        using (var accentKey = Registry.CurrentUser.CreateSubKey(ExplorerAccentKeyPath, true))
                        {
                            if (accentKey != null)
                            {
                                byte[] palette = BuildAccentPalette(baseR, baseG, baseB);
                                int startAbgr = MakeAbgr(ScaleColor(baseR, 0.72), ScaleColor(baseG, 0.72), ScaleColor(baseB, 0.72));
                                accentKey.SetValue("AccentPalette", palette, RegistryValueKind.Binary);
                                accentKey.SetValue("AccentColorMenu", abgr, RegistryValueKind.DWord);
                                accentKey.SetValue("StartColorMenu", startAbgr, RegistryValueKind.DWord);
                            }
                        }
                    }
                }

                WindowsInterop.BroadcastSettingChange("ImmersiveColorSet");
                WindowsInterop.BroadcastSettingChange("WindowsThemeElement");

                int? verifyPrev = ReadIntValue(PersonalizeKeyPath, "ColorPrevalence");
                if (verifyPrev != targetPrevalence)
                {
                    error = "ColorPrevalence verification failed.";
                    return false;
                }

                _logger.Success("Taskbar", string.Format("Taskbar accent: ColorPrevalence {0}->{1}, color={2} (verified).", prevPrev, verifyPrev, colorHex ?? "unchanged"));
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to update taskbar accent preference: " + ex.Message;
                _logger.Error("Taskbar", error);
                return false;
            }
        }

        public bool ApplyCursorScheme(string schemeName, Dictionary<string, string> cursorFiles, out string error)
        {
            error = string.Empty;
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(CursorsKeyPath, true))
                {
                    if (key == null)
                    {
                        error = "Could not open Cursors registry key.";
                        return false;
                    }

                    if (schemeName != null)
                    {
                        key.SetValue(string.Empty, schemeName, RegistryValueKind.String);
                    }

                    if (cursorFiles != null)
                    {
                        foreach (var kv in cursorFiles)
                        {
                            string path = kv.Value ?? string.Empty;
                            if (!string.IsNullOrWhiteSpace(path) && !File.Exists(Environment.ExpandEnvironmentVariables(path)))
                            {
                                _logger.Warn("Cursors", "Skipped missing cursor file for '" + kv.Key + "': " + path);
                                continue;
                            }
                            key.SetValue(kv.Key, path, RegistryValueKind.ExpandString);
                        }
                    }
                }

                bool ok = WindowsInterop.SystemParametersInfo(WindowsInterop.SPI_SETCURSORS, 0, IntPtr.Zero, WindowsInterop.SPIF_UPDATEINIFILE | WindowsInterop.SPIF_SENDWININICHANGE);
                if (!ok)
                {
                    error = "SPI_SETCURSORS returned false. Some apps may require sign-out to refresh.";
                    return false;
                }

                _logger.Success("Cursors", "Applied cursor scheme '" + (schemeName ?? "Custom") + "'.");
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to apply cursor scheme: " + ex.Message;
                _logger.Error("Cursors", error);
                return false;
            }
        }

        public bool ApplySystemIcons(string thisPcIcon, string recycleEmptyIcon, string recycleFullIcon, out string error)
        {
            error = string.Empty;
            try
            {
                bool anyChanged = false;

                if (!string.IsNullOrWhiteSpace(thisPcIcon))
                {
                    string err;
                    if (!PathValidator.IsValidIconFile(thisPcIcon, out err))
                    {
                        error = "Invalid This PC icon: " + err;
                        return false;
                    }
                    using (var key = Registry.CurrentUser.CreateSubKey(ThisPcClsidIconPath, true))
                    {
                        key.SetValue(string.Empty, Path.GetFullPath(thisPcIcon), RegistryValueKind.String);
                        anyChanged = true;
                    }
                }

                if (!string.IsNullOrWhiteSpace(recycleEmptyIcon) || !string.IsNullOrWhiteSpace(recycleFullIcon))
                {
                    using (var key = Registry.CurrentUser.CreateSubKey(RecycleBinClsidIconPath, true))
                    {
                        if (!string.IsNullOrWhiteSpace(recycleEmptyIcon) && File.Exists(recycleEmptyIcon))
                        {
                            string full = Path.GetFullPath(recycleEmptyIcon);
                            key.SetValue("empty", full, RegistryValueKind.String);
                            key.SetValue(string.Empty, full, RegistryValueKind.String);
                            anyChanged = true;
                        }
                        if (!string.IsNullOrWhiteSpace(recycleFullIcon) && File.Exists(recycleFullIcon))
                        {
                            key.SetValue("full", Path.GetFullPath(recycleFullIcon), RegistryValueKind.String);
                            anyChanged = true;
                        }
                    }
                }

                if (anyChanged)
                {
                    RefreshShellIcons();
                    _logger.Success("Icons", "Applied custom This PC / Recycle Bin CLSID icon overrides.");
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to update system desktop icons: " + ex.Message;
                _logger.Error("Icons", error);
                return false;
            }
        }

        public bool RestoreSystemIcons(ClsidIconSnapshot snapshot, out string error)
        {
            error = string.Empty;
            if (snapshot == null)
            {
                return true;
            }

            try
            {
                if (!snapshot.ThisPcKeyExisted)
                {
                    Registry.CurrentUser.DeleteSubKeyTree(ThisPcClsidIconPath, false);
                }
                else
                {
                    using (var key = Registry.CurrentUser.CreateSubKey(ThisPcClsidIconPath, true))
                    {
                        key.SetValue(string.Empty, snapshot.ThisPcDefaultIcon ?? string.Empty, RegistryValueKind.String);
                    }
                }

                if (!snapshot.RecycleBinKeyExisted)
                {
                    Registry.CurrentUser.DeleteSubKeyTree(RecycleBinClsidIconPath, false);
                }
                else
                {
                    using (var key = Registry.CurrentUser.CreateSubKey(RecycleBinClsidIconPath, true))
                    {
                        key.SetValue(string.Empty, snapshot.RecycleBinDefaultIcon ?? string.Empty, RegistryValueKind.String);
                        key.SetValue("empty", snapshot.RecycleBinEmptyIcon ?? string.Empty, RegistryValueKind.String);
                        key.SetValue("full", snapshot.RecycleBinFullIcon ?? string.Empty, RegistryValueKind.String);
                    }
                }

                RefreshShellIcons();
                _logger.Success("Icons", "Restored original This PC / Recycle Bin icon settings.");
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to restore system icons: " + ex.Message;
                _logger.Error("Icons", error);
                return false;
            }
        }

        public void RefreshShellIcons()
        {
            WindowsInterop.SHChangeNotify(WindowsInterop.SHCNE_ASSOCCHANGED, WindowsInterop.SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
            WindowsInterop.RefreshDesktopShellView();
        }

        private CursorSchemeSnapshot CaptureCursorScheme()
        {
            var snap = new CursorSchemeSnapshot();
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(CursorsKeyPath, false))
                {
                    if (key == null) return snap;
                    snap.SchemeName = key.GetValue(string.Empty) as string ?? string.Empty;
                    foreach (string name in CursorValueNames)
                    {
                        object val = key.GetValue(name);
                        if (val != null)
                        {
                            snap.Values[name] = val.ToString();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Capture", "Could not read cursor scheme: " + ex.Message);
            }
            return snap;
        }

        private ClsidIconSnapshot CaptureClsidIcons()
        {
            var snap = new ClsidIconSnapshot();
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(ThisPcClsidIconPath, false))
                {
                    if (key != null)
                    {
                        snap.ThisPcKeyExisted = true;
                        snap.ThisPcDefaultIcon = key.GetValue(string.Empty) as string ?? string.Empty;
                    }
                }
                using (var key = Registry.CurrentUser.OpenSubKey(RecycleBinClsidIconPath, false))
                {
                    if (key != null)
                    {
                        snap.RecycleBinKeyExisted = true;
                        snap.RecycleBinDefaultIcon = key.GetValue(string.Empty) as string ?? string.Empty;
                        snap.RecycleBinEmptyIcon = key.GetValue("empty") as string ?? string.Empty;
                        snap.RecycleBinFullIcon = key.GetValue("full") as string ?? string.Empty;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Capture", "Could not read CLSID icon settings: " + ex.Message);
            }
            return snap;
        }

        private static string ReadStringValue(string subKeyPath, string name)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(subKeyPath, false))
                {
                    return key?.GetValue(name)?.ToString();
                }
            }
            catch
            {
                return null;
            }
        }

        private static int? ReadIntValue(string subKeyPath, string name)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(subKeyPath, false))
                {
                    object val = key?.GetValue(name);
                    if (val == null) return null;
                    return Convert.ToInt32(val);
                }
            }
            catch
            {
                return null;
            }
        }

        private static string ReadBytesBase64(string subKeyPath, string name)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(subKeyPath, false))
                {
                    byte[] bytes = key?.GetValue(name) as byte[];
                    return bytes != null && bytes.Length > 0 ? Convert.ToBase64String(bytes) : string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static bool TryParseAccentColor(string hex, out int abgr, out int argb, out byte r, out byte g, out byte b)
        {
            abgr = 0;
            argb = 0;
            r = 0;
            g = 0;
            b = 0;
            try
            {
                string cleaned = hex.Trim().TrimStart('#');
                if (cleaned.Length == 6)
                {
                    r = Convert.ToByte(cleaned.Substring(0, 2), 16);
                    g = Convert.ToByte(cleaned.Substring(2, 2), 16);
                    b = Convert.ToByte(cleaned.Substring(4, 2), 16);
                    abgr = MakeAbgr(r, g, b);
                    argb = unchecked((int)((0xC4 << 24) | (r << 16) | (g << 8) | b));
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static int MakeAbgr(byte r, byte g, byte b)
        {
            return unchecked((int)((0xFF << 24) | (b << 16) | (g << 8) | r));
        }

        private static byte ScaleColor(byte c, double factor)
        {
            return (byte)Math.Max(0, Math.Min(255, Math.Round(c * factor)));
        }

        private static byte TintColor(byte c, double amount)
        {
            return (byte)Math.Max(0, Math.Min(255, Math.Round(c + (255 - c) * amount)));
        }

        /// <summary>
        /// Builds the 8-stop RGBA (32-byte) Windows 11 AccentPalette from lightest to darkest.
        /// Index 3 is the primary accent; index 4/5 drives the taskbar/Start surface tint.
        /// </summary>
        private static byte[] BuildAccentPalette(byte r, byte g, byte b)
        {
            byte[] palette = new byte[32];
            byte[][] stops =
            {
                new[] { TintColor(r, 0.72), TintColor(g, 0.72), TintColor(b, 0.72), (byte)0x00 },
                new[] { TintColor(r, 0.50), TintColor(g, 0.50), TintColor(b, 0.50), (byte)0x00 },
                new[] { TintColor(r, 0.28), TintColor(g, 0.28), TintColor(b, 0.28), (byte)0x00 },
                new[] { r, g, b, (byte)0x00 },
                new[] { ScaleColor(r, 0.80), ScaleColor(g, 0.80), ScaleColor(b, 0.80), (byte)0x00 },
                new[] { ScaleColor(r, 0.62), ScaleColor(g, 0.62), ScaleColor(b, 0.62), (byte)0x00 },
                new[] { ScaleColor(r, 0.42), ScaleColor(g, 0.42), ScaleColor(b, 0.42), (byte)0x00 },
                new[] { ScaleColor(r, 0.26), ScaleColor(g, 0.26), ScaleColor(b, 0.26), (byte)0x00 }
            };

            for (int i = 0; i < stops.Length; i++)
            {
                Array.Copy(stops[i], 0, palette, i * 4, 4);
            }
            return palette;
        }
    }
}
