using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.Versioning;
using OpenTabletDriver.Native.Linux.Xorg;
using OpenTabletDriver.Plugin.Platform.Display;

namespace OpenTabletDriver.Desktop.Interop.Display
{
    using static XLib;
    using static XRandr;

    [SupportedOSPlatform("linux")]
    public class XScreen : IVirtualScreen, IDisposable
    {
        public XScreen()
        {
            Display = XOpenDisplay();
            RootWindow = XDefaultRootWindow(Display);

            var monitors = XRRGetMonitors(Display, RootWindow, true);
            var primary = monitors.FirstOrDefault(d => d.Primary != 0);

            var displays = new List<IDisplay>();
            displays.Add(this);
            foreach (var monitor in monitors)
            {
                var display = new Interop.Display.Display(
                    monitor.Width,
                    monitor.Height,
                    new Vector2(monitor.X - primary.X, monitor.Y - primary.Y),
                    monitors.IndexOf(monitor) + 1);
                displays.Add(display);
            }

            Displays = displays;
            Position = new Vector2(primary.X, primary.Y);
        }

        private X11DisplayHandle Display;
        private IntPtr RootWindow;

        public float Width => XDisplayWidth(Display);

        public float Height => XDisplayHeight(Display);

        public Vector2 Position { private set; get; } = new Vector2(0, 0);

        public IEnumerable<IDisplay> Displays { private set; get; }

        public int Index => 0;

        public override string ToString()
        {
            return $"X Screen {Index} ({Width}x{Height}@{Position})";
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private bool _isDisposed;

        protected virtual void Dispose(bool disposing)
        {
            if (_isDisposed) return;

            RootWindow = IntPtr.Zero;
            if (!Display.IsClosed)
            {
                Display.Dispose();
            }
            _isDisposed = true;
        }

        ~XScreen() => Dispose(false);
    }
}
