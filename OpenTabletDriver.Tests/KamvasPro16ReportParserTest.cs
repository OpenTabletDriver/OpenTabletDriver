using System.Linq;
using System.Numerics;
using OpenTabletDriver.Configurations.Parsers.Huion;
using OpenTabletDriver.Plugin.Tablet;
using Xunit;

namespace OpenTabletDriver.Tests
{
    public class KamvasPro16ReportParserTest
    {
        private static byte[] GenerateStripReport(byte stripPosition, byte auxButtonByte = 0x00)
        {
            // 12-byte auxiliary report: [1]=0xF0 (strip), [4]=aux buttons, [5]=strip position
            return new byte[12]
            {
                0x08, 0xF0, 0x01, 0x01, auxButtonByte, stripPosition, 0x00, 0x00, 0x00, 0x00, 0x15, 0xEF
            };
        }

        [Theory]
        // Touch bar position -> absolute wheel position (1-7 -> 0-6), 0 = released -> null
        [InlineData(0x00, null)]
        [InlineData(0x01, 0u)]
        [InlineData(0x04, 3u)]
        [InlineData(0x07, 6u)]
        public void StripPosition_Is_Mapped_To_Absolute_Wheel_Position(byte stripPosition, uint? expected)
        {
            var report = (IAbsoluteAnalogReport)new KamvasPro16ReportParser().Parse(GenerateStripReport(stripPosition));

            Assert.NotNull(report.AnalogPositions);
            Assert.Single(report.AnalogPositions);
            Assert.Equal(expected, report.AnalogPositions[0]);
        }

        [Fact]
        public void Released_Reports_Null_Position()
        {
            var report = (IAbsoluteAnalogReport)new KamvasPro16ReportParser().Parse(GenerateStripReport(0x00));

            Assert.Null(report.AnalogPositions[0]);
        }

        [Fact]
        public void UserCapture_Parses_To_Position_6_With_No_Aux_Buttons()
        {
            // Raw capture while touching the bottom of the strip (position 7 -> segment index 6).
            // No aux buttons were held during this capture, so none should be set. The strip position (byte 5)
            // must not leak into the aux buttons (byte 4), which share the same report.
            var report = new KamvasPro16ReportParser().Parse(
                new byte[] { 0x08, 0xF0, 0x01, 0x01, 0x00, 0x07, 0x00, 0x00, 0x00, 0x00, 0x15, 0xEF });

            var strip = Assert.IsAssignableFrom<IAbsoluteAnalogReport>(report);
            Assert.Equal(6u, strip.AnalogPositions[0]);

            var aux = Assert.IsAssignableFrom<IAuxReport>(report);
            Assert.DoesNotContain(true, aux.AuxButtons);
        }

        [Fact]
        public void AuxButtons_Are_Read_From_Byte4()
        {
            var report = (IAuxReport)new KamvasPro16ReportParser().Parse(GenerateStripReport(0x07, auxButtonByte: 0x3F));

            // Bits 0-5 (the six physical buttons) set, bits 6-7 clear
            var expected = new[] { true, true, true, true, true, true, false, false };
            Assert.Equal(expected, report.AuxButtons);
        }

        [Fact]
        public void RelativeWheel_Report_Is_Still_Dispatched()
        {
            var report = new KamvasPro16ReportParser().Parse(
                new byte[] { 0x08, 0xF1, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 });

            var wheel = Assert.IsAssignableFrom<IRelativeAnalogReport>(report);
            Assert.Equal(new[] { 1, 0 }, wheel.AnalogDeltas);
        }

        [Fact]
        public void AuxButtonReport_Is_Still_Dispatched()
        {
            // data[1] bits 5+6 set -> auxiliary button report (not the strip path)
            var report = new KamvasPro16ReportParser().Parse(
                new byte[] { 0x08, 0x60, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 });

            Assert.IsNotAssignableFrom<IAbsoluteAnalogReport>(report);

            var aux = Assert.IsAssignableFrom<IAuxReport>(report);
            Assert.True(aux.AuxButtons[0]);
            Assert.DoesNotContain(true, aux.AuxButtons.Skip(1));
        }

        [Fact]
        public void Pen_Report_Is_Still_Dispatched()
        {
            // [1]=status and pen buttons (bit 1 = first button), [2..3]=X, [4..5]=Y (little endian)
            var report = new KamvasPro16ReportParser().Parse(
                new byte[] { 0x08, 0x03, 0x34, 0x12, 0x78, 0x56, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 });

            var pen = Assert.IsAssignableFrom<ITabletReport>(report);
            Assert.Equal(new Vector2(0x1234, 0x5678), pen.Position);
            Assert.Equal(new[] { true, false, false }, pen.PenButtons);
        }
    }
}
