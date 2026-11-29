using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using JetBrains.Annotations;
using Newtonsoft.Json;
using OpenTabletDriver.Desktop.Binding;
using OpenTabletDriver.Desktop.Reflection;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Platform.Pointer;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Desktop.Profiles
{
    /// <summary>
    /// The associated binding settings for a tablet profile.
    /// </summary>
    /// <remarks>This is a property in <see cref="Profile"/>.</remarks>
    public class BindingSettings : ViewModel
    {
        private float tP = 1, eP = 1;

        private PluginSettingStore? tipButton,
            eraserButton,
            mouseScrollUp,
            mouseScrollDown;

        private PluginSettingStoreCollection penButtons = new PluginSettingStoreCollection(),
            auxButtons = new PluginSettingStoreCollection(),
            mouseButtons = new PluginSettingStoreCollection();

        private List<WheelBindingSettings> wheelBindings = [];

        private bool disablePressure, disableTilt, disableRotation, enableDragBindings;

        [JsonProperty(nameof(TipActivationThreshold))]
        public float TipActivationThreshold
        {
            set => this.RaiseAndSetIfChanged(ref this.tP, value);
            get => this.tP;
        }

        [JsonProperty(nameof(TipButton))]
        public PluginSettingStore? TipButton
        {
            set => this.RaiseAndSetIfChanged(ref this.tipButton, value);
            get => this.tipButton;
        }

        [JsonProperty(nameof(EraserActivationThreshold))]
        public float EraserActivationThreshold
        {
            set => this.RaiseAndSetIfChanged(ref this.eP, value);
            get => this.eP;
        }

        [JsonProperty(nameof(EraserButton))]
        public PluginSettingStore? EraserButton
        {
            set => this.RaiseAndSetIfChanged(ref this.eraserButton, value);
            get => this.eraserButton;
        }

        [JsonProperty(nameof(PenButtons))]
        public PluginSettingStoreCollection PenButtons
        {
            set => this.RaiseAndSetIfChanged(ref this.penButtons, value);
            get => this.penButtons;
        }

        [JsonProperty(nameof(AuxButtons))]
        public PluginSettingStoreCollection AuxButtons
        {
            set => this.RaiseAndSetIfChanged(ref this.auxButtons, value);
            get => this.auxButtons;
        }

        [JsonProperty(nameof(MouseButtons))]
        public PluginSettingStoreCollection MouseButtons
        {
            set => this.RaiseAndSetIfChanged(ref this.mouseButtons, value);
            get => this.mouseButtons;
        }

        [JsonProperty(nameof(MouseScrollUp))]
        public PluginSettingStore? MouseScrollUp
        {
            set => this.RaiseAndSetIfChanged(ref this.mouseScrollUp, value);
            get => this.mouseScrollUp;
        }

        [JsonProperty(nameof(MouseScrollDown))]
        public PluginSettingStore? MouseScrollDown
        {
            set => this.RaiseAndSetIfChanged(ref this.mouseScrollDown, value);
            get => this.mouseScrollDown;
        }

        [JsonProperty(nameof(WheelBindings))]
        public List<WheelBindingSettings> WheelBindings
        {
            set => this.RaiseAndSetIfChanged(ref this.wheelBindings, value);
            get => this.wheelBindings;
        }

        [JsonProperty(nameof(DisablePressure))]
        public bool DisablePressure
        {
            set => this.RaiseAndSetIfChanged(ref this.disablePressure, value);
            get => this.disablePressure;
        }

        [JsonProperty(nameof(DisableTilt))]
        public bool DisableTilt
        {
            set => this.RaiseAndSetIfChanged(ref this.disableTilt, value);
            get => this.disableTilt;
        }

        [JsonProperty(nameof(DisableRotation))]
        public bool DisableRotation
        {
            set => this.RaiseAndSetIfChanged(ref this.disableRotation, value);
            get => this.disableRotation;
        }

        [JsonProperty(nameof(EnableDragBindings))]
        public bool EnableDragBindings
        {
            set => this.RaiseAndSetIfChanged(ref this.enableDragBindings, value);
            get => this.enableDragBindings;
        }

        /// <summary>
        /// Return <see cref="BindingSettings"/> initialized with defaults based on the provided <paramref name="tabletSpecifications"/>.
        /// </summary>
        /// <param name="tabletSpecifications">The tablet to base the defaults on (button/wheel count, etc).</param>
        /// <returns></returns>
        [Pure]
        public static BindingSettings GetDefaults(TabletSpecifications tabletSpecifications)
        {
            var bindingSettings = new BindingSettings
            {
                TipButton = new PluginSettingStore(
                    new AdaptiveBinding(PenAction.Tip)
                ),
                EraserButton = new PluginSettingStore(
                    new AdaptiveBinding(PenAction.Eraser)
                ),
                PenButtons = new PluginSettingStoreCollection(),
                AuxButtons = new PluginSettingStoreCollection(),
                MouseButtons = new PluginSettingStoreCollection(),
            };

            bindingSettings.AddPenButtons(tabletSpecifications);

            bindingSettings.MatchSpecifications(tabletSpecifications);

            // TODO: Figure out good wheel binding defaults

            return bindingSettings;
        }

        /// <summary>
        /// Ensure the instance has the correct amount of elements in its lists, e.g. <see cref="PenButtons"/>, <see cref="AuxButtons"/>, and <see cref="MouseButtons"/>.
        /// </summary>
        /// <param name="tabletSpecifications">The tablet specifications of the tablet to verify against.</param>
        public void MatchSpecifications(TabletSpecifications tabletSpecifications)
        {
            int penButtonCount = (int)tabletSpecifications.Pen.ButtonCount;
            int auxButtonCount = (int?)tabletSpecifications.AuxiliaryButtons?.ButtonCount ?? 0;
            int mouseButtonCount = (int?)tabletSpecifications.MouseButtons?.ButtonCount ?? 0;

            PenButtons = PenButtons.SetExpectedCount(penButtonCount);
            AuxButtons = AuxButtons.SetExpectedCount(auxButtonCount);
            MouseButtons = MouseButtons.SetExpectedCount(mouseButtonCount);

            MatchWheelSpecifications(tabletSpecifications.Wheels);
        }

        /// <summary>
        /// Ensure <see cref="WheelBindings"/> is initialized with the correct amount of elements, and adjust wheel thresholds if the step size has changed.
        /// </summary>
        /// <param name="wheelSpecifications">The list of wheel specifications for the tablet, or <c>null</c> if the tablet has no wheel specifications.</param>
        private void MatchWheelSpecifications(List<WheelSpecifications>? wheelSpecifications)
        {
            MatchWheelBindingCount(wheelSpecifications?.Count ?? 0);

            foreach (var (index, wheelBinding, wheelSpecification, stepSize) in
                     WheelBindings.Zip(wheelSpecifications ?? [])
                         .Index().Select(x =>
                             (x.Index, x.Item.First, x.Item.Second, x.Item.Second.StepSize)))
            {
                if (!stepSize.HasValue)
                {
                    Log.Write(nameof(Binding.WheelBindings), $"Wheel {index} does not contain a valid step size. Skipping.", LogLevel.Warning);
                    continue;
                }

                wheelBinding.MatchSpecifications(wheelSpecification);

                Debug.Assert(wheelBinding.StepSize > 0, $"Wheel index {index} has invalid step size {wheelBinding.StepSize}.");
            }
        }

        /// <summary>
        /// Ensure <see cref="WheelBindings"/> has the appropriate amount of elements, and trim/fill if not.
        /// </summary>
        /// <param name="wheelCount">The amount of wheels, and therefore elements, that the current instance should be instantiated with.</param>
        private void MatchWheelBindingCount(int wheelCount)
        {
            // trim if we have too many bindings
            int elementsToTrim = Math.Max(WheelBindings.Count - wheelCount, 0);
            if (elementsToTrim > 0)
            {
                WheelBindings.RemoveRange(WheelBindings.Count - elementsToTrim, elementsToTrim);
                Log.WriteNotify(nameof(BindingSettings), $"Too many wheels were configured. Trimmed the last {elementsToTrim} wheel configuration(s) out.", LogLevel.Warning);
            }

            // append if we have not enough bindings
            int additionalNeeded = wheelCount - WheelBindings.Count;
            Debug.Assert(additionalNeeded >= 0, "We didn't trim enough elements.");

            Debug.Assert(additionalNeeded == 0 || elementsToTrim == 0, "We tried to trim and add new wheel bindings in the same operation.");
            if (additionalNeeded > 0)
                WheelBindings.AddRange(Enumerable.Repeat(new WheelBindingSettings(), additionalNeeded));

            Debug.Assert(WheelBindings.Count == wheelCount, "WheelBindings.Count != wheelCount");
        }

        /// <summary>
        /// Ensure <see cref="PenButtons"/> is initialized with the proper amount of elements, with proper defaults.
        /// </summary>
        /// <param name="tabletSpecifications">The tablet specifications to validate <see cref="PenButtons"/> against.</param>
        private void AddPenButtons(TabletSpecifications tabletSpecifications)
        {
            uint buttonCount = tabletSpecifications.Pen.ButtonCount;
            if (buttonCount >= 1)
                PenButtons.Add(new PluginSettingStore(new AdaptiveBinding(PenAction.BarrelButton1)));
            if (buttonCount >= 2)
                PenButtons.Add(new PluginSettingStore(new AdaptiveBinding(PenAction.BarrelButton2)));
            if (buttonCount >= 3)
                PenButtons.Add(new PluginSettingStore(new AdaptiveBinding(PenAction.BarrelButton3)));
        }
    }
}
