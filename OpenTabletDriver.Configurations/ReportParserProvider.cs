using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Components;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations
{
    public class ReportParserProvider : IReportParserProvider
    {
        private readonly Dictionary<string, Func<IReportParser<IDeviceReport>>> _reportParsers;

        public ReportParserProvider()
        {
            var assemblies = new[]
            {
                typeof(ReportParserProvider).Assembly,
                typeof(IDriver).Assembly
            };

            _reportParsers = CreateParsersFromAssembly(assemblies);
        }

        public IReportParser<IDeviceReport> GetReportParser([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicConstructors)] string reportParserName)
        {
            return _reportParsers[reportParserName].Invoke();
        }

        private static Func<IReportParser<IDeviceReport>> GetConstructor([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type reportParserType)
        {
            return () => (IReportParser<IDeviceReport>)(Activator.CreateInstance(reportParserType)
                                                        ?? throw new InvalidOperationException($"Unable to create instance of {reportParserType}"));
        }

        [RequiresUnreferencedCode("This method looks up constructors from provided assembles")]
        private static Dictionary<string, Func<IReportParser<IDeviceReport>>> CreateParsersFromAssembly(params Assembly[] assemblies)
        {
            return assemblies.SelectMany(asm => asm.ExportedTypes)
                .Where(t => t.IsAssignableTo(typeof(IReportParser<IDeviceReport>)))
                .ToDictionary(
                    t => t.FullName!,
                    GetConstructor
                );
        }
    }
}
