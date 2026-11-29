using System;
using Newtonsoft.Json;
using OpenTabletDriver.Desktop.Reflection;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Desktop.Profiles
{
    /// <summary>
    /// The settings for the wheel bindings of a single wheel
    /// </summary>
    public class WheelBindingSettings : ViewModel
    {
        private PluginSettingStoreCollection _wheelButtons = [];

        private float _ct, _cct;

        private PluginSettingStore?
            _clockwiseRotation,
            _counterClockwiseRotation;

        private double? _stepSize;

        [JsonProperty(nameof(WheelButtons))]
        public PluginSettingStoreCollection WheelButtons
        {
            set => RaiseAndSetIfChanged(ref _wheelButtons, value);
            get => _wheelButtons;
        }

        [JsonProperty(nameof(ClockwiseRotation))]
        public PluginSettingStore? ClockwiseRotation
        {
            set => RaiseAndSetIfChanged(ref _clockwiseRotation, value);
            get => _clockwiseRotation;
        }

        [JsonProperty(nameof(ClockwiseActivationThreshold))]
        public float ClockwiseActivationThreshold
        {
            set => RaiseAndSetIfChanged(ref _ct, value);
            get => _ct;
        }

        [JsonProperty(nameof(CounterClockwiseRotation))]
        public PluginSettingStore? CounterClockwiseRotation
        {
            set => RaiseAndSetIfChanged(ref _counterClockwiseRotation, value);
            get => _counterClockwiseRotation;
        }

        [JsonProperty(nameof(CounterClockwiseActivationThreshold))]
        public float CounterClockwiseActivationThreshold
        {
            set => RaiseAndSetIfChanged(ref _cct, value);
            get => _cct;
        }

        // should be instantiated by daemon on load
        [JsonProperty(nameof(StepSize))]
        public double? StepSize
        {
            set => RaiseAndSetIfChanged(ref _stepSize, value);
            get => _stepSize;
        }

        /// <summary>
        /// Ensure the instance has the appropriate elements for <see cref="WheelButtons"/>,
        /// handle changing <see cref="StepSize"/>s, and ensure wheel thresholds are initialized.
        /// (<see cref="ClockwiseActivationThreshold"/> and <see cref="CounterClockwiseActivationThreshold"/>)
        /// </summary>
        /// <param name="wheelSpecifications">The wheel specifications to validate the current instance against.</param>
        /// <exception cref="InvalidOperationException">If <paramref name="wheelSpecifications"/> does not contain a valid <see cref="WheelSpecifications.StepSize"/>.</exception>
        public void MatchSpecifications(WheelSpecifications wheelSpecifications)
        {
            if (!wheelSpecifications.StepSize.HasValue)
                throw new InvalidOperationException(
                    "Cannot verify wheels against wheel specifications without a valid step size.");

            var newStepSize = wheelSpecifications.StepSize.GetValueOrDefault();
            // check if step size changed since last time (indicating the underlying tablet configuration changed)
            var oldStepSize = StepSize.GetValueOrDefault();
            if (StepSize.HasValue && Math.Abs(oldStepSize - newStepSize) > 0.001)
            {
                var newRatio = newStepSize / oldStepSize;
                Log.Write(nameof(WheelBindingSettings), $"Your tablet has had its wheel step size changed since last time. Your wheel thresholds have been multiplied by '{newRatio}'.");

                if (ClockwiseActivationThreshold > 0)
                    ClockwiseActivationThreshold *= (float)newRatio;

                if (CounterClockwiseActivationThreshold > 0)
                    CounterClockwiseActivationThreshold *= (float)newRatio;
            }

            StepSize = newStepSize;
            WheelButtons.SetExpectedCount((int)wheelSpecifications.ButtonCount);

            ClockwiseActivationThreshold =
                VerifyWheelActivationThreshold(ClockwiseActivationThreshold, newStepSize);

            CounterClockwiseActivationThreshold =
                VerifyWheelActivationThreshold(CounterClockwiseActivationThreshold, newStepSize);
        }

        private static float VerifyWheelActivationThreshold(float threshold, double stepSize) =>
            threshold >= stepSize ? threshold : (float)stepSize;
    }
}
