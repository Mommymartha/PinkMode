using System.Collections.Generic;
using PinkMode.Models;

namespace PinkMode.Services
{
    public static class LimitationsCatalog
    {
        public static List<FeatureLimitationItem> GetAll()
        {
            return new List<FeatureLimitationItem>
            {
                new FeatureLimitationItem
                {
                    Feature = "Desktop Wallpaper (Static Image)",
                    Level = SupportLevel.Supported,
                    LevelText = "Fully Supported",
                    Summary = "Uses documented Win32 SystemParametersInfo API.",
                    Details = "Applies your Pink Mode or Work Mode wallpaper (JPG, PNG, BMP, WEBP), sets wallpaper fit style (Fill for 1920x1080), and reads back the active path to verify the change."
                },
                new FeatureLimitationItem
                {
                    Feature = "Rainmeter Widgets & Skins",
                    Level = SupportLevel.Supported,
                    LevelText = "Fully Supported",
                    Summary = "Controls existing skins via official Rainmeter CLI bangs without modifying .ini files.",
                    Details = "Auto-detects Rainmeter and reads Rainmeter.ini read-only. Supports three non-destructive strategies: Hide/Show (preserves exact positions & HWiNFO polling), Unload/Load (!DeactivateConfig/!ActivateConfig), or Stop/Start (!Quit and relaunch). HWiNFO sensor settings are never edited."
                },
                new FeatureLimitationItem
                {
                    Feature = "Windows Light / Dark Mode & Transparency",
                    Level = SupportLevel.Supported,
                    LevelText = "Fully Supported",
                    Summary = "Switches SystemUsesLightTheme, AppsUseLightTheme & EnableTransparency.",
                    Details = "Uses standard HKCU Personalize registry keys, broadcasts ImmersiveColorSet so Explorer/Start/apps update live, and verifies the registry values after writing."
                },
                new FeatureLimitationItem
                {
                    Feature = "Desktop Icons & Shortcut Visibility",
                    Level = SupportLevel.Supported,
                    LevelText = "Fully Supported",
                    Summary = "Can hide all desktop icons or toggle Hidden attribute on selected .lnk/.url shortcuts.",
                    Details = "Global hiding uses documented SHGetSetSettings (SSF_HIDEICONS). Selective hiding only toggles the reversible Hidden attribute on shortcuts you check — personal folders, documents, and files are never moved, renamed, or deleted."
                },
                new FeatureLimitationItem
                {
                    Feature = "Taskbar Color & Transparency Effects",
                    Level = SupportLevel.PartiallySupported,
                    LevelText = "Partially Supported",
                    Summary = "Can toggle Windows accent color on Start/Taskbar, NOT glossy pink gradients.",
                    Details = "Windows 11 only displays taskbar accent color when Dark Mode is active (it ignores ColorPrevalence in Light Mode). Custom translucent pink glass bars (like TranslucentTB or ExplorerPatcher) cannot be controlled reliably via standard user-level Windows APIs."
                },
                new FeatureLimitationItem
                {
                    Feature = "This PC & Recycle Bin Icons",
                    Level = SupportLevel.PartiallySupported,
                    LevelText = "Partially Supported",
                    Summary = "Opt-in HKCU CLSID icon switching with SHChangeNotify refresh.",
                    Details = "Updates user-level Explorer CLSID DefaultIcon entries when enabled and backs up originals first. Windows Explorer occasionally caches desktop icons briefly until refreshed (F5) on the desktop."
                },
                new FeatureLimitationItem
                {
                    Feature = "Mouse Cursor Scheme",
                    Level = SupportLevel.PartiallySupported,
                    LevelText = "Partially Supported",
                    Summary = "Opt-in switching using HKCU\\Control Panel\\Cursors + SPI_SETCURSORS.",
                    Details = "Disabled by default for safety. When enabled with valid .cur/.ani paths, PinkMode backs up all 17 original cursor entries first. Some UWP/modern Windows 11 apps cache cursor sizes until sign-out."
                },
                new FeatureLimitationItem
                {
                    Feature = "Wallpaper Engine (Animated Wallpapers)",
                    Level = SupportLevel.PartiallySupported,
                    LevelText = "Partially Supported",
                    Summary = "Detected automatically; optional safe CLI pause/resume.",
                    Details = "If Wallpaper Engine is actively running, it draws above the static Windows wallpaper. PinkMode can optionally invoke Wallpaper Engine's -control pause/play command in Work Mode without killing or uninstalling it."
                },
                new FeatureLimitationItem
                {
                    Feature = "Individual Folder Icons (desktop.ini)",
                    Level = SupportLevel.UnsupportedManual,
                    LevelText = "Manual / Backup Only",
                    Summary = "Not switched automatically across arbitrary user folders.",
                    Details = "Recursively modifying desktop.ini files inside personal folders risks altering folder metadata and slow OneDrive sync. PinkMode safely backs up your custom icon directories instead of modifying personal folders."
                },
                new FeatureLimitationItem
                {
                    Feature = "File Explorer Custom Pink Accents",
                    Level = SupportLevel.UnsupportedManual,
                    LevelText = "Manual / Unsupported",
                    Summary = "Windows 11 has no public API for custom File Explorer theme styling.",
                    Details = "PinkMode switches standard Dark/Light mode safely. Deeper pink Explorer accents (Mica tweaks, custom themes, patched msstyles) require third-party tools and are intentionally left untouched for system stability."
                },
                new FeatureLimitationItem
                {
                    Feature = "Windows 11 Lock Screen Image",
                    Level = SupportLevel.UnsupportedManual,
                    LevelText = "Manual / Unsupported",
                    Summary = "Not reliably switchable via standard Win32 user-level APIs.",
                    Details = "Windows 11 protects lock screen personalization through WinRT/system policies that behave inconsistently without elevated or packaged app identity. Change it via Settings > Personalization > Lock screen if needed."
                },
                new FeatureLimitationItem
                {
                    Feature = "Google Chrome New-Tab Background & Theme",
                    Level = SupportLevel.UnsupportedManual,
                    LevelText = "Manual / Preserved",
                    Summary = "Chrome protects its theme and New Tab customization against external edits.",
                    Details = "PinkMode never touches Chrome profile files, themes, or extensions. Tip: use a separate Chrome profile for Work/College (e.g., click your profile icon in Chrome) so your pink Hello Kitty New Tab stays completely intact."
                }
            };
        }
    }
}
