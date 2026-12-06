using System.Diagnostics.CodeAnalysis;
using OpenTabletDriver.Configurations.Parsers.Wacom.IntuosV2;
using OpenTabletDriver.Plugin.Tablet;
using OpenTabletDriver.Plugin.Tablet.Touch;

namespace OpenTabletDriver.Configurations.Parsers.Wacom.CintiqV2
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class CintiqV2ReportParser : IntuosV2ReportParser
    {
        public override IDeviceReport Parse(byte[] data)
        {
            return data[0] switch
            {
                0x20 => new CintiqV2TouchReport(data, ref prevTouches),
                _ => base.Parse(data)
            };
        }

        private TouchPoint[]? prevTouches;
    }
}
