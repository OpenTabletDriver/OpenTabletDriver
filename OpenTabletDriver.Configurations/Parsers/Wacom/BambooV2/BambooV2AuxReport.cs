using System.Numerics;
using System.Runtime.CompilerServices;
using OpenTabletDriver.Plugin.Tablet;
using OpenTabletDriver.Plugin.Tablet.Touch;

namespace OpenTabletDriver.Configurations.Parsers.Wacom
{
    public struct BambooV2AuxReport : ITouchReport, IAuxReport
    {
        public BambooV2AuxReport(byte[] report, ref TouchPoint?[]? prevTouches)
        {
            Raw = report;
            Touches = prevTouches ?? new TouchPoint[2];

            for (byte i = 0; i < 2; i++)
            {
                var offset = (report[1] & 0x80) > 0 ? (8 * i) : (9 * i);
                bool contactActive = (report[offset + 3] & 0x80) > 0;

                if (!contactActive)
                    Touches[i] = null;
                else
                {
                    // Note: Bamboo don't seem to report contact sizes
                    Touches[i] = new TouchPoint
                    {
                        TouchID = i,
                        Position = new Vector2
                        {
                            X = Unsafe.ReadUnaligned<ushort>(ref report[3 + offset]) & 0x7ff,
                            Y = Unsafe.ReadUnaligned<ushort>(ref report[5 + offset]) & 0x7ff,
                        },
                    };
                }
            }

            prevTouches = (TouchPoint[])Touches.Clone();

            var auxByte = report[1];
            AuxButtons =
            [
                auxByte.IsBitSet(0),
                auxByte.IsBitSet(1),
                auxByte.IsBitSet(2),
                auxByte.IsBitSet(3),
            ];
        }

        public byte[] Raw { set; get; }
        public bool[] AuxButtons { set; get; }
        public TouchPoint?[] Touches { set; get; }
    }
}
