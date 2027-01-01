using System.Linq;
using System.Runtime.Versioning;
using OpenTabletDriver.Native.Linux.Xorg;
using Xunit;
using Xunit.Abstractions;

namespace OpenTabletDriver.Tests.NativeTests.Linux
{
    [SupportedOSPlatform("linux")]
    public class X11Tests(ITestOutputHelper testOutputHelper)
    {
        private static readonly SkipException XlibUnavailableSkipException =
            new("Unable to invoke XLib. Make sure the 'DISPLAY' environment variable is correctly configued, and that you have an X server running.");

        /// <exception cref="SkipException">If it is not possible to retrieve a valid handle</exception>
        private X11DisplayHandle GetDisplay()
        {
            try
            {
                var rv = XLib.XOpenDisplay();
                if (rv.IsInvalid) // expected when running headless
                    throw XlibUnavailableSkipException;
                return rv;
            }
            catch (SkipException) { throw; } // rethrow skips
            catch
            {
                testOutputHelper.WriteLine("Loading Xlib was not possible. You may be missing 'libX11.so'.");
                throw XlibUnavailableSkipException;
            }
        }

        /// <summary>
        /// Check that X11 display handler disposes its handle correctly.
        /// </summary>
        /// <remarks>
        /// The test is skippable to allow headless test invocations to not fail this.
        /// </remarks>
        [SkippableFact]
        public void X11DisplayHandleDisposesCorrectly()
        {
            var display = GetDisplay();
            display.Dispose();
            Assert.True(display.IsClosed);
        }

        /// <summary>
        /// Check that monitors still iterate correctly. This is only expected to work on a developer machine.
        /// </summary>
        /// <remarks>
        /// The test is skippable to allow headless test invocations to not fail this.
        /// </remarks>
        [SkippableFact]
        public void XrandrGetMonitorsHasMonitors()
        {
            using var display = GetDisplay();
            var rootWindow = XLib.XDefaultRootWindow(display);
            var monitors = XRandr.XRRGetMonitors(display, rootWindow, true);
            Assert.NotEmpty(monitors);
            testOutputHelper.WriteLine($"Your monitors: [{string.Join(", ", monitors.Select(x => x.ToString()))}]");
        }
    }
}
