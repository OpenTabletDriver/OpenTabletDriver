using System;
using System.Linq;
using System.Reflection;
using OpenTabletDriver.Desktop.Reflection;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Logging;
using OpenTabletDriver.Plugin.Tablet;
using Xunit;
using Xunit.Abstractions;

namespace OpenTabletDriver.Tests
{
    // avoid overriding anything in TestPluginManager, we need to test the original implementation as much as possible
    // note that this does NOT use DesktopPluginManager, to avoid plugin contexts, but it effectively means there's a
    // chance that we're not testing the code that is actually being used
    public class TestPluginManager : PluginManager
    {
    }

    public static class CodeValidationTestData
    {
        static CodeValidationTestData()
        {
            PluginManager = new TestPluginManager();
        }

        public static TestPluginManager PluginManager { get; }

        /// <summary>
        /// Types inheriting from <see cref="IDeviceReport"/>
        /// </summary>
        public static TheoryData<Type> IDeviceReportTypes =>
            getTypes(s_AssembliesWithReportParsers, typeIsIDeviceReport);

        private static bool typeIsIDeviceReport(Type type) =>
            type is { IsInterface: false, IsAbstract: false } && type.IsAssignableTo(typeof(IDeviceReport));

        /// <summary>
        /// Assemblies known to contain types with report parsers
        /// </summary>
        private static readonly Assembly[] s_AssembliesWithReportParsers =
        [
            Assembly.Load("OpenTabletDriver.Configurations"),
            Assembly.Load("OpenTabletDriver.Plugin"),
        ];

        private static TheoryData<Type> getTypes(ReadOnlySpan<Assembly> assemblies, Func<Type, bool> check)
        {
            var result = new TheoryData<Type>();

            foreach (var assembly in assemblies)
                result.AddRange([.. assembly.ExportedTypes.Where(check)]);

            return result;
        }
    }

    public sealed class CodeValidationTest : IDisposable
    {
        private readonly ITestOutputHelper _outputHelper;

        public CodeValidationTest(ITestOutputHelper testOutputHelper)
        {
            _outputHelper = testOutputHelper;
            Log.Output += OnLogOnOutput;
        }

        private void OnLogOnOutput(object? _, LogMessage message) => _outputHelper.WriteLine(message.ToString());

        /// <summary>
        /// Ensure that report parsers inheriting from <see cref="IDeviceReport"/> are always value types, for performance
        /// </summary>
        [Theory]
        [MemberData(nameof(CodeValidationTestData.IDeviceReportTypes), MemberType = typeof(CodeValidationTestData))]
        public void ReportParsers_Are_Structs(Type type) => Assert.True(type.IsValueType);

        /// <summary>
        /// The Tablet Debugger currently uses Newtonsoft JToken .FromObject()/.ToObject() and looks up the type via
        /// the loaded plugins, which at the time of writing this test, is implemented in the base plugin manager class.
        /// See <see cref="OpenTabletDriver.Desktop.RPC.DebugReportData"/>.
        /// </summary>
        [Theory]
        [MemberData(nameof(CodeValidationTestData.IDeviceReportTypes), MemberType = typeof(CodeValidationTestData))]
        public void IDeviceReport_Classes_Can_Be_Found_In_PluginManager(Type iDeviceReportType)
        {
            Assert.Contains(iDeviceReportType, CodeValidationTestData.PluginManager.PluginTypes);
        }

        public void Dispose()
        {
            Log.Output -= OnLogOnOutput;
        }
    }
}
