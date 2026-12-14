using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using JetBrains.Annotations;
using Microsoft.Win32.SafeHandles;

namespace OpenTabletDriver.Native.Linux.Xorg
{
    [SupportedOSPlatform("linux")]
    public class X11DisplayHandle() : SafeHandleZeroOrMinusOneIsInvalid(true)
    {
        protected override bool ReleaseHandle()
        {
            _ = XLib.XCloseDisplay(handle); // return value meaning is unknown
            return true;
        }
    }

    /// <summary>
    /// Class for interfacing with libX11.so
    /// </summary>
    [SupportedOSPlatform("linux")]
    public static partial class XLib
    {
        private const string libX11 = "libX11.so.6";
        private static readonly Lock Lock = new();

        [LibraryImport(libX11, EntryPoint = "XOpenDisplay", StringMarshalling = StringMarshalling.Utf8)]
        [Pure]
        private static partial X11DisplayHandle sys_XOpenDisplay(string? display);

        /// <summary>
        /// Retrieve a handle to the specified X11 Display.
        /// </summary>
        /// <param name="display">The string of the display to open, e.g. <c>:0</c></param>
        /// <returns>A handle to the (unimplemented) Display structure.</returns>
        [Pure]
        public static X11DisplayHandle XOpenDisplay(string? display = null)
        {
            lock (Lock)
                return sys_XOpenDisplay(display);
        }

        /// <summary>
        /// Close the provided <paramref name="display"/> opened by <see cref="XOpenDisplay"/>.
        /// </summary>
        /// <param name="display">The active X11 Display handle retrieved from <see cref="XOpenDisplay"/>.</param>
        // TODO: figure out what the return value means, docs are unclear
        [LibraryImport(libX11, EntryPoint = "XCloseDisplay")]
        internal static partial int XCloseDisplay(nint display);

        /// <summary>
        /// Retrieve the root window for the provided <paramref name="display"/> opened by <see cref="XOpenDisplay"/>.
        /// </summary>
        /// <param name="display">The active X11 Display handle retrieved from <see cref="XOpenDisplay"/>.</param>
        /// <returns>A pointer to the default root window of the display. The returned pointer becomes invalid if the <paramref name="display"/> is closed by <see cref="XCloseDisplay"/> at any point.</returns>
        [LibraryImport(libX11, EntryPoint = "XDefaultRootWindow")]
        [Pure]
        public static partial nint XDefaultRootWindow(X11DisplayHandle display);

        /// <summary>
        /// Get the width of the <paramref name="screen_number"/> from the provided <paramref name="display"/>.
        /// </summary>
        /// <param name="display">The active X11 Display handle retrieved from <see cref="XOpenDisplay"/>.</param>
        /// <param name="screen_number">The screen number on the host server.</param>
        /// <returns>The width of the screen for the provided display. On modern setups, this is the width of the virtual screen.</returns>
        /// <remarks><paramref name="screen_number"/> predates XrandR, and you almost always want <paramref name="screen_number"/> to be <c>0</c>. Use <see cref="XRandr.XRRGetMonitors"/> to get monitors via XrandR.</remarks>
        [LibraryImport(libX11, EntryPoint = "XDisplayWidth")]
        [Pure]
        public static partial int XDisplayWidth(X11DisplayHandle display, int screen_number = 0);

        /// <summary>
        /// Get the height of the <paramref name="screen_number"/> from the provided <paramref name="display"/>.
        /// </summary>
        /// <param name="display">The active X11 Display retrieved from <see cref="XOpenDisplay"/>.</param>
        /// <param name="screen_number">The screen number on the host server.</param>
        /// <returns>The height of the screen for the provided display. On modern setups, this is the height of the virtual screen.</returns>
        /// <remarks><paramref name="screen_number"/> predates XrandR, and you almost always want <paramref name="screen_number"/> to be <c>0</c>. Use <see cref="XRandr.XRRGetMonitors"/> to get monitors via XrandR.</remarks>
        [LibraryImport(libX11, EntryPoint = "XDisplayHeight")]
        [Pure]
        public static partial int XDisplayHeight(X11DisplayHandle display, int screen_number = 0);
    }
}
