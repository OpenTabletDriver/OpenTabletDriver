using OpenTabletDriver.Plugin.Tablet;
using OpenTabletDriver.Plugin.Tablet.Wheel;

namespace OpenTabletDriver.Configurations.Parsers.Veikk
{
    public struct VeikkA15ProAuxReport : IAuxReport, IWheelButtonReport
    {
        public VeikkA15ProAuxReport(byte[] report, bool[] auxState, bool[] wheelButtonState)
        {
            Raw = report;

            var buttonMask = report[4] | (report[5] << 8) | (report[6] << 16);
            var pressed = report[3] != 0;

            for (var i = 0; i < auxState.Length; i++)
            {
                if ((buttonMask & (1 << i)) != 0)
                    auxState[i] = pressed;
            }

            // The dial center click is reported as bit 16 instead of an auxiliary button bit.
            if ((buttonMask & (1 << 16)) != 0)
                wheelButtonState[0] = pressed;

            AuxButtons = [.. auxState];
            WheelButtons = [[wheelButtonState[0]]];
        }

        public byte[] Raw { get; set; }
        public bool[] AuxButtons { get; set; }
        public bool[][] WheelButtons { get; set; }
    }
}
