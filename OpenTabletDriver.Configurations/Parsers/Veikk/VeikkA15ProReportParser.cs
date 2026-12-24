using System.Diagnostics.CodeAnalysis;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.Veikk
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class VeikkA15ProReportParser : IReportParser<IDeviceReport>
    {
        private readonly bool[] auxState = new bool[12];
        private readonly bool[] wheelButtonState = new bool[1];

        public IDeviceReport Parse(byte[] report)
        {
            return report[1] switch
            {
                0x41 when report[2] is 0xC0 => new OutOfRangeReport(report),
                0x41 => new VeikkA15TabletReport(report),
                0x42 when report[2] is 0x01 => new VeikkA15ProAuxReport(report, auxState, wheelButtonState),
                0x42 when report[2] is 0x03 => new VeikkRelativeWheelReport(report),
                0x43 => new DeviceReport(report), // touchpad report not supported yet
                _ => new DeviceReport(report),
            };
        }
    }
}
