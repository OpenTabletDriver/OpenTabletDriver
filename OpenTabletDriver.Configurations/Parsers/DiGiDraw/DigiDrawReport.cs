using System.Numerics;
using System.Runtime.CompilerServices;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.DiGiDraw
{
    public struct DigiDrawReport : ITabletReport, ITiltReport
    {
        public DigiDrawReport(byte[] report)
        {
            Raw = report;

            Position = new Vector2
            {
                X = Unsafe.ReadUnaligned<ushort>(ref report[2]),
                Y = Unsafe.ReadUnaligned<ushort>(ref report[4]),
            };

            Pressure = Unsafe.ReadUnaligned<ushort>(ref report[6]);

            PenButtons =
            [
                report[1].IsBitSet(1),
                report[1].IsBitSet(2),
            ];

            Tilt = new Vector2
            {
                X = (sbyte)report[8],
                Y = (sbyte)report[9],
            };
        }

        public byte[] Raw { get; set; }
        public Vector2 Position { get; set; }
        public uint Pressure { get; set; }
        public bool[] PenButtons { get; set; }
        public Vector2 Tilt { get; set; }
    }
}
