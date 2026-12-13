using System;
using System.Diagnostics;

namespace OpenTabletDriver.SystemDrivers.InfoProviders
{
    public class OpenTabletDriverInfoProvider : IDriverInfoProvider
    {
        public DriverInfo? GetDriverInfo(Lazy<Process[]> systemProcesses)
        {
            var daemonInstanceName = "OpenTabletDriver.Daemon";
            if (Instance.Exists(daemonInstanceName) && !Instance.IsOwnerOf(daemonInstanceName))
            {
                return new DriverInfo
                {
                    Name = "OpenTabletDriver",
                    Status = DriverStatus.Active
                };
            }

            return null;
        }
    }
}
