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
            Serialization.Serialize(_benchmarkFile, _settings);
        }

        [Benchmark]
        public void SettingsSerialization()
        {
            Serialization.Serialize(_benchmarkFile, _settings);
        }

        [Benchmark]
        public void SettingsDeserialization()
        {
            Serialization.TryDeserialize<Settings>(_benchmarkFile, out _);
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
