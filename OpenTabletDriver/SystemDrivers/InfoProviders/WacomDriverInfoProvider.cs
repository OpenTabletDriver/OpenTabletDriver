using System;
using System.Diagnostics;

namespace OpenTabletDriver.SystemDrivers.InfoProviders
{
    internal class WacomDriverInfoProvider : ProcessModuleQueryableDriverInfoProvider
    {
        protected override string FriendlyName => "Wacom";

        protected override string LinuxFriendlyName => FriendlyName;

        protected override string LinuxModuleName => "wacom";

        protected override string[] WinProcessNames { get; } = [];

        protected override string[] Heuristics { get; } =
        [
            "Wacom",
        ];

        protected override DriverInfo? GetWinDriverInfo(Process[] systemProcesses)
        {
            var info = base.GetWinDriverInfo(systemProcesses);
            if (info != null)
            {
                // wacom drivers doesn't block access/detection.
                info.Status &= ~DriverStatus.Blocking;

                // wacom filter drivers causes feature reports to be blocked
                // which causes issues when wacom driver is not running and the
                // tablet has to be re-initialized using a feature report.
                info.Status |= DriverStatus.Flaky;
            }

            return info;
        }

        protected override DriverInfo? GetLinuxDriverInfo(Lazy<Process[]> systemProcesses)
        {
            var info = base.GetLinuxDriverInfo(systemProcesses);
            if (info != null)
            {
                // wacom drivers doesn't block access/detection
                info.Status &= ~DriverStatus.Blocking;
            }

            return info;
        }
    }
}
