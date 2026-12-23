using System;
using System.Diagnostics;
using System.IO;

namespace PinkMode.Services
{
    public class WallpaperEngineService : IWallpaperEngineService
    {
        private readonly ILogger _logger;

        public WallpaperEngineService(ILogger logger)
        {
            _logger = logger;
        }

        public bool IsRunning(out string exePath)
        {
            exePath = string.Empty;
            string[] names = { "wallpaper64", "wallpaper32" };
            foreach (string name in names)
            {
                var procs = Process.GetProcessesByName(name);
                foreach (var p in procs)
                {
                    try
                    {
                        string path = p.MainModule?.FileName;
                        if (!string.IsNullOrEmpty(path) && File.Exists(path))
                        {
                            exePath = path;
                            return true;
                        }
                        return true;
                    }
                    catch
                    {
                        return true;
                    }
                    finally
                    {
                        p.Dispose();
                    }
                }
            }
            return false;
        }

        public bool Pause(string exePath, out string error)
        {
            return SendControl(exePath, "-control pause", "paused", out error);
        }

        public bool Resume(string exePath, out string error)
        {
            return SendControl(exePath, "-control play", "resumed", out error);
        }

        private bool SendControl(string exePath, string arguments, string actionLabel, out string error)
        {
            error = string.Empty;
            string target = exePath;
            if (string.IsNullOrWhiteSpace(target) || !File.Exists(target))
            {
                string detected;
                if (IsRunning(out detected) && !string.IsNullOrWhiteSpace(detected))
                {
                    target = detected;
                }
            }

            if (string.IsNullOrWhiteSpace(target) || !File.Exists(target))
            {
                error = "Wallpaper Engine executable was not found.";
                return false;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = target,
                    Arguments = arguments,
                    WorkingDirectory = Path.GetDirectoryName(target),
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var proc = Process.Start(psi))
                {
                    proc?.WaitForExit(3000);
                }
                _logger.Success("WallpaperEngine", "Wallpaper Engine " + actionLabel + " via CLI.");
                return true;
            }
            catch (Exception ex)
            {
                error = "Could not send Wallpaper Engine command: " + ex.Message;
                _logger.Warn("WallpaperEngine", error);
                return false;
            }
        }
    }
}
