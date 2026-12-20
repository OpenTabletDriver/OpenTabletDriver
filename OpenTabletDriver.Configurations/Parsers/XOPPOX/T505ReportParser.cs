using System.Diagnostics.CodeAnalysis;
using System.Linq;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.XOPPOX
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class T505ReportParser : IReportParser<IDeviceReport>
    {
        private const byte VENDOR_REPORT_ID = 0x06;
        private const byte PEN_LEAVING = 0x0F;

        private bool[]? _lastAuxButtons;

        public IDeviceReport Parse(byte[] report)
        {
            // Interface 2 only sends standard-mode reports (IDs 1, 2, 4, 5) if the init did not apply.
            if (report.Length < 13 || report[0] != VENDOR_REPORT_ID)
                return new DeviceReport(report);

            // Byte 10: 0x05 near, 0x0A far, 0x0F pen leaving or gone. Coordinates are stale at 0x0F,
            // but tablet button presses still arrive in such reports.
            if (report[10] == PEN_LEAVING)
            {
                var auxReport = new T505AuxReport(report);
                bool auxChanged = _lastAuxButtons == null || !auxReport.AuxButtons.SequenceEqual(_lastAuxButtons);
                _lastAuxButtons = auxReport.AuxButtons;

                return auxChanged ? auxReport : new OutOfRangeReport(report);
            }

            var tabletReport = new T505TabletReport(report);
            _lastAuxButtons = tabletReport.AuxButtons;
            return tabletReport;
        }
    }
}
