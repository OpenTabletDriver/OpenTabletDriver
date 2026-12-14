using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Logging;

namespace OpenTabletDriver.Desktop
{
    public static class Extensions
    {
        /// <summary>
        /// Gets valid OpenTabletDriver plugin types from provided list of assemblies
        /// </summary>
        /// <param name="assemblies"></param>
        /// <returns></returns>
        [UnconditionalSuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access otherwise can break functionality when trimming application code", Justification = "The types exported are what they are")]
        public static IEnumerable<Type> GetPluginTypes(this IEnumerable<Assembly> assemblies)
        {
            return from asm in assemblies
                   where asm.IsLoadable()
                   from type in asm.GetExportedTypes()
                   where IsPluginType(type)
                   select type;
        }

        /// <summary>
        /// Check if provided assembly is loadable.
        /// Useful to check whether an OpenTabletDriver plugin is valid or not.
        ///
        /// Outputs via log if loading failed, unless suppressed via parameter
        /// </summary>
        /// <param name="asm">The assembly to attempt loading</param>
        /// <param name="suppressLog">Whether to suppress logging</param>
        /// <returns>Returns true if the assembly was successfully loaded, false otherwise.</returns>
        [UnconditionalSuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access otherwise can break functionality when trimming application code", Justification = "The types loaded are what they are")]
        public static bool IsLoadable(this Assembly asm, bool suppressLog = false)
        {
            try
            {
                _ = asm.DefinedTypes;
                return true;
            }
            catch (Exception ex)
            {
                if (suppressLog) return false;

                var asmName = asm.GetName();
                var hResultHex = ex.HResult.ToString("X");
                var message = new LogMessage
                {
                    Group = "Plugin",
                    Level = LogLevel.Warning,
                    Message =
                        $"Plugin '{asmName.Name}, Version={asmName.Version}' can't be loaded and is likely out of date. (HResult: 0x{hResultHex})",
                    StackTrace = ex.Message + Environment.NewLine + ex.StackTrace
                };
                Log.Write(message);

                return false;
            }
        }

        /// <summary>
        /// </summary>
        /// <param name="type">Type to check</param>
        /// <returns>Returns true if type is a valid OpenTabletDriver plugin, false otherwise</returns>
        public static bool IsPluginType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] this Type type)
        {
            return !type.IsAbstract && !type.IsInterface &&
                   GetLibTypes().Any(t => t.IsAssignableFrom(type) ||
                                     type.GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == t));
        }

        private static ReadOnlyCollection<Type>? libTypes;

        /// <summary>
        /// Get all abstract types and interface types implemented in <c>OpenTabletDriver.Plugin</c>
        /// </summary>
        /// <returns>An array of abstract and interface types implemented by the assembly of <see cref="IDriver"/></returns>
        public static ReadOnlyCollection<Type> GetLibTypes()
        {
            return libTypes ??=
                new ReadOnlyCollection<Type>([
                    .. from type in typeof(IDriver).Assembly.GetExportedTypes()
                       where !type.IsSealed && (type.IsAbstract || type.IsInterface)
                       select type
                ]);
        }

        public static bool IsSupportedBy(this Version subjectVersion, Version appVersion, Version? maxSupported = null)
        {
            // Always return false when major and minor is not equal (x.y.0.0).
            if (subjectVersion.Major != appVersion.Major)
                return false;
            if (subjectVersion.Minor != appVersion.Minor)
                return false;

            // Always return false when driver's version is older than plugin's declared support version (0.0.x.0).
            // We do this because the driver will bump build version when a non-breaking feature is introduced.
            // Newer plugins may start using these new features not available in older drivers.
            if (subjectVersion.Build > appVersion.Build)
                return false;

            // Always return false when driver's version is newer than plugin's declared upper support version.
            // We do this as some plugins may be integrated into the driver in the future.
            // We also do this as breaking changes may be introduced.
            if (maxSupported != null && maxSupported < appVersion)
                return false;

            return true;
        }
    }
}
