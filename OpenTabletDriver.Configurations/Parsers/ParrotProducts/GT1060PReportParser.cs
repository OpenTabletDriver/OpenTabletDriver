using System.Diagnostics.CodeAnalysis;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.ParrotProducts
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class GT1060PReportParser : IReportParser<IDeviceReport>
    {
        private const byte REPORT_ID = 0x06;
        private const byte OUT_OF_RANGE = 0x0F;

        // Set when the last report pressed a key on the media-key strip, so a release can be sent
        // once the pen leaves the strip.
        private bool _stripKeyPressed;

        public IDeviceReport Parse(byte[] report)
        {
            if (report.Length < 11 || report[0] != REPORT_ID)
                return new DeviceReport(report);

            if (GT1060PStripAuxReport.IsOnStrip(report) && report[10] != OUT_OF_RANGE)
            {
                var stripReport = new GT1060PStripAuxReport(report);
                _stripKeyPressed = stripReport.IsKeyPressed;
                return stripReport;
            }

            if (_stripKeyPressed)
            {
                _stripKeyPressed = false;
                return GT1060PStripAuxReport.Released(report);
            }

            return report[10] == OUT_OF_RANGE
                ? new OutOfRangeReport(report)
                : new GT1060PTabletReport(report);
        }
    }
}
