using System.Numerics;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.Bosto
{
    public struct BostoHdxTabletReport : ITabletReport
    {
        public BostoHdxTabletReport(byte[] report)
        {
            Raw = report;

            // X, Y and pressure are big-endian
            Position = new Vector2
            {
                X = (report[2] << 8) | report[3],
                Y = (report[4] << 8) | report[5]
            };

            // 11-bit pressure in the top bits of bytes 6-7; the idle value while hovering is not zero
            Pressure = report[1].IsBitSet(6) ? (uint)(((report[6] << 8) | report[7]) >> 5) : 0;

            // Both barrel buttons are reported through the same bit
            PenButtons =
            [
                report[1].IsBitSet(1)
            ];
        }

        public byte[] Raw { set; get; }
        public Vector2 Position { set; get; }
        public uint Pressure { set; get; }
        public bool[] PenButtons { set; get; }
    }
}
