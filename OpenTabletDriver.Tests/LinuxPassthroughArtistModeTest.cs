using System;
using System.Collections.Generic;
using System.Numerics;
using OpenTabletDriver.Desktop.Interop.Input.Absolute;
using OpenTabletDriver.Desktop.Output;
using OpenTabletDriver.Desktop.Reflection;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Platform.Pointer;
using OpenTabletDriver.Plugin.Tablet;
using Xunit;

namespace OpenTabletDriver.Tests
{
    public sealed class LinuxPassthroughArtistModeTest
    {
        private static DigitizerSpecifications Artist16Gen3Digitizer => new()
        {
            Width = 340.995f,
            Height = 191.795f,
            MaxX = 68199f,
            MaxY = 38359f,
        };

        private static TabletReference CreateTabletReference(DigitizerSpecifications? digitizer = null)
        {
            var spec = new TabletSpecifications
            {
                Digitizer = digitizer ?? Artist16Gen3Digitizer,
                Pen = new PenSpecifications
                {
                    MaxPressure = 16383,
                    MinRotation = -180,
                    MaxRotation = 180,
                    ButtonCount = 2,
                },
            };

            var config = new TabletConfiguration
            {
                Name = "XP-Pen Artist 16 (3rd Gen)",
                Specifications = spec,
                DigitizerIdentifiers = [],
            };

            return new TabletReference(config, []);
        }

        [Fact]
        public void FullTabletInput_MapsOneToOne_WithoutVirtualScreen()
        {
            var digitizer = Artist16Gen3Digitizer;
            var pointer = new FakeVirtualTabletPointer();
            using var mode = new LinuxPassthroughArtistMode
            {
                Pointer = pointer,
                Tablet = CreateTabletReference(digitizer),
                Input = new Area(digitizer.Width, digitizer.Height, new Vector2(digitizer.Width / 2f, digitizer.Height / 2f), 0f),
            };

            Assert.Equal(Matrix3x2.Identity, mode.TransformationMatrix);

            var testPoints = new[]
            {
                Vector2.Zero,
                new Vector2(digitizer.MaxX / 2f, digitizer.MaxY / 2f),
                new Vector2(digitizer.MaxX, digitizer.MaxY),
            };

            foreach (var expected in testPoints)
            {
                mode.Read(new FakePenReport { Position = expected });
                Assert.True(pointer.LastPosition.HasValue);
                Assert.Equal(expected.X, pointer.LastPosition.Value.X, precision: 3);
                Assert.Equal(expected.Y, pointer.LastPosition.Value.Y, precision: 3);
            }
        }

        [Fact]
        public void NullInput_MapsOneToOne()
        {
            var digitizer = Artist16Gen3Digitizer;
            var pointer = new FakeVirtualTabletPointer();
            using var mode = new LinuxPassthroughArtistMode
            {
                Pointer = pointer,
                Tablet = CreateTabletReference(digitizer),
                Input = null,
            };

            Assert.Equal(Matrix3x2.Identity, mode.TransformationMatrix);

            var point = new Vector2(12345f, 23456f);
            mode.Read(new FakePenReport { Position = point });

            Assert.Equal(point, pointer.LastPosition);
        }

        [Fact]
        public void CroppedArea_MapsToFullDigitizerRange_WithClippingAndLimiting()
        {
            var digitizer = Artist16Gen3Digitizer;
            var pointer = new FakeVirtualTabletPointer();

            // Center half of the tablet in millimeters
            var croppedInput = new Area(
                digitizer.Width / 2f,
                digitizer.Height / 2f,
                new Vector2(digitizer.Width / 2f, digitizer.Height / 2f),
                0f
            );

            using var mode = new LinuxPassthroughArtistMode
            {
                Pointer = pointer,
                Tablet = CreateTabletReference(digitizer),
                Input = croppedInput,
                AreaClipping = true,
                AreaLimiting = false,
            };

            // Top-left of cropped area -> (0, 0)
            mode.Read(new FakePenReport { Position = new Vector2(digitizer.MaxX * 0.25f, digitizer.MaxY * 0.25f) });
            Assert.NotNull(pointer.LastPosition);
            Assert.Equal(0f, pointer.LastPosition.Value.X, precision: 2);
            Assert.Equal(0f, pointer.LastPosition.Value.Y, precision: 2);

            // Bottom-right of cropped area -> (MaxX, MaxY)
            mode.Read(new FakePenReport { Position = new Vector2(digitizer.MaxX * 0.75f, digitizer.MaxY * 0.75f) });
            Assert.Equal(digitizer.MaxX, pointer.LastPosition.Value.X, precision: 1);
            Assert.Equal(digitizer.MaxY, pointer.LastPosition.Value.Y, precision: 1);

            // Outside area with AreaClipping = true clamps to [0, Max]
            mode.Read(new FakePenReport { Position = Vector2.Zero });
            Assert.Equal(Vector2.Zero, pointer.LastPosition.Value);

            mode.Read(new FakePenReport { Position = new Vector2(digitizer.MaxX, digitizer.MaxY) });
            Assert.Equal(new Vector2(digitizer.MaxX, digitizer.MaxY), pointer.LastPosition.Value);

            // Outside area with AreaClipping = false passes unclamped coordinates
            mode.AreaClipping = false;
            mode.Read(new FakePenReport { Position = Vector2.Zero });
            Assert.True(pointer.LastPosition.Value.X < 0f);
            Assert.True(pointer.LastPosition.Value.Y < 0f);

            // Outside area with AreaLimiting = true drops the report
            pointer.ResetLog();
            mode.AreaLimiting = true;
            mode.Read(new FakePenReport { Position = Vector2.Zero });
            Assert.Null(pointer.LastPosition);
            Assert.Empty(pointer.CallOrder);
        }

        [Fact]
        public void RotatedArea_180Degrees_InvertsCornersAccurately()
        {
            var digitizer = Artist16Gen3Digitizer;
            var pointer = new FakeVirtualTabletPointer();

            using var mode = new LinuxPassthroughArtistMode
            {
                Pointer = pointer,
                Tablet = CreateTabletReference(digitizer),
                Input = new Area(digitizer.Width, digitizer.Height, new Vector2(digitizer.Width / 2f, digitizer.Height / 2f), 180f),
            };

            mode.Read(new FakePenReport { Position = Vector2.Zero });
            Assert.NotNull(pointer.LastPosition);
            Assert.Equal(digitizer.MaxX, pointer.LastPosition.Value.X, precision: 1);
            Assert.Equal(digitizer.MaxY, pointer.LastPosition.Value.Y, precision: 1);

            mode.Read(new FakePenReport { Position = new Vector2(digitizer.MaxX, digitizer.MaxY) });
            Assert.Equal(0f, pointer.LastPosition.Value.X, precision: 1);
            Assert.Equal(0f, pointer.LastPosition.Value.Y, precision: 1);
        }

        [Fact]
        public void CalculatePassthroughAxisInfo_ProducesAccuratePhysicalDimensions()
        {
            var digitizer = Artist16Gen3Digitizer;
            var (x, y) = EvdevVirtualTablet.CalculatePassthroughAxisInfo(digitizer);

            Assert.Equal(0, x.minimum);
            Assert.Equal(681990, x.maximum);
            Assert.Equal(2000, x.resolution);

            Assert.Equal(0, y.minimum);
            Assert.Equal(383590, y.maximum);
            Assert.Equal(2000, y.resolution);

            double physicalWidthMm = x.maximum / (double)x.resolution;
            double physicalHeightMm = y.maximum / (double)y.resolution;
            Assert.Equal(340.995, physicalWidthMm, precision: 3);
            Assert.Equal(191.795, physicalHeightMm, precision: 3);
        }

        [Theory]
        [InlineData(0f, 100f, 1000f, 1000f)]
        [InlineData(100f, 0f, 1000f, 1000f)]
        [InlineData(100f, 100f, 0f, 1000f)]
        [InlineData(100f, 100f, 1000f, -1f)]
        public void CalculatePassthroughAxisInfo_RejectsNonPositiveSpecifications(float width, float height, float maxX, float maxY)
        {
            var invalid = new DigitizerSpecifications
            {
                Width = width,
                Height = height,
                MaxX = maxX,
                MaxY = maxY,
            };

            Assert.Throws<ArgumentOutOfRangeException>(() => EvdevVirtualTablet.CalculatePassthroughAxisInfo(invalid));
        }

        [Fact]
        public void OnOutput_ForwardsPenPropertiesInOrder_AndResetsOnOutOfRange()
        {
            var pointer = new FakeVirtualTabletPointer();
            using var mode = new LinuxPassthroughArtistMode
            {
                Pointer = pointer,
                Tablet = CreateTabletReference(),
            };

            var report = new FakePenReport
            {
                Position = new Vector2(1000f, 2000f),
                Pressure = 8192,
                Tilt = new Vector2(15f, -25f),
                Eraser = true,
                HoverDistance = 12,
                Rotation = 0,
            };

            mode.Read(report);

            Assert.Equal(12u, pointer.LastHoverDistance);
            Assert.True(pointer.LastEraser);
            Assert.Equal(new Vector2(15f, -25f), pointer.LastTilt);
            Assert.Equal(0.5f, pointer.LastRotation!.Value, precision: 3);
            Assert.Equal(8192f / 16383f, pointer.LastPressure!.Value, precision: 4);
            Assert.Equal(new Vector2(1000f, 2000f), pointer.LastPosition);

            // Position must be emitted after tool/pressure/tilt state and before Flush
            Assert.Equal(
                ["Hover", "Eraser", "Tilt", "Rotation", "Pressure", "Position", "Flush"],
                pointer.CallOrder
            );

            // Disabling pressure/tilt/rotation suppresses those callbacks
            pointer.ResetLog();
            mode.DisablePressure = true;
            mode.DisableTilt = true;
            mode.DisableRotation = true;
            mode.Read(report);

            Assert.Equal(["Hover", "Eraser", "Position", "Flush"], pointer.CallOrder);

            // OutOfRangeReport triggers Reset before Flush
            pointer.ResetLog();
            mode.Read(new OutOfRangeReport([0xC0]));

            Assert.Equal(["Reset", "Flush"], pointer.CallOrder);
        }

        [Fact]
        public void PluginManager_InjectWithOverrides_PrefersOverrideWithoutInvokingFallback()
        {
            var baseManager = new TestPluginManager();
            bool fallbackInvoked = false;
            var overridePointer = new FakeVirtualTabletPointer();

            baseManager.AddService<IPressureHandler>(() =>
            {
                fallbackInvoked = true;
                return new FakeVirtualTabletPointer();
            });

            var overrides = new ServiceManager();
            overrides.AddService<IPressureHandler>(() => overridePointer);

            var binding = baseManager.ConstructObject<OpenTabletDriver.Desktop.Binding.LinuxArtistMode.LinuxArtistModeButtonBinding>(
                typeof(OpenTabletDriver.Desktop.Binding.LinuxArtistMode.LinuxArtistModeButtonBinding).FullName!,
                null,
                overrides
            );

            if (OperatingSystem.IsLinux())
            {
                Assert.NotNull(binding);
                Assert.Same(overridePointer, binding.PressureHandler);
                Assert.False(fallbackInvoked);
            }
        }

        private struct FakePenReport : ITabletReport, ITiltReport, IEraserReport, IProximityReport, IRotationReport
        {
            public byte[] Raw { get; set; }
            public Vector2 Position { get; set; }
            public uint Pressure { get; set; }
            public bool[] PenButtons { get; set; }
            public Vector2 Tilt { get; set; }
            public bool Eraser { get; set; }
            public uint HoverDistance { get; set; }
            public bool NearProximity { get; set; }
            public int Rotation { get; set; }
        }

        private sealed class FakeVirtualTabletPointer :
            IAbsolutePointer,
            IPressureHandler,
            ITiltHandler,
            IRotationHandler,
            IEraserHandler,
            IHoverDistanceHandler,
            ISynchronousPointer
        {
            public List<string> CallOrder { get; } = [];
            public Vector2? LastPosition { get; private set; }
            public float? LastPressure { get; private set; }
            public Vector2? LastTilt { get; private set; }
            public float? LastRotation { get; private set; }
            public bool? LastEraser { get; private set; }
            public uint? LastHoverDistance { get; private set; }

            public void ResetLog()
            {
                CallOrder.Clear();
                LastPosition = null;
                LastPressure = null;
                LastTilt = null;
                LastRotation = null;
                LastEraser = null;
                LastHoverDistance = null;
            }

            public void SetPosition(Vector2 pos)
            {
                CallOrder.Add("Position");
                LastPosition = pos;
            }

            public void SetPressure(float percentage)
            {
                CallOrder.Add("Pressure");
                LastPressure = percentage;
            }

            public void SetTilt(Vector2 tilt)
            {
                CallOrder.Add("Tilt");
                LastTilt = tilt;
            }

            public void SetRotation(float percentage)
            {
                CallOrder.Add("Rotation");
                LastRotation = percentage;
            }

            public void SetEraser(bool isEraser)
            {
                CallOrder.Add("Eraser");
                LastEraser = isEraser;
            }

            public void SetHoverDistance(uint distance)
            {
                CallOrder.Add("Hover");
                LastHoverDistance = distance;
            }

            public void Reset() => CallOrder.Add("Reset");

            public void Flush() => CallOrder.Add("Flush");
        }
    }
}
