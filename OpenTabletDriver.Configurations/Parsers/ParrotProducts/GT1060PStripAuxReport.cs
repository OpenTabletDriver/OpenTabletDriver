using System;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.ParrotProducts
{
    /// <summary>
    /// The 10 media keys printed above the active area. While the pen is over them, the tablet sets
    /// bit 15 of Y and snaps X to the centre of the key under the pen (200, 609, ... 3881).
    /// A key counts as pressed when the pen tip is pushed down on it.
    /// </summary>
    public struct GT1060PStripAuxReport : IAuxReport
    {
        private const int KEY_COUNT = 10;
        private const int FIRST_KEY_X = 200;
        private const int KEY_SPACING = 409;

        // Hovering over the strip reads up to ~90; deliberate taps read 120 and above.
        private const uint PRESS_THRESHOLD = 150;

        public GT1060PStripAuxReport(byte[] report)
        {
            Raw = report;
            AuxButtons = new bool[KEY_COUNT];

            if (GT1060PTabletReport.ReadPressure(report) >= PRESS_THRESHOLD)
            {
                int x = (report[1] << 8) | report[2];
                int key = Math.Clamp((x - FIRST_KEY_X + KEY_SPACING / 2) / KEY_SPACING, 0, KEY_COUNT - 1);
                AuxButtons[key] = true;
                IsKeyPressed = true;
            }
        }

        public byte[] Raw { set; get; }
        public bool[] AuxButtons { set; get; }

        internal bool IsKeyPressed { get; }

        internal static bool IsOnStrip(byte[] report) => (report[3] & 0x80) != 0;

        internal static GT1060PStripAuxReport Released(byte[] report) => new GT1060PStripAuxReport
        {
            Raw = report,
            AuxButtons = new bool[KEY_COUNT]
        };
    }
}
