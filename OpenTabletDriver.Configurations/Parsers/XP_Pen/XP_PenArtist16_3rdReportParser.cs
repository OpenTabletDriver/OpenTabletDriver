using System.Diagnostics.CodeAnalysis;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.XP_Pen
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class XP_PenArtist16_3rdReportParser : IReportParser<IDeviceReport>
    {
        public IDeviceReport Parse(byte[] report)
        {
            if (report[1] == 0xC0)
                return new OutOfRangeReport(report);

            // The tablet throw inits sent its way back to us, we ignore them.
            if (report[1] == 0xB4)
                return new DeviceReport(report);

            // button and scroll input only here
            if (report[1] == 0xF0)
                return new XP_PenAuxReport(report, secondWheelBitOffset: -2);

            // pen input only 0xA*
            if ((report[1] & 0xF0) == 0xA0)
                return new XP_PenTabletGen2Report(report, pressureBitResolution: 0x3FFF); // 16K

            // fall through to default
            return new DeviceReport(report);
        }
    }
}
