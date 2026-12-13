using System.Collections.Generic;
using System.Linq;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Logging;
using OpenTabletDriver.UX.Tools;
using Xunit;

namespace OpenTabletDriver.Tests
{
    public class LogDataStoreTest
    {
        [Fact]
        public void InitialSeed_DoesNotTruncateWarningPrecedingDebugMessages()
        {
            var warning = new LogMessage
            {
                Group = "Detect",
                Message = "Foreign driver detected",
                Level = LogLevel.Warning
            };

            var initial = new List<LogMessage> { warning };
            for (var i = 0; i < 300; i++)
            {
                initial.Add(new LogMessage
                {
                    Group = "HID",
                    Message = $"Debug probe {i}",
                    Level = LogLevel.Debug
                });
            }

            var store = new LogDataStore(initial);

            Assert.Contains(warning, store);
            Assert.Single(store);

            store.Filter = LogLevel.Debug;
            Assert.Equal(250, store.Count);

            store.Filter = LogLevel.Info;
            Assert.Contains(warning, store);
        }

        [Fact]
        public void Add_PreservesEarlierWarningAcrossFilterChangeWhenDebugSpamExceedsLimit()
        {
            var warning = new LogMessage
            {
                Group = "Detect",
                Message = "Foreign driver detected",
                Level = LogLevel.Warning
            };

            var store = new LogDataStore(Enumerable.Empty<LogMessage>());
            store.Add(warning);

            for (var i = 0; i < 300; i++)
            {
                store.Add(new LogMessage
                {
                    Group = "HID",
                    Message = $"Debug probe {i}",
                    Level = LogLevel.Debug
                });
            }

            store.Filter = LogLevel.Warning;
            Assert.Contains(warning, store);
            Assert.Single(store);
        }
    }
}
