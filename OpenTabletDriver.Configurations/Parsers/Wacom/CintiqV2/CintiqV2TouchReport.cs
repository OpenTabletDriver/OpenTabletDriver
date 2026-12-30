using System.Numerics;
using System.Runtime.CompilerServices;
using OpenTabletDriver.Plugin.Tablet.Touch;

namespace OpenTabletDriver.Configurations.Parsers.Wacom.CintiqV2
{
    public struct CintiqV2TouchReport : ITouchReport
    {
        public CintiqV2TouchReport(byte[] report, ref TouchPoint[]? prevTouches)
        {
            Raw = report;
            Touches = prevTouches ?? new TouchPoint[MAX_POINTS];

            var touchCount = Raw[2];

            for (var i = 0; i < 5; i++)
            {
                var offset = (i * 9) + 3;
                var touchLeft = Raw[offset]; // The number of touches to parse left, also 0x04 when the touch is released.
                var touchID = Raw[1 + offset];
                if (touchID == 0)
                    continue;
                touchID -= 1;
                if (touchID >= MAX_POINTS)
                    continue;
                if (touchLeft != 0x05) // touch was released
                    Touches[touchID] = null;
                else
                {
                    // TODO: Implement contact Width & Height
                    Touches[touchID] = new TouchPoint
                    {
                        TouchID = touchID,
                        Position = new Vector2
                        {
                            X = Unsafe.ReadUnaligned<ushort>(ref report[3 + offset]),
                            Y = Unsafe.ReadUnaligned<ushort>(ref report[5 + offset]),
                        },
                        /*
                        Size = new Size
                        {
                            Width = report[7 + offset],
                            Height = report[8 + offset],
                        },
                        */
                    };
                }
            }
            prevTouches = (TouchPoint[])Touches.Clone();
        }

        public const int MAX_POINTS = 16;
        public byte[] Raw { set; get; }
        public TouchPoint?[] Touches { set; get; }
    }
}
