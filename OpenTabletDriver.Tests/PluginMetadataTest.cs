using System;
using System.Collections.Generic;
using System.Linq;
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
        public void BuildDisplayList_UsesSuppliedRepositoryWithoutReplacingInstalledPlugin()
        {
            var localInstalled = new PluginMetadata
            {
                Name = "Enhanced Output Modes",
                Owner = "OpenTabletDriver",
                PluginVersion = new Version("0.8.0.0"),
                SupportedDriverVersion = new Version("0.6.0.0"),
                Installed = true
            };

            var alternateRepoEntry = new PluginMetadata
            {
                Name = "Enhanced Output Modes",
                Owner = "OpenTabletDriver",
                PluginVersion = new Version("0.8.0.0"),
                SupportedDriverVersion = new Version("0.6.0.0")
            };

            var otherRemote = new PluginMetadata
            {
                Name = "Other Plugin",
                Owner = "OpenTabletDriver",
                PluginVersion = new Version("1.0.0.0"),
                SupportedDriverVersion = new Version("0.6.0.0")
            };

            var alternateRepo = PluginMetadataCollection.Empty;
            alternateRepo.Add(alternateRepoEntry);
            alternateRepo.Add(otherRemote);

            var result = PluginMetadataList.BuildDisplayList(
                alternateRepo,
                new List<PluginMetadata> { localInstalled },
                new Version("0.6.8.1"));

            Assert.Equal(2, result.Count);
            Assert.Same(localInstalled, result[0]);
            Assert.Same(otherRemote, result[1]);
        }
    }
}
