using System;
using System.Diagnostics;
using System.Linq;
using OpenTabletDriver.Interop;
using OpenTabletDriver.Plugin;

namespace OpenTabletDriver.SystemDrivers.InfoProviders
{
    internal class TabletDriverInfoProvider : IDriverInfoProvider
    {
        private readonly string[] ProcessNames =
        [
            "TabletDriverGUI",
            "TabletDriverService",
        ];

        public DriverInfo? GetDriverInfo(Lazy<Process[]> systemProcesses)
        {
            if (SystemInterop.CurrentPlatform == PluginPlatform.Windows)
            {
                var processes = systemProcesses.Value.Where(p => Enumerable.Contains(ProcessNames, p.ProcessName)).ToArray();
                if (processes.Length != 0)
                {
                    return new DriverInfo
                    {
                        Name = "TabletDriver",
                        Processes = processes,
                        Status = DriverStatus.Active | DriverStatus.Blocking // TabletDriver opens tablets in exclusive mode by default
                    };
                }
            }

            return null;
        }
    }
}
