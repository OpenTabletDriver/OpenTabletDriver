using System.Numerics;
using System.Runtime.Versioning;
using OpenTabletDriver.Plugin.Platform.Display;
using WaylandNET.Client.Protocol;

namespace OpenTabletDriver.Desktop.Interop.Display
{
    [SupportedOSPlatform("linux")]
    public class WaylandOutput : IDisplay
    {
        internal WlOutput? WlOutput { set; get; }
        internal ZxdgOutputV1? XdgOutput { set; get; }

        public required int Index { set; get; }
        public float Width { set; get; }
        public float Height { set; get; }
        public Vector2 Position { set; get; }
        public string? Name { set; get; }
        public string? Description { set; get; }

        public override string ToString() => $"{Name} {Description} ({Width}x{Height}@{Position})";
    }
}
