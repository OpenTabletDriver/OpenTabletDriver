using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenTabletDriver.Plugin.Attributes;
using OpenTabletDriver.Plugin.Devices;
using OpenTabletDriver.Plugin.Logging;

namespace OpenTabletDriver.Desktop.Diagnostics
{
    public class DiagnosticInfo
    {
        public DiagnosticInfo(IEnumerable<LogMessage> consoleLog, IEnumerable<SerializedDeviceEndpoint> devices, Settings? settings)
        {
            ConsoleLog = consoleLog;
            Devices = devices;
            Settings = settings;
        }

        [JsonPropertyName("Application Version")]
        public string AppVersion { private set; get; } = GetAppVersion();

        [JsonPropertyName("Build Date")]
        public string BuildDate { private set; get; } =
            typeof(BuildDateAttribute).Assembly.GetCustomAttribute<BuildDateAttribute>()?.BuildDate
            ?? "<unknown build date>";

        [JsonPropertyName("Operating System")]
        public static OSInfo OperatingSystem => OSInfo.GetOSInfo();

        [JsonPropertyName("Environment Variables")]
        public IDictionary<string, string?> EnvironmentVariables { private set; get; } = new EnvironmentDictionary();

        public IEnumerable<SerializedDeviceEndpoint> Devices { private set; get; }

        public Settings? Settings { get; }

        [JsonPropertyName("Console Log")]
        public IEnumerable<LogMessage> ConsoleLog { private set; get; }

        private static string GetAppVersion()
        {
            string? version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            version ??= "<unknown>";
            return $"OpenTabletDriver v{version}";
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, DesktopJsonSerializerContext.Default.DiagnosticInfo);
        }
    }
}
