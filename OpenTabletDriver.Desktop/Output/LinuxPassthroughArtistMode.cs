using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using OpenTabletDriver.Desktop.Interop;
using OpenTabletDriver.Desktop.Interop.Input.Absolute;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Attributes;
using OpenTabletDriver.Plugin.Output;
using OpenTabletDriver.Plugin.Platform.Pointer;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Desktop.Output
{
    [PluginName("Artist Mode (Passthrough)"), SupportedPlatform(PluginPlatform.Linux)]
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class LinuxPassthroughArtistMode : OutputMode
    {
        private Vector2 maximum;

        public IAbsolutePointer? Pointer { get; set; }
        public bool AreaClipping { get; set; } = true;
        public bool AreaLimiting { get; set; }

        public Area? Input
        {
            get;
            set
            {
                field = value;
                TransformationMatrix = CreateTransformationMatrix();
            }
        }

        public override TabletReference? Tablet
        {
            get => base.Tablet;
            set
            {
                base.Tablet = value;
                if (value == null)
                {
                    (Pointer as EvdevVirtualTablet)?.Dispose();
                    Pointer = null;
                }
                else if (Pointer is null or EvdevVirtualTablet)
                {
                    Pointer = DesktopInterop.GetOrCreatePassthroughVirtualTablet(value.Properties.Specifications.Digitizer, Pointer as EvdevVirtualTablet);
                }
            }
        }

        // Keep the uinput device (and its KWin association) when only the pipeline is replaced.
        public void TakeVirtualTabletFrom(LinuxPassthroughArtistMode previous)
        {
            if (previous.Pointer is EvdevVirtualTablet device)
            {
                previous.Pointer = null;
                device.Reset();
                device.Flush();
                Pointer = device;
            }
        }

        protected override Matrix3x2 CreateTransformationMatrix()
        {
            if (Tablet?.Properties.Specifications.Digitizer is not { } digitizer)
                return Matrix3x2.Identity;

            var size = new Vector2(digitizer.Width, digitizer.Height);
            maximum = new Vector2(digitizer.MaxX, digitizer.MaxY);
            if (Input is not { Width: > 0, Height: > 0 } area)
                return Matrix3x2.Identity;

            var areaSize = new Vector2(area.Width, area.Height);
            if (areaSize == size && area.Position == size / 2 && area.Rotation == 0)
                return Matrix3x2.Identity;

            // Transform in physical mm so rotation also works for digitizers with different X/Y resolutions.
            return Matrix3x2.CreateScale(size / maximum)
                * Matrix3x2.CreateTranslation(-area.Position)
                * Matrix3x2.CreateRotation(-area.Rotation * (MathF.PI / 180))
                * Matrix3x2.CreateScale(maximum / areaSize)
                * Matrix3x2.CreateTranslation(maximum / 2);
        }

        protected override IAbsolutePositionReport? Transform(IAbsolutePositionReport report)
        {
            var position = Vector2.Transform(report.Position, TransformationMatrix);
            var clipped = Vector2.Clamp(position, Vector2.Zero, maximum);
            if (AreaLimiting && position != clipped)
                return null;

            report.Position = AreaClipping ? clipped : position;
            return report;
        }

        protected override void OnOutput(IDeviceReport report)
        {
            var pointer = Pointer;
            var pen = Tablet?.Properties.Specifications.Pen;
            if (report is IProximityReport proximity && pointer is IHoverDistanceHandler hoverHandler)
                hoverHandler.SetHoverDistance(proximity.HoverDistance);
            if (report is IEraserReport eraser && pointer is IEraserHandler eraserHandler)
                eraserHandler.SetEraser(eraser.Eraser);
            if (!DisableTilt && report is ITiltReport tilt && pointer is ITiltHandler tiltHandler)
                tiltHandler.SetTilt(tilt.Tilt);
            if (!DisableRotation && report is IRotationReport rotation && pointer is IRotationHandler rotationHandler &&
                pen is { MinRotation: int min, MaxRotation: uint max } && max > min)
                rotationHandler.SetRotation((rotation.Rotation - (float)min) / (max - (float)min));
            if (!DisablePressure && report is ITabletReport tabletReport && pointer is IPressureHandler pressureHandler && pen is { MaxPressure: > 0 })
                pressureHandler.SetPressure(tabletReport.Pressure / (float)pen.MaxPressure);

            // Tool state must be set before position announces proximity to libinput.
            if (report is IAbsolutePositionReport absolute)
                pointer?.SetPosition(absolute.Position);
            if (pointer is ISynchronousPointer synchronous)
            {
                if (report is OutOfRangeReport)
                    synchronous.Reset();
                synchronous.Flush();
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                (Pointer as EvdevVirtualTablet)?.Dispose();
                Pointer = null;
            }
        }
    }
}
