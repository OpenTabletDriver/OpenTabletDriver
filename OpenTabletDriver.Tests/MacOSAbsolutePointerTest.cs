using System.Numerics;
using OpenTabletDriver.Desktop.Interop.Input.Absolute;
using OpenTabletDriver.Native.OSX;
using OpenTabletDriver.Native.OSX.Generic;
using Xunit;

namespace OpenTabletDriver.Tests
{
    public class MacOSAbsolutePointerTest
    {
        // A second display to the right of the primary one, with a lower bottom edge
        private static readonly CGRect[] displays =
        [
            new CGRect(new CGPoint(0, 0), new CGSize(1920, 1080)),
            new CGRect(new CGPoint(1920, 422), new CGSize(1512, 982))
        ];

        [Theory]
        // On a display
        [InlineData(0, 0, 0, 0)]
        [InlineData(960.25f, 540.5f, 960.25f, 540.5f)]
        [InlineData(2676, 913, 2676, 913)]
        [InlineData(1920, 500, 1920, 500)]
        // On the right and bottom edges, which are not part of the display
        [InlineData(960, 1080, 960, 1079)]
        [InlineData(2676, 1404, 2676, 1403)]
        [InlineData(3432, 1404, 3431, 1403)]
        // Outside of the displays, but within the area that contains both
        [InlineData(960, 1404, 960, 1079)]
        [InlineData(2676, 0, 2676, 422)]
        // Outside of all displays
        [InlineData(-10, -10, 0, 0)]
        [InlineData(5000, 5000, 3431, 1403)]
        public void TestClampToNearestDisplay(float x, float y, float expectedX, float expectedY)
        {
            Assert.Equal(
                new Vector2(expectedX, expectedY),
                MacOSAbsolutePointer.ClampToNearestDisplay(new Vector2(x, y), displays)
            );
        }

        [Fact]
        public void TestClampToNearestDisplayWithoutDisplays()
        {
            Assert.Equal(new Vector2(5000, 5000), MacOSAbsolutePointer.ClampToNearestDisplay(new Vector2(5000, 5000), []));
        }
    }
}
