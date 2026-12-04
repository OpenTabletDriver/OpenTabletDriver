using System;
using OpenTabletDriver.Configurations.Parsers.XOPPOX;
using OpenTabletDriver.Plugin.Tablet;
using Xunit;

namespace OpenTabletDriver.Tests
{
    public class T505ReportParserTest
    {
        // Hovering at the centre, no buttons (captured in vendor mode, E1-full-init.txt).
        private const string HOVER =
            "06 08 4d 07 53 06 19 06 83 02 05 ff 33 f4 fe 62 62 00 ff ff 00 00 00 00 00 00 00 00 00 00 00 00 " +
            "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00";

        private static byte[] Report(Action<byte[]>? modify = null)
        {
            var report = Convert.FromHexString(HOVER.Replace(" ", ""));
            modify?.Invoke(report);
            return report;
        }

        private static void SetPressure(byte[] report, int raw)
        {
            report[5] = (byte)(raw >> 8);
            report[6] = (byte)raw;
        }

        [Fact]
        public void Hover_Has_Position_And_No_Pressure()
        {
            var report = Assert.IsType<T505TabletReport>(new T505ReportParser().Parse(Report()));

            Assert.Equal(0x084d, report.Position.X);
            Assert.Equal(0x0753, report.Position.Y);
            Assert.Equal(0u, report.Pressure);
            Assert.Equal(new[] { false, false }, report.PenButtons);
            Assert.DoesNotContain(true, report.AuxButtons);
        }

        [Theory]
        [InlineData(1472, 0u)] // lowest hover seen
        [InlineData(1450, 0u)]
        [InlineData(1300, 150u)] // light touch
        [InlineData(730, 720u)] // firm press
        [InlineData(595, 770u)] // lowest raw seen, clamped
        public void Pressure_Is_Inverted_And_Clamped(int raw, uint expected)
        {
            var report = Assert.IsType<T505TabletReport>(new T505ReportParser().Parse(Report(r => SetPressure(r, raw))));
            Assert.Equal(expected, report.Pressure);
        }

        [Theory]
        [InlineData(0x02, false, false)]
        [InlineData(0x04, true, false)]
        [InlineData(0x06, false, true)]
        public void PenButtons(byte value, bool lower, bool upper)
        {
            var report = Assert.IsType<T505TabletReport>(new T505ReportParser().Parse(Report(r => r[9] = value)));
            Assert.Equal(new[] { lower, upper }, report.PenButtons);
        }

        [Theory]
        [InlineData(0xff, 0x32, 1)]
        [InlineData(0xff, 0x13, 2)]
        [InlineData(0xff, 0x31, 3)]
        [InlineData(0xff, 0x23, 4)]
        [InlineData(0xbf, 0x33, 5)]
        [InlineData(0x7f, 0x33, 6)]
        [InlineData(0xdf, 0x33, 7)]
        [InlineData(0xef, 0x33, 8)]
        public void AuxButtons_In_Physical_Order(byte byte11, byte byte12, int button)
        {
            var report = Assert.IsType<T505TabletReport>(new T505ReportParser().Parse(Report(r =>
            {
                r[11] = byte11;
                r[12] = byte12;
            })));

            for (int i = 0; i < 8; i++)
                Assert.Equal(i == button - 1, report.AuxButtons[i]);
        }

        [Fact]
        public void AuxButtons_Chords()
        {
            // tb1 + tb2 and tb7 + tb8 held together (E0).
            var report = Assert.IsType<T505TabletReport>(new T505ReportParser().Parse(Report(r =>
            {
                r[11] = 0xcf;
                r[12] = 0x12;
            })));

            Assert.Equal(new[] { true, true, false, false, false, false, true, true }, report.AuxButtons);
        }

        [Fact]
        public void PenLeaving_Gives_OutOfRange_Unless_AuxButtons_Changed()
        {
            var parser = new T505ReportParser();

            Assert.IsType<T505TabletReport>(parser.Parse(Report()));
            Assert.IsType<OutOfRangeReport>(parser.Parse(Report(r => r[10] = 0x0f)));

            var press = Assert.IsType<T505AuxReport>(parser.Parse(Report(r =>
            {
                r[10] = 0x0f;
                r[12] = 0x32;
            })));
            Assert.True(press.AuxButtons[0]);

            var release = Assert.IsType<T505AuxReport>(parser.Parse(Report(r => r[10] = 0x0f)));
            Assert.False(release.AuxButtons[0]);

            Assert.IsType<OutOfRangeReport>(parser.Parse(Report(r => r[10] = 0x0f)));
        }

        [Fact]
        public void StandardMode_Reports_Are_Ignored()
        {
            // Report 5 from interface 2 when the tablet is not in vendor mode.
            var report = new T505ReportParser().Parse(Convert.FromHexString("05c0c9067109" + "0000"));
            Assert.IsType<DeviceReport>(report);
        }
    }
}
