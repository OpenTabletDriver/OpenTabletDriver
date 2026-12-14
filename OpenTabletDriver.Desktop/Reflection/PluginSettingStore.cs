using System;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Attributes;
using OpenTabletDriver.Plugin.DependencyInjection;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Desktop.Reflection
{
    public class PluginSettingStore
    {
        private static readonly Type _tabletRefType = typeof(TabletReference);

        public PluginSettingStore([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] Type? type, bool enable = true)
        {
            Path = type?.FullName;
            Settings = type != null ? GetSettingsForType(type) : new ObservableCollection<PluginSetting>();
            Enable = enable;
        }

        [RequiresUnreferencedCode("Use the constructor taking the type directly instead")]
        public PluginSettingStore(object source, bool enable = true)
        {
            var sourceType = source.GetType();

            Path = sourceType.FullName;

            Settings = GetSettingsForType(sourceType, source);
            Enable = enable;
        }

        [JsonConstructor]
        public PluginSettingStore([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] string path, ObservableCollection<PluginSetting> settings)
        {
            Path = path;
            Settings = settings;
        }

        // TODO: make non-nullable or similar fix, since it never makes sense to have a null/empty path? -gonX
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)]
        public string? Path { set; get; }

        /// <remarks>Somewhat slow, see <see cref="PluginManager.GetFriendlyName"/>.</remarks>
        [JsonIgnore]
        public string? Name => Path != null ? AppInfo.PluginManager.GetFriendlyName(Path) : null;

        /// <summary>
        /// The properties for the underlying type.
        /// </summary>
        public ObservableCollection<PluginSetting> Settings { set; get; }

        /// <summary>
        /// Whether this plugin be considered for inclusion into the pipeline.
        /// </summary>
        public bool Enable { set; get; }

        public T? Construct<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicMethods)] T>(TabletReference? tabletReference = null, bool trigger = true) where T : class
        {
            if (Path == null)
            {
                Log.Write($"Construct<T>", $"{nameof(Path)} is null, returning null", LogLevel.Debug);
                return null;
            }

            var obj = AppInfo.PluginManager.ConstructObject<T>(Path);
            ApplySettings(obj);
            if (trigger)
                TriggerEventMethods(obj, tabletReference);
            return obj;
        }

        public T? Construct<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicMethods)] T>(IServiceManager provider, TabletReference? tabletReference = null) where T : class
        {
            var obj = Construct<T>(tabletReference, false);
            PluginManager.Inject(provider, obj);
            TriggerEventMethods(obj, tabletReference);
            return obj;
        }

        public static PluginSettingStore? FromPath([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] string? path)
        {
            var pathType = AppInfo.PluginManager.PluginTypes.FirstOrDefault(t => t.FullName == path);
            return pathType != null ? new PluginSettingStore(pathType) : null;
        }

        /// <summary>
        /// Apply <see cref="Settings"/> values for <see cref="PropertyAttribute"/> properties
        /// </summary>
        /// <param name="target">The target to apply settings for</param>
        public void ApplySettings<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(T? target)
        {
            if (target == null)
                return;

            var properties = from property in typeof(T).GetProperties()
                             let attrs = property.GetCustomAttributes(true)
                             where attrs.Any(attr => attr is PropertyAttribute)
                             select property;

            foreach (var setting in Settings)
            {
                if (properties.FirstOrDefault(d => d.Name == setting.Property) is PropertyInfo property)
                {
                    if (setting.HasValue)
                        property.SetValue(target, setting.GetValue(property.PropertyType));
                    else if (property.GetCustomAttribute<DefaultPropertyValueAttribute>() is DefaultPropertyValueAttribute defaults)
                        property.SetValue(target, defaults.Value);
                }
            }
        }

        private static ObservableCollection<PluginSetting> GetSettingsForType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type targetType, object? source = null)
        {
            var settings = from property in targetType.GetProperties()
                           where property.GetCustomAttribute<PropertyAttribute>() is PropertyAttribute
                           select new PluginSetting(property, source == null ? null : property.GetValue(source));
            return new ObservableCollection<PluginSetting>(settings);
        }

        public PluginSetting this[string propertyName]
        {
            set
            {
                if (Settings.FirstOrDefault(t => t.Property == propertyName) is PluginSetting setting)
                {
                    Settings.Remove(setting);
                    Settings.Add(value);
                }
                else
                {
                    Settings.Add(value);
                }
            }
            get
            {
                var result = Settings.FirstOrDefault(s => s.Property == propertyName);
                if (result == null)
                {
                    var newSetting = new PluginSetting(propertyName, null);
                    Settings.Add(newSetting);
                    return newSetting;
                }
                return result;
            }
        }

        public PluginSetting this[PropertyInfo property]
        {
            set => this[property.Name] = value;
            get => this[property.Name];
        }

        public string GetHumanReadableString()
        {
            var name = Name;
            string settings = string.Join(", ", this.Settings.Select(s => $"({s.Property}: {s.Value})"));
            string suffix = Settings.Any() ? $": {settings}" : string.Empty;
            return name + suffix;
        }

        public string GetElidedHumanReadableString(int elideAt)
        {
            var baseString = this.GetHumanReadableString();
            if (baseString.Length > elideAt)
                return baseString[..elideAt] + "...";
            return baseString;
        }

        public TypeInfo? GetTypeInfo()
        {
            return AppInfo.PluginManager.PluginTypes.FirstOrDefault(t => t.FullName == Path);
        }

        public TypeInfo? GetTypeInfo<T>()
        {
            return AppInfo.PluginManager.GetChildTypes<T>().FirstOrDefault(t => t.FullName == Path);
        }

        private static void TriggerEventMethods<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicMethods)] T>(T? obj, TabletReference? tabletReference)
        {
            if (obj == null)
                return;

            var properties = from property in typeof(T).GetProperties()
                             let attr = property.GetCustomAttribute<TabletReferenceAttribute>()
                             where attr != null && property.PropertyType == _tabletRefType
                             select property;

            foreach (var property in properties)
                property.SetValue(obj, tabletReference);

            var methods = from method in typeof(T).GetMethods()
                          let attr = method.GetCustomAttribute<OnDependencyLoadAttribute>()
                          where attr != null
                          select method;

            foreach (var method in methods)
                method.Invoke(obj, Array.Empty<object>());
        }

        [UnconditionalSuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access otherwise can break functionality when trimming application code", Justification = "This is its own type and can impossibly be trimmed?")]
        public PluginSettingStore? Clone()
        {
            return JsonConvert.DeserializeObject<PluginSettingStore>(JsonConvert.SerializeObject(this));
        }
    }
}
