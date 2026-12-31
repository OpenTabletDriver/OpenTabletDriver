using System.Numerics;
using System.Runtime.CompilerServices;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.DiGiDraw
{
    public struct DiGiDrawReport : ITabletReport, ITiltReport
    {
        private const float _maxX = 57300;
        private const float _maxY = 35800;

        private const float _xScale = _maxX / 32767;
        private const float _yScale = _maxY / 32767;

        public DiGiDrawReport(byte[] report)
        {
            Raw = report;

            Position = new Vector2
            {
                X = Unsafe.ReadUnaligned<ushort>(ref report[2]) * _xScale,
                Y = Unsafe.ReadUnaligned<ushort>(ref report[4]) * _yScale,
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
