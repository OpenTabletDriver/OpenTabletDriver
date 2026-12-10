using System;
using System.IO;
using BenchmarkDotNet.Attributes;
using OpenTabletDriver.Desktop;

namespace OpenTabletDriver.Benchmarks.Misc
{
    [MemoryDiagnoser]
    public class SettingsDeSerializationBenchmark : IDisposable
    {
        private readonly Settings _settings = new();
        private readonly FileInfo _benchmarkFile;

        public SettingsDeSerializationBenchmark()
        {
            _benchmarkFile = new(Path.GetRandomFileName());
            _settings.Serialize(_benchmarkFile);
        }

        [Benchmark]
        public void SettingsSerialization()
        {
            _settings.Serialize(_benchmarkFile);
        }

        [Benchmark]
        public void SettingsDeserialization()
        {
            Settings.TryDeserialize(_benchmarkFile, out _);
        }

        protected virtual void Dispose(bool disposing)
        {
            _benchmarkFile.Delete();
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }
}
