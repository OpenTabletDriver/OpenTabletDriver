using System.Diagnostics.CodeAnalysis;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.Bosto
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class BostoHdxReportParser : IReportParser<IDeviceReport>
    {
        public IDeviceReport Parse(byte[] data)
        {
            // Report ID 0x02 carries pen data; bit 5 of the status byte is set while the pen is in range
            if (data[0] == 0x02 && data[1].IsBitSet(5))
                return new BostoHdxTabletReport(data);

            return new OutOfRangeReport(data);
        }
    }
}
