using System;
using System.Numerics;
using OpenTabletDriver.Native.Linux;
using OpenTabletDriver.Native.Linux.Evdev;
using OpenTabletDriver.Native.Linux.Evdev.Structs;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Platform.Pointer;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Desktop.Interop.Input.Absolute
{
    public class EvdevVirtualTablet : IPenActionHandler, IAbsolutePointer, IPressureHandler, ITiltHandler, IRotationHandler, IEraserHandler, IHoverDistanceHandler, ISynchronousPointer, IDisposable
    {
        private const int ScreenScale = 1000; // subpixels per screen pixel
        private const int DigitizerScale = 10; // subunits per digitizer count, for filters
        private readonly int positionScale;
        private readonly (float MaxX, float MaxY, float Width, float Height)? geometry;

        private bool isEraser;

        private readonly EvdevDevice Device;

        private EventCode[] supportedEventCodes =
        [
            EventCode.BTN_TOUCH,
            EventCode.BTN_STYLUS,
            EventCode.BTN_STYLUS2,
            EventCode.BTN_STYLUS3,
            EventCode.BTN_TOOL_PEN,
            EventCode.BTN_TOOL_RUBBER,
        ];

        public EvdevVirtualTablet()
            : this("OpenTabletDriver Virtual Artist Tablet", ScreenScale, GetScreenAxes())
        {
        }

        public EvdevVirtualTablet(DigitizerSpecifications digitizer, string deviceName = "OpenTabletDriver Virtual Artist Tablet (Passthrough)")
            : this(deviceName, DigitizerScale, CalculatePassthroughAxisInfo(digitizer))
        {
            geometry = (digitizer.MaxX, digitizer.MaxY, digitizer.Width, digitizer.Height);
        }

        internal bool Matches(DigitizerSpecifications digitizer) =>
            Device.CanWrite && geometry == (digitizer.MaxX, digitizer.MaxY, digitizer.Width, digitizer.Height);

        private static (input_absinfo X, input_absinfo Y) GetScreenAxes()
        {
            var screen = DesktopInterop.VirtualScreen ?? throw new InvalidOperationException("Could not get virtual screen");
            return (new input_absinfo { maximum = (int)(screen.Width * ScreenScale), resolution = 100000 },
                    new input_absinfo { maximum = (int)(screen.Height * ScreenScale), resolution = 100000 });
        }

        internal static (input_absinfo X, input_absinfo Y) CalculatePassthroughAxisInfo(DigitizerSpecifications digitizer)
        {
            static input_absinfo Axis(float counts, float millimeters)
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(counts);
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(millimeters);
                int maximum = checked((int)Math.Round((double)counts * DigitizerScale));
                return new input_absinfo
                {
                    maximum = maximum,
                    resolution = Math.Max(1, checked((int)Math.Round(maximum / (double)millimeters)))
                };
            }

            return (Axis(digitizer.MaxX, digitizer.Width), Axis(digitizer.MaxY, digitizer.Height));
        }

        private unsafe EvdevVirtualTablet(string deviceName, int scale, (input_absinfo X, input_absinfo Y) axes)
        {
            Device = new EvdevDevice(deviceName);
            positionScale = scale;

            Device.EnableProperty(InputProperty.INPUT_PROP_DIRECT);
            Device.EnableProperty(InputProperty.INPUT_PROP_POINTER);

            Device.EnableType(EventType.EV_ABS);

            Device.EnableCustomCode(EventType.EV_ABS, EventCode.ABS_X, (IntPtr)(&axes.X));
            Device.EnableCustomCode(EventType.EV_ABS, EventCode.ABS_Y, (IntPtr)(&axes.Y));

            var pressure = new input_absinfo
            {
                maximum = MaxPressure
            };
            input_absinfo* pressurePtr = &pressure;
            Device.EnableCustomCode(EventType.EV_ABS, EventCode.ABS_PRESSURE, (IntPtr)pressurePtr);

            var xTilt = new input_absinfo
            {
                minimum = -64,
                maximum = 63,
                resolution = 57
            };
            input_absinfo* xTiltPtr = &xTilt;
            Device.EnableCustomCode(EventType.EV_ABS, EventCode.ABS_TILT_X, (IntPtr)xTiltPtr);

            var yTilt = new input_absinfo
            {
                minimum = -64,
                maximum = 63,
                resolution = 57
            };
            input_absinfo* yTiltPtr = &yTilt;
            Device.EnableCustomCode(EventType.EV_ABS, EventCode.ABS_TILT_Y, (IntPtr)yTiltPtr);

            var rotation = new input_absinfo
            {
                maximum = MaxRotation
            };
            input_absinfo* rotationPtr = &rotation;
            Device.EnableCustomCode(EventType.EV_ABS, EventCode.ABS_Z, (IntPtr)rotationPtr);

            Device.EnableTypeCodes(
                EventType.EV_KEY,
                supportedEventCodes
            );

            var result = Device.Initialize();
            switch (result)
            {
                case ERRNO.NONE:
                    Log.Debug("Evdev", $"Successfully initialized virtual pressure sensitive tablet. (code {result})");
                    break;
                default:
                    Log.WriteNotify("Evdev", $"Failed to initialize virtual pressure sensitive tablet. (error code {result})", LogLevel.Error);
                    break;
            }
        }

        private const int MaxPressure = ushort.MaxValue;
        private const int MaxRotation = ushort.MaxValue;

        private EventCode currentTool => isEraser ? EventCode.BTN_TOOL_RUBBER : EventCode.BTN_TOOL_PEN;

        public void SetPosition(Vector2 pos)
        {
            Device.Write(EventType.EV_KEY, currentTool, 1);
            Device.Write(EventType.EV_ABS, EventCode.ABS_X, (int)(pos.X * positionScale));
            Device.Write(EventType.EV_ABS, EventCode.ABS_Y, (int)(pos.Y * positionScale));
        }

        public void SetPressure(float percentage)
        {
            Device.Write(EventType.EV_KEY, EventCode.BTN_TOUCH, percentage > 0 ? 1 : 0);
            Device.Write(EventType.EV_ABS, EventCode.ABS_PRESSURE, (int)(MaxPressure * percentage));
        }

        public void SetTilt(Vector2 tilt)
        {
            Device.Write(EventType.EV_ABS, EventCode.ABS_TILT_X, (int)tilt.X);
            Device.Write(EventType.EV_ABS, EventCode.ABS_TILT_Y, (int)tilt.Y);
        }

        public void SetRotation(float percentage)
        {
            Device.Write(EventType.EV_ABS, EventCode.ABS_Z, (int)(MaxRotation * percentage));
        }

        public void SetEraser(bool isEraser)
        {
            if (this.isEraser == isEraser)
                return; // do nothing if no state change

            // unset opposite tool (in case tablet never sends us Reset/OutOfRange)
            Device.Write(EventType.EV_KEY, currentTool, 0);
            Flush();

            this.isEraser = isEraser;
        }

        public void SetHoverDistance(uint distance)
        {
            Device.Write(EventType.EV_ABS, EventCode.ABS_DISTANCE, (int)distance);
        }

        public void SetKeyState(EventCode eventCode, bool state)
        {
            Device.Write(EventType.EV_KEY, eventCode, state ? 1 : 0);
        }

        public void Reset()
        {
            // Zero out everything except position and tilt
            foreach (var eventCode in supportedEventCodes)
                Device.Write(EventType.EV_KEY, eventCode, 0);

            Device.Write(EventType.EV_ABS, EventCode.ABS_PRESSURE, 0);

            isEraser = false;
        }

        private static EventCode? GetCode(PenAction button) => button switch
        {
            PenAction.Tip => null, // tip is handled via pressure
            PenAction.Eraser => null, // eraser is handled via pressure
            PenAction.BarrelButton1 => EventCode.BTN_STYLUS2, // STYLUS2 = right click
            PenAction.BarrelButton2 => EventCode.BTN_STYLUS,
            PenAction.BarrelButton3 => EventCode.BTN_STYLUS3,
            _ => null,
        };

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private bool _isDisposed;

        protected virtual void Dispose(bool disposing)
        {
            if (_isDisposed) return;

            if (disposing)
                Device.Dispose();

            _isDisposed = true;
        }

        public void Flush()
        {
            Device.Sync();
        }

        public void Activate(PenAction action)
        {
            if (GetCode(action) is { } code)
                SetKeyState(code, true);
        }

        public void Deactivate(PenAction action)
        {
            if (GetCode(action) is { } code)
                SetKeyState(code, false);
        }
    }
}
