using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PinkMode.Helpers;
using PinkMode.Models;

namespace PinkMode.Services
{
    public class BackupService
    {
        private const string ManifestFileName = "manifest.json";
        private const long MaxSingleFolderBackupBytes = 250L * 1024L * 1024L; // 250 MB safety cap per backup category

        private readonly DirectoryService _directories;
        private readonly ISystemAppearanceService _appearance;
        private readonly ILogger _logger;
        private readonly IClockProvider _clock;

        public BackupService(DirectoryService directories, ISystemAppearanceService appearance, ILogger logger, IClockProvider clock = null)
        {
            _directories = directories;
            _appearance = appearance;
            _logger = logger;
            _clock = clock ?? new SystemClockProvider();
        }

        public BackupManifest CreateBackup(
            BackupCategory category,
            string name,
            string notes,
            DesktopMode currentMode,
            AppConfig config,
            bool includeHeavyFolders = true)
        {
            _directories.EnsureStructure();

            string parentDir = GetCategoryDirectory(category);
            string stamp = _clock.LocalNow.ToString("yyyyMMdd-HHmmss");
            string safeName = PathValidator.SanitizeFileName(string.IsNullOrWhiteSpace(name) ? category.ToString() : name);
            string folderName = stamp + "_" + safeName;
            string backupDir = EnsureUniqueDirectory(parentDir, folderName);
            string backupId = Path.GetFileName(backupDir);

            Directory.CreateDirectory(backupDir);

            var manifest = new BackupManifest
            {
                BackupId = backupId,
                Name = string.IsNullOrWhiteSpace(name) ? category.ToString() + " Backup" : name.Trim(),
                Notes = notes ?? string.Empty,
                Category = category,
                ModeAtCapture = currentMode,
                CreatedUtc = _clock.UtcNow.ToString("o"),
                FolderPath = backupDir,
                SystemState = _appearance.CaptureCurrentState(config)
            };

            string filesRoot = Path.Combine(backupDir, "files");
            Directory.CreateDirectory(filesRoot);

            // 1. Always back up current config.json if it exists
            if (File.Exists(_directories.ConfigFilePath))
            {
                CopyFileIntoBackup(_directories.ConfigFilePath, filesRoot, "Config", Path.Combine("config", "config.json"), manifest);
            }

            // 2. Back up current wallpaper + configured wallpapers
            if (config.BackupWallpapers)
            {
                BackupSingleFileIfExists(manifest.SystemState.WallpaperPath, filesRoot, "Wallpaper", "wallpapers/current", manifest);
                BackupSingleFileIfExists(config.PinkWallpaperPath, filesRoot, "Wallpaper", "wallpapers/pink", manifest);
                BackupSingleFileIfExists(config.WorkWallpaperPath, filesRoot, "Wallpaper", "wallpapers/work", manifest);
            }

            // 3. Back up Rainmeter.ini (read-only copy)
            string rmIni = !string.IsNullOrWhiteSpace(config.RainmeterIniPath)
                ? config.RainmeterIniPath
                : manifest.SystemState.RainmeterIniPath;
            if (!string.IsNullOrWhiteSpace(rmIni) && File.Exists(rmIni))
            {
                CopyFileIntoBackup(rmIni, filesRoot, "RainmeterIni", Path.Combine("rainmeter", "Rainmeter.ini"), manifest);
            }

            // 4. Optional full Rainmeter Skins & Custom Icon folders (skipped for fast Auto pre-switch backups unless enabled)
            if (includeHeavyFolders && config.BackupRainmeterSkinsFolder && !string.IsNullOrWhiteSpace(config.RainmeterSkinsDirectory) && Directory.Exists(config.RainmeterSkinsDirectory))
            {
                CopyDirectoryIntoBackup(config.RainmeterSkinsDirectory, filesRoot, "RainmeterSkin", Path.Combine("rainmeter", "Skins"), manifest);
            }

            if (includeHeavyFolders && config.BackupCustomIconFolders && config.CustomIconDirectories != null)
            {
                int idx = 0;
                foreach (string iconDir in config.CustomIconDirectories.Where(d => !string.IsNullOrWhiteSpace(d) && Directory.Exists(d)))
                {
                    idx++;
                    string subFolder = Path.Combine("icons", "dir_" + idx + "_" + PathValidator.SanitizeFileName(Path.GetFileName(iconDir)));
                    CopyDirectoryIntoBackup(iconDir, filesRoot, "Icon", subFolder, manifest);
                }
            }

            // Also back up explicitly configured This PC / Recycle Bin icons
            string[] iconFiles =
            {
                config.PinkThisPcIconPath,
                config.PinkRecycleBinEmptyIconPath,
                config.PinkRecycleBinFullIconPath,
                config.WorkThisPcIconPath,
                config.WorkRecycleBinEmptyIconPath,
                config.WorkRecycleBinFullIconPath
            };
            foreach (string iconFile in iconFiles.Where(f => !string.IsNullOrWhiteSpace(f)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                BackupSingleFileIfExists(iconFile, filesRoot, "Icon", "icons/system", manifest);
            }

            manifest.TotalSizeBytes = manifest.Files.Sum(f => f.SizeBytes);

            string manifestPath = Path.Combine(backupDir, ManifestFileName);
            JsonHelper.SaveToFile(manifestPath, manifest);

            _logger.Success("Backup", string.Format("Created {0} backup '{1}' ({2} files, {3:0.0} KB).",
                category, backupId, manifest.Files.Count, manifest.TotalSizeBytes / 1024.0));

            return manifest;
        }

        public List<BackupManifest> ListBackups(BackupCategory? filterCategory = null)
        {
            var results = new List<BackupManifest>();
            BackupCategory[] categories = filterCategory.HasValue
                ? new[] { filterCategory.Value }
                : new[]
                {
                    BackupCategory.Original,
                    BackupCategory.PinkMode,
                    BackupCategory.WorkMode,
                    BackupCategory.Snapshot,
                    BackupCategory.AutoPreSwitch
                };

            foreach (BackupCategory cat in categories)
            {
                string dir = GetCategoryDirectory(cat);
                if (!Directory.Exists(dir)) continue;

                foreach (string subDir in Directory.GetDirectories(dir))
                {
                    string manifestPath = Path.Combine(subDir, ManifestFileName);
                    if (!File.Exists(manifestPath)) continue;

                    try
                    {
                        var manifest = JsonHelper.LoadFromFile<BackupManifest>(manifestPath);
                        if (manifest != null)
                        {
                            manifest.FolderPath = subDir;
                            var val = ValidateBackup(manifest);
                            manifest.IsValid = val.IsValid;
                            manifest.ValidationSummary = val.Summary;
                            results.Add(manifest);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn("Backup", "Corrupt manifest in " + subDir + ": " + ex.Message);
                    }
                }
            }

            return results.OrderByDescending(b => b.CreatedUtc).ToList();
        }

        public BackupManifest FindBackupById(string backupId)
        {
            if (string.IsNullOrWhiteSpace(backupId)) return null;
            return ListBackups().FirstOrDefault(b => string.Equals(b.BackupId, backupId, StringComparison.OrdinalIgnoreCase));
        }

        public BackupManifest GetLatestValidBackup(BackupCategory category)
        {
            return ListBackups(category).FirstOrDefault(b => b.IsValid);
        }

        public BackupValidationResult ValidateBackup(BackupManifest manifest)
        {
            var result = new BackupValidationResult
            {
                BackupId = manifest?.BackupId ?? "unknown"
            };

            if (manifest == null || string.IsNullOrWhiteSpace(manifest.FolderPath) || !Directory.Exists(manifest.FolderPath))
            {
                result.IsValid = false;
                result.Issues.Add("Backup folder is missing.");
                result.Summary = "Missing backup folder";
                return result;
            }

            if (manifest.SystemState == null)
            {
                result.IsValid = false;
                result.Issues.Add("Backup manifest is missing captured system state.");
                result.Summary = "Incomplete manifest";
                return result;
            }

            string filesRoot = Path.Combine(manifest.FolderPath, "files");
            foreach (BackupFileEntry entry in manifest.Files)
            {
                result.CheckedFiles++;
                string fullBackupFile = Path.Combine(filesRoot, entry.RelativeBackupPath);
                if (!File.Exists(fullBackupFile))
                {
                    result.MissingFiles++;
                    result.Issues.Add("Missing file: " + entry.RelativeBackupPath);
                    continue;
                }

                if (!string.IsNullOrEmpty(entry.Sha256))
                {
                    try
                    {
                        string actualHash = HashHelper.ComputeFileSha256(fullBackupFile);
                        if (!string.Equals(actualHash, entry.Sha256, StringComparison.OrdinalIgnoreCase))
                        {
                            result.CorruptedFiles++;
                            result.Issues.Add("Hash mismatch: " + entry.RelativeBackupPath);
                        }
                    }
                    catch (Exception ex)
                    {
                        result.CorruptedFiles++;
                        result.Issues.Add("Could not read file " + entry.RelativeBackupPath + ": " + ex.Message);
                    }
                }
            }

            result.IsValid = result.MissingFiles == 0 && result.CorruptedFiles == 0;
            result.Summary = result.IsValid
                ? "Verified (" + result.CheckedFiles + " file(s))"
                : "Issues: " + result.MissingFiles + " missing, " + result.CorruptedFiles + " corrupted";
            return result;
        }

        public string ResolveBackedUpFile(BackupManifest manifest, string originalPath)
        {
            if (manifest == null || string.IsNullOrWhiteSpace(originalPath))
            {
                return null;
            }

            var match = manifest.Files.FirstOrDefault(f => string.Equals(f.OriginalPath, originalPath, StringComparison.OrdinalIgnoreCase));
            if (match == null) return null;

            string full = Path.Combine(manifest.FolderPath, "files", match.RelativeBackupPath);
            return File.Exists(full) ? full : null;
        }

        public string GetCategoryDirectory(BackupCategory category)
        {
            switch (category)
            {
                case BackupCategory.Original: return _directories.OriginalBackupsDirectory;
                case BackupCategory.PinkMode: return _directories.PinkBackupsDirectory;
                case BackupCategory.WorkMode: return _directories.WorkBackupsDirectory;
                case BackupCategory.AutoPreSwitch: return _directories.AutoBackupsDirectory;
                default: return _directories.SnapshotsDirectory;
            }
        }

        private static string EnsureUniqueDirectory(string parentDir, string desiredName)
        {
            string candidate = Path.Combine(parentDir, desiredName);
            int counter = 1;
            while (Directory.Exists(candidate))
            {
                counter++;
                candidate = Path.Combine(parentDir, desiredName + "_" + counter);
            }
            return candidate;
        }

        private void BackupSingleFileIfExists(string sourcePath, string filesRoot, string logicalType, string relativeFolder, BackupManifest manifest)
        {
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            {
                return;
            }

            string normalized = Path.GetFullPath(sourcePath);
            if (manifest.Files.Any(f => string.Equals(f.OriginalPath, normalized, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            string relPath = Path.Combine(relativeFolder.Replace('/', Path.DirectorySeparatorChar), Path.GetFileName(normalized));
            CopyFileIntoBackup(normalized, filesRoot, logicalType, relPath, manifest);
        }

        private void CopyFileIntoBackup(string sourcePath, string filesRoot, string logicalType, string relativeBackupPath, BackupManifest manifest)
        {
            try
            {
                string destPath = Path.Combine(filesRoot, relativeBackupPath);
                string destDir = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
                {
                    Directory.CreateDirectory(destDir);
                }

                // Read with FileShare.ReadWrite so locked files like active Rainmeter.ini still copy safely!
                using (var src = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var dst = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    src.CopyTo(dst);
                }

                var fi = new FileInfo(destPath);
                string hash = HashHelper.ComputeFileSha256(destPath);

                manifest.Files.Add(new BackupFileEntry
                {
                    LogicalType = logicalType,
                    OriginalPath = Path.GetFullPath(sourcePath),
                    RelativeBackupPath = relativeBackupPath,
                    Sha256 = hash,
                    SizeBytes = fi.Length
                });
            }
            catch (Exception ex)
            {
                _logger.Warn("Backup", "Skipped file '" + sourcePath + "': " + ex.Message);
            }
        }

        private void CopyDirectoryIntoBackup(string sourceDir, string filesRoot, string logicalType, string relativeRoot, BackupManifest manifest)
        {
            try
            {
                long runningBytes = 0;
                string[] files = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories);
                foreach (string file in files)
                {
                    var fi = new FileInfo(file);
                    if (runningBytes + fi.Length > MaxSingleFolderBackupBytes)
                    {
                        _logger.Warn("Backup", "Reached 250 MB safety cap while backing up '" + sourceDir + "'. Remaining files were skipped.");
                        break;
                    }

                    string rel = PathValidator.GetRelativePathSafe(sourceDir, file);
                    string destRel = Path.Combine(relativeRoot, rel);
                    CopyFileIntoBackup(file, filesRoot, logicalType, destRel, manifest);
                    runningBytes += fi.Length;
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Backup", "Could not fully back up folder '" + sourceDir + "': " + ex.Message);
            }
        }
    }
}
