using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Eto.Drawing;
using Eto.Forms;
using OpenTabletDriver.Desktop.Output;
using OpenTabletDriver.Desktop.Profiles;
using OpenTabletDriver.Desktop.Reflection;
using OpenTabletDriver.Plugin.Output;
using OpenTabletDriver.Plugin.Platform.Display;
using OpenTabletDriver.Plugin.Tablet;
using OpenTabletDriver.UX.Controls.Generic.Reflection;

namespace OpenTabletDriver.UX.Controls.Output
{
    public class OutputModeEditor : Panel
    {
        public OutputModeEditor()
        {
            this.Content = new StackLayout
            {
                Padding = 5,
                Spacing = 5,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Items =
                {
                    new StackLayoutItem(editorContainer, true),
                    new StackLayoutItem(outputModeSelector, HorizontalAlignment.Left)
                }
            };

            absoluteSettingsBinding = ProfileBinding.Child(p => p!.AbsoluteModeSettings);
            absoluteSettingsBinding.DataValueChanged += (_, _) => SyncAbsoluteSettings();
            relativeModeEditor.SettingsBinding.Bind(ProfileBinding.Child(p => p!.RelativeModeSettings));

            outputModeSelector.SelectedItemBinding.Convert<PluginSettingStore?>(
                c => PluginSettingStore.FromPath(c?.FullName),
                v => v?.GetTypeInfo()
            ).Bind(ProfileBinding.Child(c => (PluginSettingStore?)c!.OutputMode));

            outputModeSelector.SelectedValueChanged += (sender, e) => UpdateOutputMode(Profile?.OutputMode);

            App.Driver.TabletsChanged += (sender, e) => UpdateTablet(e);
            UpdateTablet();
        }

        // ReSharper disable once AsyncVoidMethod
        private void UpdateTablet(IEnumerable<TabletReference>? tablets = null) => Application.Instance.AsyncInvoke(async void () =>
        {
            tablets ??= await App.Driver.Instance!.GetTablets();
            var selectedTablet = tablets.FirstOrDefault(t => t.Properties.Name == Profile?.Tablet);
            if (selectedTablet != null)
                SetTabletSize(selectedTablet);
        });

        private Profile? profile;
        public Profile? Profile
        {
            set
            {
                this.profile = value;
                this.OnProfileChanged();
            }
            get => this.profile;
        }

        public event EventHandler<EventArgs>? ProfileChanged;

        protected virtual void OnProfileChanged()
        {
            ProfileChanged?.Invoke(this, new EventArgs());
            UpdateTablet();
            UpdateOutputMode(Profile?.OutputMode);
            outputModeSelector.Enabled = Profile != null;
        }

        public BindableBinding<OutputModeEditor, Profile?> ProfileBinding
        {
            get
            {
                return new BindableBinding<OutputModeEditor, Profile?>(
                    this,
                    c => c.Profile,
                    (c, v) => c.Profile = v,
                    (c, h) => c.ProfileChanged += h,
                    (c, h) => c.ProfileChanged -= h
                );
            }
        }

        private readonly DirectBinding<AbsoluteModeSettings?> absoluteSettingsBinding;
        private Panel editorContainer = new Panel();
        private AbsoluteModeEditor absoluteModeEditor = new AbsoluteModeEditor();
        private PassthroughArtistModeEditor passthroughArtistModeEditor = new PassthroughArtistModeEditor();
        private RelativeModeEditor relativeModeEditor = new RelativeModeEditor();
        private TypeDropDown<IOutputMode> outputModeSelector = new TypeDropDown<IOutputMode> { Width = 300 };
        private Label outputModeUnsupported = new Label { Text = "No supported output mode selected.", TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        private Label tabletUnavailable = new Label { Text = "No tablets were detected or selected.", TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

        public void SetTabletSize(TabletReference tablet)
        {
            RectangleF[]? bounds = tablet.Properties.Specifications.Digitizer is DigitizerSpecifications digitizer
                ? [new RectangleF(0, 0, digitizer.Width, digitizer.Height)]
                : null;

            absoluteModeEditor.tabletAreaEditor.AreaBounds = bounds;
            passthroughArtistModeEditor.tabletAreaEditor.AreaBounds = bounds;
        }

        public void SetDisplaySize(IEnumerable<IDisplay>? displays)
        {
            var bgs = from disp in displays
                      where !(disp is IVirtualScreen)
                      select new RectangleF(disp.Position.X, disp.Position.Y, disp.Width, disp.Height);
            absoluteModeEditor.displayAreaEditor.AreaBounds = bgs;
        }

        private void UpdateOutputMode(PluginSettingStore? store)
        {
            bool showAbsolute = false;
            bool showPassthrough = false;
            bool showRelative = false;

            if (store?.GetTypeInfo<IOutputMode>() is TypeInfo outputMode)
            {
                showAbsolute = outputMode.IsSubclassOf(typeof(AbsoluteOutputMode));
                showPassthrough = outputMode == typeof(LinuxPassthroughArtistMode) || outputMode.IsSubclassOf(typeof(LinuxPassthroughArtistMode));
                showRelative = outputMode.IsSubclassOf(typeof(RelativeOutputMode));
            }

            if (showAbsolute)
                editorContainer.Content = absoluteModeEditor;
            else if (showPassthrough)
                editorContainer.Content = passthroughArtistModeEditor;
            else if (showRelative)
                editorContainer.Content = relativeModeEditor;
            else if (Profile != null)
                editorContainer.Content = outputModeUnsupported;
            else
                editorContainer.Content = tabletUnavailable;

            SyncAbsoluteSettings();
        }

        private void SyncAbsoluteSettings()
        {
            var settings = absoluteSettingsBinding.DataValue;
            absoluteModeEditor.Settings = editorContainer.Content == absoluteModeEditor ? settings : null;
            passthroughArtistModeEditor.Settings = editorContainer.Content == passthroughArtistModeEditor ? settings : null;
        }
    }
}
