using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using OpenTabletDriver.Interop;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.SystemDrivers.InfoProviders;

namespace OpenTabletDriver.SystemDrivers
{
    /// <summary>
    /// Contains information and hints about an installed tablet driver.
    /// </summary>
    /// <remarks>
    /// See <see cref="GetDriverInfos"/> to get all the currently active tablet drivers.
    /// </remarks>
    public class DriverInfo
    {
        /// <summary>
        /// The human-friendly name of the driver.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// Running processes that might be associated with the driver.
        /// </summary>
        public Process[] Processes { get; init; } = [];

        /// <summary>
        /// Tells how this driver is currently affecting OpenTabletDriver's operations.
        /// </summary>
        public required DriverStatus Status { get; set; }

        /// <summary>
        /// Retrieves all the currently active tablet drivers.
        /// </summary>
        public static IEnumerable<DriverInfo> GetDriverInfos()
        {
            var providers = new IDriverInfoProvider[]
            {
                new WacomDriverInfoProvider(),
                new GaomonDriverInfoProvider(),
                new HuionDriverInfoProvider(),
                new XPPenDriverInfoProvider(),
                new RenamedDigimendDriverInfoProvider(),
                new VeikkDriverInfoDriver(),
                new OpenTabletDriverInfoProvider(),
                new TabletDriverInfoProvider()
            };

            ProcessModuleQueryableDriverInfoProvider.Refresh();

            var systemProcesses = new Lazy<Process[]>(Process.GetProcesses);

            // Remove "UC Logic" duplicates
            return providers.Select(provider => provider.GetDriverInfo(systemProcesses))
                .Where(i => i != null)
                .GroupBy(i => i!.Name)
                .Select(g => g.First()).Cast<DriverInfo>();
        }

        private static readonly string s_WikiUrl = SystemInterop.CurrentPlatform switch
        {
            PluginPlatform.Windows => "https://opentabletdriver.net/Wiki/FAQ/Windows#tablet-driver-interference",
            PluginPlatform.Linux => "https://opentabletdriver.net/Wiki/Documentation/RequiredPermissions#linux",
            _ => $"https://opentabletdriver.net/Wiki/FAQ/{SystemInterop.CurrentPlatform}"
        };

        /// <summary>
        /// Wrapper function for <see cref="GetDriverInfos"/>
        /// </summary>
        /// <returns>A string enumerable per driver found. No strings means no conflicting drivers were found.</returns>
        public static IEnumerable<string> GetDriverConflictStrings()
        {
            foreach (var driverInfo in GetDriverInfos())
            {
                var message = new StringBuilder();
                message.Append($"'{driverInfo.Name}' driver is detected.");

                if (driverInfo.Status.HasFlag(DriverStatus.Blocking))
                    message.Append(" It will block detection of tablets.");
                if (driverInfo.Status.HasFlag(DriverStatus.Flaky))
                    message.Append(" It will cause flaky support to tablets.");
                if (driverInfo.Status.HasFlag(DriverStatus.Uncertain))
                    message.Append(" It may be a false positive.");

                var processStrings = safeGetProcessDetails(driverInfo.Processes);
                message.Append($" Processes found: [" + string.Join(", ", processStrings) + "].");

                message.Append($" If any problems arise, visit '{s_WikiUrl}'.");

                yield return message.ToString();
            }
        }

        private static IEnumerable<string> safeGetProcessDetails(Process[] processes)
        {
            foreach (var driverProcess in processes)
            {
                var details = "";
                try
                {
                    details += driverProcess.ProcessName;
                }
                catch
                {
                    details += "Failed to get ProcessName";
                }

                try
                {
                    details += ": " + driverProcess.MainModule?.FileName;
                }
                catch
                {
                    details += ": Failed to get FileName";
                }
                yield return details;
            }
        }
    }
}
