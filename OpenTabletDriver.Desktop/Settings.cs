using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Text.Json;
using OpenTabletDriver.Desktop.Profiles;
using OpenTabletDriver.Desktop.Reflection;
using OpenTabletDriver.Plugin;

namespace OpenTabletDriver.Desktop
{
    public class Settings : ViewModel
    {
        private ProfileCollection profiles = new ProfileCollection();
        private PluginSettingStoreCollection tools = new PluginSettingStoreCollection();
        private string revision = GetVersion();

        public string Revision
        {
            set => this.RaiseAndSetIfChanged(ref revision, value);
            get => revision;
        }

        public ProfileCollection Profiles
        {
            set => this.RaiseAndSetIfChanged(ref profiles, value);
            get => profiles;
        }

        public bool LockUsableAreaDisplay
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        } = true;

        public bool LockUsableAreaTablet
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        } = true;

        public PluginSettingStoreCollection Tools
        {
            set => RaiseAndSetIfChanged(ref this.tools, value);
            get => this.tools;
        }

        public static Settings GetDefaults()
        {
            return new Settings
            {
                Profiles = GetDefaultProfiles(),
            };
        }

        private static ProfileCollection GetDefaultProfiles()
        {
            // nullable warning suppressed because IDriver should always be provided by DI
            return new ProfileCollection(AppInfo.PluginManager.GetService<IDriver>()!.Tablets);
        }

        #region Custom Serialization

        public static bool TryDeserialize(FileInfo file, [NotNullWhen(true)] out Settings? settings)
        {
            try
            {
                settings = deserialize(file);
                return settings != null;
            }
            catch (JsonException ex)
            {
                Log.Exception(ex);
                settings = default;
                return false;
            }

            static Settings? deserialize(FileInfo file)
            {
                using var stream = file.OpenRead();
                using var sr = new StreamReader(stream);
                return JsonSerializer.Deserialize(sr.ReadToEnd(), DesktopJsonSerializerContext.Default.Settings);
            }
        }

        public static string GetVersion()
        {
            // null warning suppressed because this should always succeed in desktop releases
            return Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion!;
        }

        public void Serialize(FileInfo file)
        {
            try
            {
                if (file.Exists)
                    file.Delete();

                using var sw = file.CreateText();
                sw.Write(JsonSerializer.Serialize(this, DesktopJsonSerializerContext.Default.Settings));
            }
            catch (UnauthorizedAccessException)
            {
                Log.Write("Settings", $"OpenTabletDriver doesn't have permission to save persistent settings to {file.DirectoryName}", LogLevel.Error);
            }
        }

        #endregion
    }
}
