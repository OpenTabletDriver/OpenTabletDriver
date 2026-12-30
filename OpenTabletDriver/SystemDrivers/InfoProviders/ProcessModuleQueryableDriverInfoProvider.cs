using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using OpenTabletDriver.Interop;
using OpenTabletDriver.Plugin;

namespace OpenTabletDriver.SystemDrivers.InfoProviders
{
    internal abstract class ProcessModuleQueryableDriverInfoProvider : IDriverInfoProvider
    {
        protected abstract string FriendlyName { get; }
        protected abstract string LinuxFriendlyName { get; }
        protected abstract string LinuxModuleName { get; }
        protected abstract string[] WinProcessNames { get; }
        protected abstract string[] Heuristics { get; }

        private static string? pnpUtil;
        private static string? linuxModules;

        public DriverInfo? GetDriverInfo(Lazy<Process[]> systemProcesses)
        {
            return SystemInterop.CurrentPlatform switch
            {
                PluginPlatform.Windows => GetWinDriverInfo(systemProcesses.Value),
                PluginPlatform.Linux => GetLinuxDriverInfo(systemProcesses),
                _ => null
            };
        }

        protected virtual DriverInfo? GetWinDriverInfo(Process[] systemProcesses)
        {
            if (pnpUtil == null) throw new InvalidOperationException($"pnpUtil is null. Run {nameof(Refresh)}() first");

            var match = Heuristics.Any(name => Regex.IsMatch(pnpUtil, name, RegexOptions.IgnoreCase));
            if (match)
            {
                Process[] processes = [.. systemProcesses.Where(p =>
                    WinProcessNames.Concat(Heuristics).Any(n => Regex.IsMatch(p.ProcessName, n, RegexOptions.IgnoreCase)))];

                var status = DriverStatus.Blocking;
                if (processes.Length != 0)
                    status |= DriverStatus.Active;

                return new DriverInfo
                {
                    Name = FriendlyName,
                    Processes = processes.Length != 0 ? processes : [],
                    Status = status,
                };
            }

            return null;
        }

        protected virtual DriverInfo? GetLinuxDriverInfo(Lazy<Process[]> systemProcesses)
        {
            // short circuit if modules aren't filled
            if (string.IsNullOrEmpty(linuxModules))
                return null;

            if (Regex.IsMatch(linuxModules, LinuxModuleName))
            {
                return new DriverInfo
                {
                    Name = LinuxFriendlyName,
                    Processes = [],
                    Status = DriverStatus.Active | DriverStatus.Blocking
                };
            }
            else
            {
                return null;
            }
        }

        internal static void Refresh()
        {
            switch (SystemInterop.CurrentPlatform)
            {
                case PluginPlatform.Windows:
                {
                    var pnputilProc = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "pnputil.exe",
                            Arguments = "-e",
                            UseShellExecute = false,
                            RedirectStandardOutput = true
                        }
                    };

                    pnputilProc.Start();
                    pnpUtil = pnputilProc.StandardOutput.ReadToEnd();
                    break;
                }
                case PluginPlatform.Linux:
                {
                    if (File.Exists("/proc/modules"))
                        linuxModules = File.ReadAllText("/proc/modules");
                    else
                    {
                        // TODO: check /proc/config.gz for the following keys defined with the value 'y' or 'm'
                        // |  module name  |    config.gz key    |
                        // | ------------- | ------------------- |
                        // |  hid_uclogic  | CONFIG_HID_UCLOGIC  |
                        // |   wacom       |  CONFIG_HID_WACOM   |

                        Log.Write(nameof(ProcessModuleQueryableDriverInfoProvider),
                            "Unable to probe kernel modules. Foreign driver detection may be unavailable.");
                    }

                    break;
                }
            }
        }
    }
}
