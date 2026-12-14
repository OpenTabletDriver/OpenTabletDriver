using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.XOPPOX
{
    public struct T505AuxReport : IAuxReport
    {
        public T505AuxReport(byte[] report)
        {
            Raw = report;
            AuxButtons = ParseAuxButtons(report);
        }

        /// <summary>
        /// Tablet buttons are active-low bits in bytes 11 and 12, listed here in physical order.
        /// Byte 11 is 0xFF and byte 12 is 0x33 with no button pressed.
        /// </summary>
        public static bool[] ParseAuxButtons(byte[] report) =>
        [
            !report[12].IsBitSet(0),
            !report[12].IsBitSet(5),
            !report[12].IsBitSet(1),
            !report[12].IsBitSet(4),
            !report[11].IsBitSet(6),
            !report[11].IsBitSet(7),
            !report[11].IsBitSet(5),
            !report[11].IsBitSet(4),
        ];

        public byte[] Raw { set; get; }
        public bool[] AuxButtons { set; get; }
    }
}
