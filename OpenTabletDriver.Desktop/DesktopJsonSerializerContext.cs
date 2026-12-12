using System.Text.Json.Serialization;
using OpenTabletDriver.Desktop.Diagnostics;
using OpenTabletDriver.Desktop.Reflection.Metadata;

namespace OpenTabletDriver.Desktop
{
    // must include fields, otherwise structs (e.g. Vector2) do not get serialized properly
    [JsonSourceGenerationOptions(WriteIndented = true, IncludeFields = true)]
    [JsonSerializable(typeof(DiagnosticInfo))]
    [JsonSerializable(typeof(Settings))]
    [JsonSerializable(typeof(PluginMetadata))]
    // ReSharper disable once ClassNeverInstantiated.Global
    public partial class DesktopJsonSerializerContext : JsonSerializerContext;
}
