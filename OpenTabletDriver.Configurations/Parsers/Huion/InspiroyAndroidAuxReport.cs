using OpenTabletDriver.Plugin.Tablet;
using OpenTabletDriver.Plugin.Tablet.Wheel;

namespace OpenTabletDriver.Configurations.Parsers.Huion;

/// <summary>
/// Some Inspiroy tablets behave differently when they believe to detect Android
/// as the host. This has been confirmed for device strings <c>HUION_T254_250616</c> (Huion Inspiroy M (H951P)) and <c>HUION_T21k_240920</c>.
/// </summary>
public struct InspiroyAndroidAuxReport(byte[] report) : IAuxReport, IRelativeWheelReport
{
    public byte[] Raw { get; set; } = report;
    public bool[] AuxButtons { get; set; } =
    [
        // group buttons
        report[4].IsBitSet(0),
        report[4].IsBitSet(1),
        report[4].IsBitSet(2),

        // top four buttons above the wheel
        report[4].IsBitSet(3),
        report[4].IsBitSet(4),
        report[4].IsBitSet(5),
        report[4].IsBitSet(6),

        // bottom four buttons below the wheel
        report[4].IsBitSet(7),
        report[5].IsBitSet(0),
        report[5].IsBitSet(1),
        report[5].IsBitSet(2),
    ];

    public int[] AnalogDeltas { get; set; } = [(sbyte)report[6]];
}
