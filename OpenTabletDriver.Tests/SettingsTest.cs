using System;
using System.Collections.Generic;
using System.Linq;
using OpenTabletDriver.Desktop.Profiles;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Logging;
using OpenTabletDriver.Plugin.Tablet;
using Xunit;
using Xunit.Abstractions;

namespace OpenTabletDriver.Tests
{
    public sealed class SettingsTest : IDisposable
    {
        private readonly ITestOutputHelper _outputHelper;

        public SettingsTest(ITestOutputHelper testOutputHelper)
        {
            _outputHelper = testOutputHelper;

            Log.Output += OnLogOnOutput;
        }

        private void OnLogOnOutput(object? _, LogMessage message) => _outputHelper.WriteLine(message.ToString());

        private static IEnumerable<WheelSpecifications> getWheels(uint steps, uint count, uint buttonCount = 1) =>
            Enumerable.Repeat(new WheelSpecifications { RelativeWheelSteps = steps, ButtonCount = buttonCount }, (int)count);

        [Fact]
        public void Wheels_Changing_StepSize_Modifies_Their_Thresholds_Correctly()
        {
            const uint baseSteps = 24;
            const uint multiplier = 3;

            var referenceTablet = new TabletSpecifications
            {
                Digitizer = new DigitizerSpecifications(),
                Pen = new PenSpecifications(),
                Wheels = [.. getWheels(baseSteps, 2)], // 2 similar wheels
            };

            var settings = BindingSettings.GetDefaults(referenceTablet);

            // increase ticks to 4 times base, otherwise step size handling might move the thresholds up
            settings.WheelBindings.ForEach(x =>
            {
                x.ClockwiseActivationThreshold *= 4;
                x.CounterClockwiseActivationThreshold *= 4;
            });

            // intentional multiple lazy evaluate
            // ReSharper disable PossibleMultipleEnumeration
            var thresholds = settings.WheelBindings.Select(x => (x.ClockwiseActivationThreshold, x.CounterClockwiseActivationThreshold));

            var defaultThresholds = thresholds.ToArray();

            // more dense wheels
            referenceTablet.Wheels = [.. getWheels(baseSteps * multiplier, 2)];
            settings.MatchSpecifications(referenceTablet);
            var moreStepsThresholds = thresholds.ToArray();

            // less dense wheels
            referenceTablet.Wheels = [.. getWheels(baseSteps / multiplier, 2)];
            settings.MatchSpecifications(referenceTablet);
            var fewerStepsThresholds = thresholds.ToArray();

            foreach (var (defaultThreshold, moreStepsThreshold, fewerStepsThreshold) in
                     defaultThresholds.Zip(moreStepsThresholds, fewerStepsThresholds))
            {
                Assert.Multiple(() =>
                {
                    // ensure that increasing steps inversely reduces the thresholds
                    Assert.InRange(Math.Abs(defaultThreshold.ClockwiseActivationThreshold / multiplier - moreStepsThreshold.ClockwiseActivationThreshold), -0.001, 0.001);
                }, () =>
                {
                    Assert.InRange(Math.Abs(defaultThreshold.CounterClockwiseActivationThreshold / multiplier - moreStepsThreshold.CounterClockwiseActivationThreshold), -0.001, 0.001);
                }, () =>
                {
                    // ensure that reducing step count inversely increases the thresholds
                    Assert.InRange(Math.Abs(defaultThreshold.ClockwiseActivationThreshold * multiplier - fewerStepsThreshold.ClockwiseActivationThreshold), -0.001, 0.001);
                }, () =>
                {
                    Assert.InRange(Math.Abs(defaultThreshold.CounterClockwiseActivationThreshold * multiplier - fewerStepsThreshold.CounterClockwiseActivationThreshold), -0.001, 0.001);
                });
            }
        }
        
        public void Dispose()
        {
            Log.Output -= OnLogOnOutput;
        }
    }
}
