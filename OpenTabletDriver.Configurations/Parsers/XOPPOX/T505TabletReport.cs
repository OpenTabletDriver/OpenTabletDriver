using System;
using System.Numerics;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.XOPPOX
{
    /// <summary>
    /// Vendor report (ID 0x06, 64 bytes) of the T505 (08f2:6811) after the 0x08 0x03 feature report.
    /// Pen and tablet buttons share the same report, so every report carries both.
    /// </summary>
    public struct T505TabletReport : ITabletReport, IAuxReport
    {
        /// <summary>
        /// Raw pressure is inverted. With no contact it stays above this value
        /// (hover measured at 1472-1640 depending on position, height and pen buttons).
        /// </summary>
        public const int CONTACT_THRESHOLD = 1450;

        /// <summary>
        /// Firm presses bottom out at a raw value of ~680, i.e. 1450 - 680.
        /// </summary>
        public const int MAX_PRESSURE = 770;

        public T505TabletReport(byte[] report)
        {
            Raw = report;

            Position = new Vector2
            {
                X = report[1] << 8 | report[2],
                Y = report[3] << 8 | report[4]
            };

            int rawPressure = report[5] << 8 | report[6];
            Pressure = (uint)Math.Clamp(CONTACT_THRESHOLD - rawPressure, 0, MAX_PRESSURE);

            // 0x02 = no button, 0x04 = lower button, 0x06 = upper button.
            // The pen does not report its buttons while the tip is pressed.
            PenButtons =
            [
                report[9] == 0x04,
                report[9] == 0x06,
            ];

            AuxButtons = T505AuxReport.ParseAuxButtons(report);
        }

        public byte[] Raw { set; get; }
        public Vector2 Position { set; get; }
        public uint Pressure { set; get; }
        public bool[] PenButtons { set; get; }
        public bool[] AuxButtons { set; get; }
    }
}
