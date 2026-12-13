using System;
using System.Numerics;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.ParrotProducts
{
    public struct GT1060PTabletReport : ITabletReport
    {
        // Byte 9 holds the barrel button state: 0x02 none, 0x04 lower, 0x06 upper.
        private const byte BUTTON_LOWER = 0x04;
        private const byte BUTTON_UPPER = 0x06;

        public GT1060PTabletReport(byte[] report)
        {
            Raw = report;

            Position = new Vector2
            {
                X = (report[1] << 8) | report[2],
                Y = (report[3] << 8) | report[4]
            };

            Pressure = ReadPressure(report);

            PenButtons =
            [
                report[9] == BUTTON_LOWER,
                report[9] == BUTTON_UPPER
            ];
        }

        public byte[] Raw { set; get; }
        public Vector2 Position { set; get; }
        public uint Pressure { set; get; }
        public bool[] PenButtons { set; get; }

        // Raw pressure is inverted: about 1490 or higher while hovering, decreasing as the tip is pressed.
        private const int PRESSURE_ZERO = 1490;
        private const int MAX_PRESSURE = 1023;

        internal static uint ReadPressure(byte[] report)
        {
            int raw = (report[5] << 8) | report[6];
            return (uint)Math.Clamp(PRESSURE_ZERO - raw, 0, MAX_PRESSURE);
        }
    }
}
