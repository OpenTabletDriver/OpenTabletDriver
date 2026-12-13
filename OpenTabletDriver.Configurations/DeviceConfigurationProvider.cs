using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenTabletDriver.Plugin.Components;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations
{
    // ReSharper disable once ClassNeverInstantiated.Global
    [JsonSourceGenerationOptions(WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonSerializable(typeof(TabletConfiguration))]
    public partial class DeviceConfigurationSourceGenerationContext : JsonSerializerContext;

    public class DeviceConfigurationProvider : IDeviceConfigurationProvider
    {
        public DeviceConfigurationProvider()
        {
            var asm = typeof(DeviceConfigurationProvider).Assembly;

            TabletConfigurations = asm.GetManifestResourceNames()
                .Where(path => path.Contains(".json"))
                .Select(path => Deserialize(asm.GetManifestResourceStream(path)!)) // null check suppressed as GetManifestResourceNames only returns resources visible to the caller
                .ToArray();
        }

        public IEnumerable<TabletConfiguration> TabletConfigurations { get; }

        private static TabletConfiguration Deserialize(Stream stream)
        {
            return JsonSerializer.Deserialize(stream,
                DeviceConfigurationSourceGenerationContext.Default.TabletConfiguration) ?? throw new InvalidOperationException("Unable to deserialize tablet configuration from stream");
        }
    }
}
