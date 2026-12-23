using System;
using System.IO;
using PinkMode.Helpers;
using PinkMode.Models;

namespace PinkMode.Services
{
    public class ConfigService
    {
        private readonly DirectoryService _directories;
        private readonly ILogger _logger;

        public ConfigService(DirectoryService directories, ILogger logger)
        {
            _directories = directories;
            _logger = logger;
        }

        public AppConfig LoadConfig()
        {
            string path = _directories.ConfigFilePath;
            if (!File.Exists(path))
            {
                var created = new AppConfig
                {
                    BackupRootDirectory = _directories.RootDirectory
                };
                SaveConfig(created);
                _logger.Info("Config", "Created default configuration at " + path);
                return created;
            }

            try
            {
                AppConfig loaded = JsonHelper.LoadFromFile<AppConfig>(path);
                if (loaded == null)
                {
                    throw new InvalidDataException("Configuration JSON deserialized to null.");
                }
                if (string.IsNullOrWhiteSpace(loaded.BackupRootDirectory))
                {
                    loaded.BackupRootDirectory = _directories.RootDirectory;
                }
                return loaded;
            }
            catch (Exception ex)
            {
                // Preserve corrupt file safely instead of overwriting it silently.
                try
                {
                    string quarantine = path + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    File.Copy(path, quarantine, true);
                    _logger.Warn("Config", "Backed up unreadable config file to " + quarantine);
                }
                catch { }

                _logger.Error("Config", "Failed to load config.json: " + ex.Message + ". Using safe defaults.");
                return new AppConfig { BackupRootDirectory = _directories.RootDirectory };
            }
        }

        public void SaveConfig(AppConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            _directories.EnsureStructure();
            JsonHelper.SaveToFile(_directories.ConfigFilePath, config);
            _logger.Info("Config", "Saved configuration to " + _directories.ConfigFilePath);
        }

        public AppState LoadState()
        {
            string path = _directories.StateFilePath;
            if (!File.Exists(path))
            {
                var fresh = new AppState();
                SaveState(fresh);
                return fresh;
            }

            try
            {
                AppState state = JsonHelper.LoadFromFile<AppState>(path);
                return state ?? new AppState();
            }
            catch (Exception ex)
            {
                _logger.Warn("State", "Could not read state.json (" + ex.Message + "); initializing clean state.");
                return new AppState();
            }
        }

        public void SaveState(AppState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            _directories.EnsureStructure();
            JsonHelper.SaveToFile(_directories.StateFilePath, state);
        }
    }
}
