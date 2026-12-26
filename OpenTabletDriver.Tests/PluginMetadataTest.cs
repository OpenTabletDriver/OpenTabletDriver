using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using OpenTabletDriver.Desktop.Reflection.Metadata;
using OpenTabletDriver.UX.Windows.Plugins;
using Xunit;

namespace OpenTabletDriver.Tests
{
    public class PluginMetadataTest
    {
        public static TheoryData<Version, Version?, Version, bool> PluginMetadata_DeclaresDriverSupport_Properly_Data => new()
        {
            // Updated plugin
            { new Version("0.5.3.3"), null, new Version("0.5.3.3"), true },
            // Outdated plugin
            { new Version("0.5.3.3"), null, new Version("0.6.0.0"), false },
            // Slightly outdated plugin
            { new Version("0.5.2.0"), null, new Version("0.5.3.3"), true },
            // Slightly outdated driver
            { new Version("0.5.3.3"), null, new Version("0.5.2.0"), false },
            // Outdated driver
            { new Version("0.6.0.0"), null, new Version("0.5.3.3"), false },
            // Slightly outdated plugin with version limit
            { new Version("0.6.0.0"), new Version("0.6.5.1"), new Version("0.6.5.2"), false },
            // Slightly outdated driver with version limit
            { new Version("0.6.0.0"), new Version("0.6.5.1"), new Version("0.6.5.0"), true },
        };

        [Theory]
        [MemberData(nameof(PluginMetadata_DeclaresDriverSupport_Properly_Data))]
        public void PluginMetadata_DeclaresDriverSupport_Properly(Version supportedDriverVersion, Version? maxSupportedDriverVersion, Version driverVersion, bool expectedSupport)
        {
            var pluginMetaData = new PluginMetadata
            {
                SupportedDriverVersion = supportedDriverVersion,
                MaxSupportedDriverVersion = maxSupportedDriverVersion,
                Name = "Spoofed Plugin",
            };

            var supportStatus = pluginMetaData.IsSupportedBy(driverVersion);

            Assert.Equal(expectedSupport, supportStatus);
        }

        [Fact]
        public void GetRepoMetadataForPlugin_ExcludesIncompatibleDriverVersions_AndPrefersNewestSupportedDriverVersion()
        {
            var local = CreatePluginMetadata("1.1.9", "0.6.4.0");
            var incompatibleOlderDriver = CreatePluginMetadata("1.2.1", "0.5.3.3");
            var compatible = CreatePluginMetadata("1.2.1", "0.6.4.0");

            var repo = PluginMetadataCollection.Empty;
            repo.Add(incompatibleOlderDriver); // earliest driver target first, matching repository enumeration
            repo.Add(compatible);

            var results = GetRepoMetadataForPlugin(repo, local, new Version("0.6.8.1")).ToList();

            Assert.DoesNotContain(incompatibleOlderDriver, results);
            Assert.Same(compatible, Assert.Single(results));
        }

        [Fact]
        public void GetRepoMetadataForPlugin_PrefersNewestCompatibleSupportedDriverVersion_WhenPluginVersionsMatch()
        {
            var local = CreatePluginMetadata("1.1.9", "0.6.0.0");
            var olderCompatible = CreatePluginMetadata("1.2.1", "0.6.0.0");
            var newerCompatible = CreatePluginMetadata("1.2.1", "0.6.4.0");

            var repo = PluginMetadataCollection.Empty;
            repo.Add(olderCompatible);
            repo.Add(newerCompatible);

            var results = GetRepoMetadataForPlugin(repo, local, new Version("0.6.8.1")).ToList();

            Assert.Equal(2, results.Count);
            Assert.Same(newerCompatible, results[0]);
            Assert.Same(olderCompatible, results[1]);
        }

        private static PluginMetadata CreatePluginMetadata(string pluginVersion, string supportedDriverVersion)
        {
            return new PluginMetadata
            {
                Name = "Enhanced Output Modes",
                Owner = "Gess1t",
                Description = "Enhanced Output Modes for OpenTabletDriver",
                PluginVersion = new Version(pluginVersion),
                SupportedDriverVersion = new Version(supportedDriverVersion),
                RepositoryUrl = "https://github.com/Mrcubix/OTD.EnhancedOutputMode"
            };
        }

        private static IEnumerable<PluginMetadata> GetRepoMetadataForPlugin(
            PluginMetadataCollection? repo,
            PluginMetadata? localMetadata,
            Version currentDriverVersion)
        {
            var method = typeof(MetadataViewer).GetMethod(
                "GetRepoMetadataForPlugin",
                BindingFlags.NonPublic | BindingFlags.Static);

            Assert.NotNull(method);

            return (IEnumerable<PluginMetadata>)method.Invoke(null, [repo, localMetadata, currentDriverVersion])!;
        }
    }
}
