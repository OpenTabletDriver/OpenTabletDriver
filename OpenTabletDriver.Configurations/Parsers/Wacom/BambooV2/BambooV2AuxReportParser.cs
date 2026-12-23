using System.Diagnostics.CodeAnalysis;
using OpenTabletDriver.Plugin.Tablet;
using OpenTabletDriver.Plugin.Tablet.Touch;

namespace OpenTabletDriver.Configurations.Parsers.Wacom.BambooV2
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class BambooV2AuxReportParser : IReportParser<IDeviceReport>
    {
        public virtual IDeviceReport Parse(byte[] data)
        {
            return data[0] switch
            {
                0x02 => new BambooV2AuxReport(data, ref prevTouches),
                _ => new DeviceReport(data),
            };
        }

        private TouchPoint?[]? prevTouches;
    }
}
