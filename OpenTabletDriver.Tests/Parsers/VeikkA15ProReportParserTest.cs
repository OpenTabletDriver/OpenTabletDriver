using OpenTabletDriver.Configurations.Parsers.Veikk;
using OpenTabletDriver.Plugin.Tablet;
using OpenTabletDriver.Plugin.Tablet.Wheel;
using Xunit;

namespace OpenTabletDriver.Tests.Parsers
{
    public class VeikkA15ProReportParserTest
    {
        [Fact]
        public void PenReportIsParsed()
        {
            var parser = new VeikkA15ProReportParser();
            var report = parser.Parse([0x09, 0x41, 0xA2, 0x34, 0x12, 0x78, 0x56, 0x00, 0x04]);

            var tabletReport = Assert.IsAssignableFrom<ITabletReport>(report);
            Assert.Equal(0x1234, tabletReport.Position.X);
            Assert.Equal(0x5678, tabletReport.Position.Y);
            Assert.Equal(0x0400u, tabletReport.Pressure);
            Assert.Equal(new[] { true, false }, tabletReport.PenButtons);
        }

        [Fact]
        public void OutOfRangePenReportIsParsed()
        {
            var parser = new VeikkA15ProReportParser();
            var report = parser.Parse([0x09, 0x41, 0xC0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00]);

            Assert.IsType<OutOfRangeReport>(report);
        }

        [Fact]
        public void AuxButtonsTrackPressAndReleaseState()
        {
            var parser = new VeikkA15ProReportParser();

            // Press button 8 (0x0100), then button 6 (0x0040) while button 8 is held.
            Assert.Equal(ExpectedButtons(8), ParseAuxButtons(parser, 0x01, 0x0100));
            Assert.Equal(ExpectedButtons(6, 8), ParseAuxButtons(parser, 0x01, 0x0040));

            // Release button 6, then button 8.
            Assert.Equal(ExpectedButtons(8), ParseAuxButtons(parser, 0x00, 0x0040));
            Assert.Equal(ExpectedButtons(), ParseAuxButtons(parser, 0x00, 0x0100));
        }

        [Fact]
        public void AuxAndWheelButtonsTrackStateIndependently()
        {
            var parser = new VeikkA15ProReportParser();

            // The dial center click is reported as bit 16.
            var report = parser.Parse(AuxReport(0x01, 0x10000));
            Assert.Equal(ExpectedButtons(), Assert.IsAssignableFrom<IAuxReport>(report).AuxButtons);
            AssertWheelButton(report, true);

            // Press an auxiliary button while the dial center is held.
            report = parser.Parse(AuxReport(0x01, 0x0001));
            Assert.Equal(ExpectedButtons(0), Assert.IsAssignableFrom<IAuxReport>(report).AuxButtons);
            AssertWheelButton(report, true);

            // Release the auxiliary button; the dial center stays held.
            report = parser.Parse(AuxReport(0x00, 0x0001));
            Assert.Equal(ExpectedButtons(), Assert.IsAssignableFrom<IAuxReport>(report).AuxButtons);
            AssertWheelButton(report, true);

            // Release the dial center.
            report = parser.Parse(AuxReport(0x00, 0x10000));
            AssertWheelButton(report, false);
        }

        [Theory]
        [InlineData(0x01, 0x02, 1)]
        [InlineData(0x00, 0x02, 0)]
        [InlineData(0x01, 0x01, -1)]
        [InlineData(0x00, 0x01, 0)]
        public void WheelReportIsParsed(byte pressed, byte bitmap, int expectedDelta)
        {
            var parser = new VeikkA15ProReportParser();
            var report = parser.Parse([0x09, 0x42, 0x03, pressed, bitmap, 0x00, 0x00, 0x00, 0x00]);

            var wheelReport = Assert.IsAssignableFrom<IRelativeWheelReport>(report);
            Assert.Equal(new[] { expectedDelta }, wheelReport.AnalogDeltas);
        }

        [Fact]
        public void UnsupportedReportsAreIgnored()
        {
            var parser = new VeikkA15ProReportParser();

            Assert.IsType<DeviceReport>(parser.Parse([0x09, 0x81, 0x04, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00]));
            Assert.IsType<DeviceReport>(parser.Parse([0x09, 0x42, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00]));
            Assert.IsType<DeviceReport>(parser.Parse([0x09, 0x43, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00]));
        }

        private static byte[] AuxReport(byte pressed, uint bitmap) =>
        [
            0x09,
            0x42,
            0x01,
            pressed,
            (byte)(bitmap & 0xFF),
            (byte)((bitmap >> 8) & 0xFF),
            (byte)((bitmap >> 16) & 0xFF),
            0x00,
            0x00,
        ];

        private static bool[] ParseAuxButtons(VeikkA15ProReportParser parser, byte pressed, uint bitmap)
        {
            var report = parser.Parse(AuxReport(pressed, bitmap));
            return Assert.IsAssignableFrom<IAuxReport>(report).AuxButtons;
        }

        private static bool[] ExpectedButtons(params int[] pressedButtons)
        {
            var buttons = new bool[12];
            foreach (var button in pressedButtons)
                buttons[button] = true;
            return buttons;
        }

        private static void AssertWheelButton(IDeviceReport report, bool expected)
        {
            var wheelButtonReport = Assert.IsAssignableFrom<IWheelButtonReport>(report);
            var buttonStates = Assert.Single(wheelButtonReport.WheelButtons);
            Assert.Equal(new[] { expected }, buttonStates);
        }
    }
}
