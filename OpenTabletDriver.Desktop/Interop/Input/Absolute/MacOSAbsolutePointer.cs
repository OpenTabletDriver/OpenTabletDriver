using System;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using OpenTabletDriver.Native.OSX;
using OpenTabletDriver.Native.OSX.Generic;
using OpenTabletDriver.Native.OSX.Input;
using OpenTabletDriver.Plugin.Platform.Pointer;

namespace OpenTabletDriver.Desktop.Interop.Input.Absolute
{
    using static OSX;

    public class MacOSAbsolutePointer : MacOSVirtualMouse, IAbsolutePointer
    {
        private const int MaxDisplays = 16;
        private const int DisplayBoundsExpireDurationInMs = 1000;

        private readonly Stopwatch _displayBoundsAge = new Stopwatch();
        private CGRect[] _displayBounds = [];
        private Vector2 _offset;
        private Vector2? _lastPos;
        private Vector2? _delta;

        public MacOSAbsolutePointer()
        {
            var virtualScreen = DesktopInterop.VirtualScreen
                                ?? throw new InvalidOperationException("Could not get virtual screen");
            var primary = virtualScreen.Displays.First();
            _offset = primary.Position;
        }

        public void SetPosition(Vector2 pos)
        {
            var newPos = ClampToNearestDisplay(pos - _offset, GetDisplayBounds());
            _delta = newPos - _lastPos;
            _lastPos = newPos;

            QueuePendingPosition(newPos.X, newPos.Y);
        }

        /// <summary>
        /// Moves a position to the closest one that is on a display.
        /// </summary>
        /// <remarks>
        /// The right and bottom edges of a display are not part of it. macOS shows the cursor on the display anyway if it
        /// is moved there or further, but does not reveal a hidden Dock.
        /// </remarks>
        /// <param name="pos">The position, in the same coordinates as <paramref name="displays"/>.</param>
        /// <param name="displays">The bounds of all displays. If there are none, the position is not changed.</param>
        public static Vector2 ClampToNearestDisplay(Vector2 pos, ReadOnlySpan<CGRect> displays)
        {
            var nearest = pos;
            var nearestDistance = float.PositiveInfinity;

            foreach (var display in displays)
            {
                var min = new Vector2((float)display.origin.x, (float)display.origin.y);
                var max = min + new Vector2((float)display.size.width - 1, (float)display.size.height - 1);
                var clamped = Vector2.Clamp(pos, min, max);
                var distance = Vector2.DistanceSquared(pos, clamped);

                if (distance < nearestDistance)
                {
                    nearest = clamped;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        // Not taken from the virtual screen, which does not notice displays that are connected or rearranged later.
        // Looking them up can take a few milliseconds, so this is not done for each report.
        private CGRect[] GetDisplayBounds()
        {
            if (_displayBoundsAge.IsRunning && _displayBoundsAge.ElapsedMilliseconds < DisplayBoundsExpireDurationInMs)
                return _displayBounds;

            var displayIds = new uint[MaxDisplays];
            if (CGGetActiveDisplayList(MaxDisplays, displayIds, out var count) == 0)
                _displayBounds = displayIds.Take((int)count).Select(CGDisplayBounds).ToArray();

            _displayBoundsAge.Restart();
            return _displayBounds;
        }

        protected override void SetPendingPosition(IntPtr mouseEvent, float x, float y)
        {
            CGEventSetLocation(mouseEvent, new CGPoint(x, y));
            if (_delta is not null)
            {
                CGEventSetDoubleValueField(mouseEvent, CGEventField.mouseEventDeltaX, _delta.Value.X);
                CGEventSetDoubleValueField(mouseEvent, CGEventField.mouseEventDeltaY, _delta.Value.Y);
            }
        }

        protected override void QueuePendingPositionFromSystem()
        {
            var eventRef = CGEventCreate(IntPtr.Zero);
            var pos = CGEventGetLocation(eventRef);
            CFRelease(eventRef);
            QueuePendingPosition((float)pos.x, (float)pos.y);
        }

        protected override void ResetPendingPosition(IntPtr mouseEvent)
        {
            _lastPos = null;
            _delta = null;
        }
    }
}
