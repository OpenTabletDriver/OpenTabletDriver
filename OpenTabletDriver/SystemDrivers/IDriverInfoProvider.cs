using System;
using System.Diagnostics;

namespace OpenTabletDriver.SystemDrivers
{
    internal interface IDriverInfoProvider
    {
        DriverInfo? GetDriverInfo(Lazy<Process[]> systemProcesses);
    }
}
