using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using JetBrains.Annotations;
using Newtonsoft.Json;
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

        [JsonProperty(nameof(Revision))]
        public string Revision
        {
            set => this.RaiseAndSetIfChanged(ref revision, value);
            get => revision;
        }

        [JsonProperty(nameof(Profiles))]
        public ProfileCollection Profiles
        {
            set => this.RaiseAndSetIfChanged(ref profiles, value);
            get => profiles;
        }

        [JsonProperty(nameof(LockUsableAreaDisplay))]
        public bool LockUsableAreaDisplay
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        } = true;

        [JsonProperty(nameof(LockUsableAreaTablet))]
        public bool LockUsableAreaTablet
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        } = true;

        [JsonProperty(nameof(Tools))]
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

        [PublicAPI, Obsolete("Use 'Serialization.TryDeserialize<Settings>()'")]
        public static bool TryDeserialize(FileInfo file, [NotNullWhen(true)] out Settings? settings)
            => Serialization.TryDeserialize(file, out settings);

        public static string GetVersion()
        {
            // null warning suppressed because this should always succeed in desktop releases
            return Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion!;
        }

        [PublicAPI, Obsolete("Use 'Serialization.Serialize(file, Settings)'")]
        public void Serialize(FileInfo file)
            => Serialization.Serialize(file, this);
    }
}
