using System;
using System.Diagnostics.Contracts;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace OpenTabletDriver.Native.Linux.Xorg
{
    using Window = IntPtr;

    public class XRRMonitorInfoSafeHandle() : SafeHandleZeroOrMinusOneIsInvalid(true)
    {
        protected override bool ReleaseHandle()
        {
            XRandr._XRRFreeMonitors(handle);
            return true;
        }
    }

    public static unsafe partial class XRandr
    {
        private const string libXRandr = "libXrandr.so.2";

        [LibraryImport(libXRandr, EntryPoint = "XRRGetMonitors")]
        private static partial XRRMonitorInfoSafeHandle _XRRGetMonitors(X11DisplayHandle dpy, Window window, [MarshalAs(UnmanagedType.I1)] bool get_active, out int nmonitors);

        /// <summary>
        /// Retrieve the monitor info for the connected display and window handle.
        /// </summary>
        /// <param name="dpy">The display handle from <see cref="XLib.XOpenDisplay"/>.</param>
        /// <param name="window">The Root Window pointer from <see cref="XLib.XDefaultRootWindow"/>.</param>
        /// <param name="get_active">TODO: it is assumed that <c>true</c> skips disabled monitors.</param>
        /// <returns>An array containing the monitor info for the provided X11 display and window handle.</returns>
        [Pure]
        public static XRRMonitorInfo[] XRRGetMonitors(X11DisplayHandle dpy, Window window, bool get_active)
        {
            using var xRandrMonitorsHandle = _XRRGetMonitors(dpy, window, get_active, out var count);
            if (xRandrMonitorsHandle.IsInvalid)
                throw new InvalidOperationException($"Unable to get a valid pointer from {nameof(_XRRGetMonitors)}.");

            var xRandrMonitors = (XRRMonitorInfoNative*)xRandrMonitorsHandle.DangerousGetHandle();
            var monitors = new XRRMonitorInfo[count];

            for (int i = 0; i < count; i++)
                monitors[i] = xRandrMonitors[i];

            return monitors;
        }

        [LibraryImport(libXRandr, EntryPoint = "XRRFreeMonitors")]
        internal static partial void _XRRFreeMonitors(nint monitorInfoPtr);
    }
}
