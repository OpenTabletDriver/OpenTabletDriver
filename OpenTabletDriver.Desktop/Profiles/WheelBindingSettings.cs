using OpenTabletDriver.Desktop.Reflection;

namespace OpenTabletDriver.Desktop.Profiles
{
    /// <summary>
    /// The settings for the wheel bindings of a single wheel
    /// </summary>
    public class WheelBindingSettings : ViewModel
    {
        private PluginSettingStoreCollection _wheelButtons = [];

        // TODO: default values for these are current relied upon by UI StepSize behavior
        //       It should be instead be initialized by TabletReference or similar
        private float _ct, _cct;

        private PluginSettingStore?
            _clockwiseRotation,
            _counterClockwiseRotation;

        private double? _stepSize;

        public PluginSettingStoreCollection WheelButtons
        {
            set => RaiseAndSetIfChanged(ref _wheelButtons, value);
            get => _wheelButtons;
        }

        public PluginSettingStore? ClockwiseRotation
        {
            set => RaiseAndSetIfChanged(ref _clockwiseRotation, value);
            get => _clockwiseRotation;
        }

        public float ClockwiseActivationThreshold
        {
            set => RaiseAndSetIfChanged(ref _ct, value);
            get => _ct;
        }

        public PluginSettingStore? CounterClockwiseRotation
        {
            set => RaiseAndSetIfChanged(ref _counterClockwiseRotation, value);
            get => _counterClockwiseRotation;
        }

        public float CounterClockwiseActivationThreshold
        {
            set => RaiseAndSetIfChanged(ref _cct, value);
            get => _cct;
        }

        // should be instantiated by daemon on load
        public double? StepSize
        {
            set => RaiseAndSetIfChanged(ref _stepSize, value);
            get => _stepSize;
        }
    }
}
