using System;
using System.IO;
using System.Linq;
using System.Reflection;
using PinkMode.Models;
using PinkMode.Services;

namespace PinkMode.Helpers
{
    /// <summary>
    /// Extracts the bundled default Pink Mode wallpaper and 16 coordinated pink .ico files into
    /// %USERPROFILE%\PinkMode\ without ever overwriting existing user files.
    /// </summary>
    public static class DefaultAssetsExtractor
    {
        public const string DefaultPinkWallpaperFileName = "PinkMode_Default.jpg";

        public static readonly string[] DefaultIconFileNames =
        {
            "Chrome.ico",
            "Control_Panel.ico",
            "Discord.ico",
            "Documents.ico",
            "Downloads.ico",
            "Folder_General.ico",
            "Music.ico",
            "Network.ico",
            "Pictures.ico",
            "Recycle_Bin_Empty.ico",
            "Recycle_Bin_Full.ico",
            "Spotify.ico",
            "This_PC.ico",
            "User_Files.ico",
            "Videos.ico",
            "VS_Code.ico"
        };

        public static string EnsureDefaultPinkWallpaper(string wallpapersDir, bool overwrite = false)
        {
            if (!Directory.Exists(wallpapersDir))
            {
                Directory.CreateDirectory(wallpapersDir);
            }

            string targetPath = Path.Combine(wallpapersDir, DefaultPinkWallpaperFileName);
            if (File.Exists(targetPath) && !overwrite)
            {
                return targetPath;
            }

            ExtractEmbeddedResource("PinkMode.Assets." + DefaultPinkWallpaperFileName, targetPath);
            return targetPath;
        }

        public static string EnsureDefaultPinkIcons(string iconsRootDir, bool overwrite = false)
        {
            string defaultsDir = Path.Combine(iconsRootDir, "Defaults");
            if (!Directory.Exists(defaultsDir))
            {
                Directory.CreateDirectory(defaultsDir);
            }

            foreach (string fileName in DefaultIconFileNames)
            {
                string dest = Path.Combine(defaultsDir, fileName);
                if (File.Exists(dest) && !overwrite)
                {
                    continue;
                }
                ExtractEmbeddedResource("PinkMode.Assets.Icons." + fileName, dest);
            }

            return defaultsDir;
        }

        /// <summary>
        /// Populates default wallpaper and icon paths only when they are currently blank or missing.
        /// Never overwrites valid custom paths the user already configured.
        /// </summary>
        public static bool ApplyDefaultPinkSettingsIfUnset(AppConfig config, DirectoryService directories)
        {
            if (config == null || directories == null) return false;
            bool changed = false;

            string defaultPinkWp = EnsureDefaultPinkWallpaper(directories.WallpapersDirectory);
            string defaultsIconsDir = EnsureDefaultPinkIcons(directories.IconsDirectory);

            if ((string.IsNullOrWhiteSpace(config.PinkWallpaperPath) || !File.Exists(config.PinkWallpaperPath)) && File.Exists(defaultPinkWp))
            {
                config.PinkWallpaperPath = defaultPinkWp;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(config.WorkWallpaperPath))
            {
                string neutralWp = NeutralWallpaperGenerator.EnsureNeutralWallpaper(directories.WallpapersDirectory, overwrite: false);
                if (File.Exists(neutralWp))
                {
                    config.WorkWallpaperPath = neutralWp;
                    changed = true;
                }
            }

            string thisPc = Path.Combine(defaultsIconsDir, "This_PC.ico");
            string recEmpty = Path.Combine(defaultsIconsDir, "Recycle_Bin_Empty.ico");
            string recFull = Path.Combine(defaultsIconsDir, "Recycle_Bin_Full.ico");

            if (string.IsNullOrWhiteSpace(config.PinkThisPcIconPath) && File.Exists(thisPc))
            {
                config.PinkThisPcIconPath = thisPc;
                changed = true;
            }
            if (string.IsNullOrWhiteSpace(config.PinkRecycleBinEmptyIconPath) && File.Exists(recEmpty))
            {
                config.PinkRecycleBinEmptyIconPath = recEmpty;
                changed = true;
            }
            if (string.IsNullOrWhiteSpace(config.PinkRecycleBinFullIconPath) && File.Exists(recFull))
            {
                config.PinkRecycleBinFullIconPath = recFull;
                changed = true;
            }

            if ((config.CustomIconDirectories == null || config.CustomIconDirectories.Count == 0) && Directory.Exists(defaultsIconsDir))
            {
                config.CustomIconDirectories = new System.Collections.Generic.List<string> { defaultsIconsDir };
                changed = true;
            }

            return changed;
        }

        private static void ExtractEmbeddedResource(string resourceName, string targetPath)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    return;
                }
                using (var fs = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.CopyTo(fs);
                }
            }
        }
    }
}
