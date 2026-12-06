using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using BenchmarkDotNet.Attributes;
using OpenTabletDriver.Configurations;
using OpenTabletDriver.Desktop;

namespace OpenTabletDriver.Benchmarks.Misc
{
    [MemoryDiagnoser]
    public class ConfigurationProviderBenchmark
    {
        private static void enumerate<T>(IEnumerable<T> enumerable)
        {
            foreach (var item in enumerable)
                _ = item;
        }

        [Benchmark]
        [SuppressMessage("Performance", "CA1822:Mark members as static")]
        public void DesktopDeviceConfigurationProvider()
        {
            var configProvider = new DesktopDeviceConfigurationProvider();

            enumerate(configProvider.TabletConfigurations);
        }

        [Benchmark]
        [SuppressMessage("Performance", "CA1822:Mark members as static")]
        public void DeviceConfigurationProvider()
        {
            var configProvider = new DeviceConfigurationProvider();

            enumerate(configProvider.TabletConfigurations);
        }
    }
}
