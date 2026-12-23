using System;
using Microsoft.Win32;

namespace PinkMode.Services
{
    public class StartupService : IStartupService
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppValueName = "PinkMode";

        private readonly ILogger _logger;

        public StartupService(ILogger logger)
        {
            _logger = logger;
        }

        public bool IsEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    object val = key?.GetValue(AppValueName);
                    return val != null && !string.IsNullOrWhiteSpace(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public bool Enable(string executablePath, out string error)
        {
            error = string.Empty;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null)
                    {
                        error = "Could not open Windows startup Run key.";
                        return false;
                    }
                    string cmd = "\"" + executablePath + "\" --startup";
                    key.SetValue(AppValueName, cmd, RegistryValueKind.String);
                }
                _logger.Success("Startup", "Enabled launch with Windows (HKCU Run key).");
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to enable Windows startup: " + ex.Message;
                _logger.Error("Startup", error);
                return false;
            }
        }

        public bool Disable(out string error)
        {
            error = string.Empty;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null)
                    {
                        return true;
                    }
                    if (key.GetValue(AppValueName) != null)
                    {
                        key.DeleteValue(AppValueName, false);
                    }
                }
                _logger.Success("Startup", "Disabled launch with Windows.");
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to disable Windows startup: " + ex.Message;
                _logger.Error("Startup", error);
                return false;
            }
        }
    }
}
