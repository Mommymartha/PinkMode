using System;
using System.IO;
using System.Linq;

namespace PinkMode.Helpers
{
    public static class PathValidator
    {
        private static readonly string[] WallpaperExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".dib" };
        private static readonly string[] IconExtensions = { ".ico", ".png" };

        public static bool IsValidFilePath(string path, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Path is empty.";
                return false;
            }

            try
            {
                string full = Path.GetFullPath(path);
                if (!File.Exists(full))
                {
                    error = "File does not exist: " + full;
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "Invalid file path: " + ex.Message;
                return false;
            }
        }

        public static bool IsValidWallpaper(string path, out string error)
        {
            if (!IsValidFilePath(path, out error))
            {
                return false;
            }

            string ext = Path.GetExtension(path) ?? string.Empty;
            if (!WallpaperExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            {
                error = "Unsupported wallpaper format '" + ext + "'. Use JPG, PNG, BMP, or WEBP.";
                return false;
            }
            return true;
        }

        public static bool IsValidIconFile(string path, out string error)
        {
            if (!IsValidFilePath(path, out error))
            {
                return false;
            }

            string ext = Path.GetExtension(path) ?? string.Empty;
            if (!IconExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            {
                error = "Unsupported icon format '" + ext + "'. Use .ico.";
                return false;
            }
            return true;
        }

        public static bool IsValidDirectoryPath(string path, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Directory path is empty.";
                return false;
            }

            try
            {
                string full = Path.GetFullPath(path);
                if (!Directory.Exists(full))
                {
                    error = "Directory does not exist: " + full;
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "Invalid directory path: " + ex.Message;
                return false;
            }
        }

        public static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "snapshot";
            }

            char[] invalid = Path.GetInvalidFileNameChars();
            var chars = name.Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray();
            string cleaned = new string(chars).Trim('.', ' ');
            return string.IsNullOrEmpty(cleaned) ? "snapshot" : cleaned;
        }

        public static bool IsSafeUserDataRoot(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            try
            {
                string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string root = Path.GetPathRoot(full)?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                string windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd(Path.DirectorySeparatorChar);
                if (full.StartsWith(windowsDir, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles).TrimEnd(Path.DirectorySeparatorChar);
                if (!string.IsNullOrEmpty(pf) && full.StartsWith(pf, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string GetRelativePathSafe(string baseDir, string fullPath)
        {
            string normalizedBase = Path.GetFullPath(baseDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string normalizedFull = Path.GetFullPath(fullPath);
            if (normalizedFull.StartsWith(normalizedBase, StringComparison.OrdinalIgnoreCase))
            {
                return normalizedFull.Substring(normalizedBase.Length);
            }

            var baseUri = new Uri(normalizedBase);
            var fullUri = new Uri(normalizedFull);
            return Uri.UnescapeDataString(baseUri.MakeRelativeUri(fullUri).ToString()).Replace('/', Path.DirectorySeparatorChar);
        }
    }
}
