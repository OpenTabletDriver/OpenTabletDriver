using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using JetBrains.Annotations;

namespace OpenTabletDriver.Plugin.Attributes
{
    [PublicAPI]
    [AttributeUsage(AttributeTargets.Property)]
    public partial class PropertyValidatedAttribute(string memberName) : Attribute
    {
        /// <summary>
        /// The name of the member in which the property this is assigned to is allowed to have.
        /// </summary>
        /// <remarks>
        /// This member must return <see cref="System.Collections.Generic.IEnumerable{T}"/> statically.
        /// </remarks>
        public string MemberName { get; } = memberName;

        public T? GetValue<T>([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicMethods)] Type sourceType)
        {
            try
            {
                return (T?)(sourceType.GetProperty(MemberName)?.GetValue(null) ??
                            sourceType.GetField(MemberName)?.GetValue(null) ??
                            sourceType.GetMethod(MemberName)?.Invoke(null, null))
                       ?? default;
            }
            catch (Exception e)
            {
                Log.Write("Plugin", $"Failed to get valid binding values for '{MemberName}'", LogLevel.Error);

                var match = NonStaticTargetRegex().Match(e.Message);

                if (e is TargetException && match.Success)
                {
                    Log.Debug("Plugin", $"Validation {match.Groups[1].Value} must be static");
                }
                else
                {
                    Log.Exception(e);
                }
            }

            return default;
        }

        [GeneratedRegex("Non-static (.*) requires a target\\.")]
        private static partial Regex NonStaticTargetRegex();
    }
}
