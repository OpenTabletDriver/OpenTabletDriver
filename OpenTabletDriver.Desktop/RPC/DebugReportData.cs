using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Desktop.RPC
{
    public class DebugReportData
    {
        private static readonly JsonSerializerOptions DebugSerializer = new() { IncludeFields = true };

        [JsonConstructor]
        public DebugReportData()
        {
        }

        [SetsRequiredMembers]
        public DebugReportData(TabletReference tablet, object report)
        {
            this.Tablet = tablet;
            this.Data = JsonSerializer.Serialize(report, DebugSerializer);
            this.Path = report.GetType().FullName ?? throw new InvalidOperationException("Could not determine path of type");
        }

        public required TabletReference Tablet { get; init; }
        public required string Path { get; init; }
        public required string Data { get; init; } // TODO: this type is probably not ideal but it works

        public object? ToObject()
        {
            var type = AppInfo.PluginManager.PluginTypes.First(t => t.FullName == Path);
            return JsonSerializer.Deserialize(Data, type, DebugSerializer);
        }
    }
}
