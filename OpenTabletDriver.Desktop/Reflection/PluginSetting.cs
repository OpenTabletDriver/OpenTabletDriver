using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Attributes;

namespace OpenTabletDriver.Desktop.Reflection
{
    public class PluginSetting
    {
        [JsonConstructor, SetsRequiredMembers]
        public PluginSetting(string property, JsonNode? value)
        {
            Property = property;
            Value = value;
        }

        [SetsRequiredMembers]
        public PluginSetting(string property, object? value)
        {
            Property = property;
            SetValue(value);
        }

        [SetsRequiredMembers]
        public PluginSetting(PropertyInfo property, object? value = null)
            : this(property.Name, value)
        {
        }

        public required string Property { get; init; }

        public JsonNode? Value { get; private set; }

        [JsonIgnore]
        public bool HasValue => Value != null;

        public void SetValue(object? value)
        {
            Value = JsonSerializer.SerializeToNode(value);
        }

        public T? GetValue<T>()
        {
            return Value == null ? default : Value.Deserialize<T>();
        }

        public object? GetValue(Type asType)
        {
            return Value?.Deserialize(asType);
        }

        public T? GetValueOrDefault<T>(PropertyInfo property)
        {
            if (this.HasValue)
            {
                return GetValue<T>();
            }
            else
            {
                if (property.GetCustomAttribute<DefaultPropertyValueAttribute>() is DefaultPropertyValueAttribute defaults)
                {
                    try
                    {
                        SetValue(defaults.Value);
                        return (T)defaults.Value;
                    }
                    catch (Exception e)
                    {
                        Log.Write(nameof(PluginSetting), $"Failed to get custom default of {property.Name}: {e.Message}");
                    }
                }
                return default;
            }
        }
    }
}
