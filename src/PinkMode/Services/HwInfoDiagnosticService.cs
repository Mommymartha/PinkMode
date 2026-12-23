using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace PinkMode.Services
{
    public class HwInfoStatus
    {
        public bool ProcessRunning { get; set; }
        public bool RegistryKeyExists { get; set; }
        public bool SensorsLive { get; set; }
        public string Sensor0Label { get; set; } = string.Empty;
        public string Sensor0Value { get; set; } = string.Empty;
        public string Sensor1Label { get; set; } = string.Empty;
        public string Sensor1Value { get; set; } = string.Empty;
        public string Sensor2Label { get; set; } = string.Empty;
        public string Sensor2Value { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Guidance { get; set; } = string.Empty;
    }

    public static class HwInfoDiagnosticService
    {
        private const string VsbKeyPath = @"SOFTWARE\HWiNFO64\VSB";

        public static HwInfoStatus Inspect()
        {
            var status = new HwInfoStatus();
            try
            {
                status.ProcessRunning = Process.GetProcessesByName("HWiNFO64").Length > 0;
            }
            catch { }

            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(VsbKeyPath, false))
                {
                    if (key != null)
                    {
                        status.RegistryKeyExists = true;
                        status.Sensor0Label = key.GetValue("Label0")?.ToString() ?? string.Empty;
                        status.Sensor0Value = key.GetValue("ValueRaw0")?.ToString() ?? string.Empty;
                        status.Sensor1Label = key.GetValue("Label1")?.ToString() ?? string.Empty;
                        status.Sensor1Value = key.GetValue("ValueRaw1")?.ToString() ?? string.Empty;
                        status.Sensor2Label = key.GetValue("Label2")?.ToString() ?? string.Empty;
                        status.Sensor2Value = key.GetValue("ValueRaw2")?.ToString() ?? string.Empty;
                        status.SensorsLive = !string.IsNullOrWhiteSpace(status.Sensor0Label) && !string.IsNullOrWhiteSpace(status.Sensor0Value);
                    }
                }
            }
            catch { }

            if (status.SensorsLive)
            {
                status.Summary = string.Format("Live ({0}: {1}, {2}: {3}, {4}: {5})",
                    status.Sensor0Label, status.Sensor0Value,
                    status.Sensor1Label, status.Sensor1Value,
                    status.Sensor2Label, status.Sensor2Value);
                status.Guidance = "HWiNFO64 Gadget sensors are reporting live data to Rainmeter.";
            }
            else if (status.ProcessRunning && !status.RegistryKeyExists)
            {
                status.Summary = "HWiNFO64 running, Gadget reporting OFF";
                status.Guidance = "Open HWiNFO64 Sensors > Settings > HWiNFO Gadget > check 'Enable reporting to Gadget', then enable GPU Temp (0), GPU Load (1), VRAM (2).";
            }
            else if (status.RegistryKeyExists && !status.SensorsLive)
            {
                status.Summary = "Registry key exists, no live sensor values";
                status.Guidance = "Start HWiNFO64 in Sensors-only mode and verify 'Report value in Gadget' is enabled for your RTX 3050 sensors.";
            }
            else
            {
                status.Summary = "HWiNFO64 not running";
                status.Guidance = "System widget safely shows '--' instead of fake 0.0°C readings until HWiNFO64 Sensors-only mode is running with Gadget reporting enabled.";
            }

            return status;
        }
    }
}
