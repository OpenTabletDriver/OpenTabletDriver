using System;
using System.Numerics;
using Eto.Drawing;
using Eto.Forms;
using OpenTabletDriver.Desktop.Profiles;
using OpenTabletDriver.UX.Controls.Generic;
using OpenTabletDriver.UX.Controls.Utilities;

namespace OpenTabletDriver.UX.Controls.Output
{
    public class PassthroughArtistModeEditor : Panel
    {
        public PassthroughArtistModeEditor()
        {
            this.Content = new StackLayout
            {
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Spacing = 5,
                Items =
                {
                    new StackLayoutItem
                    {
                        Control = new Group
                        {
                            Text = "Display",
                            Content = new Panel
                            {
                                Padding = new Padding(5),
                                Content = new Label
                                {
                                    Text = "Display mapping is handled by your Wayland compositor (e.g., KDE System Settings \u2192 Drawing Tablet). Configure optional tablet active area cropping or rotation below.",
                                    Wrap = WrapMode.Word,
                                }
                            }
                        }
                    },
                    new StackLayoutItem
                    {
                        Expand = true,
                        Control = new Group
                        {
                            Text = "Tablet",
                            Content = tabletAreaEditor = new TabletAreaEditor
                            {
                                InvalidForegroundError = "Invalid tablet area.",
                                Unit = "mm"
                            }
                        }
                    }
                }
            };

            tabletAreaEditor.DisableAspectRatioLock();

            tabletAreaEditor.ContextMenu.Items.GetSubmenu("Resize").Items.AddRange(
                [
                    new ActionCommand
                    {
                        MenuText = "Full area",
                        Action = () =>
                        {
                            if (tabletAreaEditor.FullAreaBounds is not { } fullBounds || tabletAreaEditor.Area is not { } area)
                                return;

                            var tabletSize = new Vector2(fullBounds.Width, fullBounds.Height);
                            var largestArea = AbsoluteModeEditor.GetLargestRectInRotatedRect(tabletSize, area.Rotation);
                            area.Y = fullBounds.Center.Y;
                            area.X = fullBounds.Center.X;
                            area.Width = largestArea.X;
                            area.Height = largestArea.Y;
                        }
                    },
                    new ActionCommand
                    {
                        MenuText = "Quarter area",
                        Action = () =>
                        {
                            if (tabletAreaEditor.FullAreaBounds is not { } fullBounds || tabletAreaEditor.Area is not { } area)
                                return;

                            var tabletSize = new Vector2(fullBounds.Width, fullBounds.Height);
                            var largestArea = AbsoluteModeEditor.GetLargestRectInRotatedRect(tabletSize, area.Rotation);
                            area.Y = fullBounds.Center.Y;
                            area.X = fullBounds.Center.X;
                            area.Width = largestArea.X / 2;
                            area.Height = largestArea.Y / 2;
                        }
                    }
                ]
            );

            tabletAreaEditor.AreaBinding.Bind(SettingsBinding.Child(c => c!.Tablet)!);
            tabletAreaEditor.LockToUsableAreaBinding.Bind(App.Current, c => c.Settings.LockUsableAreaTablet);
            tabletAreaEditor.AreaClippingBinding.Bind(SettingsBinding.Child(c => c!.EnableClipping));
            tabletAreaEditor.IgnoreOutsideAreaBinding.Bind(SettingsBinding.Child(c => c!.EnableAreaLimiting));

            var tabletWidth = SettingsBinding.Child(c => c!.Tablet.Width);
            var tabletHeight = SettingsBinding.Child(c => c!.Tablet.Height);
            var tabletX = SettingsBinding.Child(c => c!.Tablet.X);
            var tabletY = SettingsBinding.Child(c => c!.Tablet.Y);
            tabletWidth.DataValueChanged += HandleTabletAreaConstraint;
            tabletHeight.DataValueChanged += HandleTabletAreaConstraint;
            tabletX.DataValueChanged += HandleTabletAreaConstraint;
            tabletY.DataValueChanged += HandleTabletAreaConstraint;

            tabletAreaEditor.LockToUsableAreaChanged += HandleTabletAreaConstraint;
        }

        internal TabletAreaEditor tabletAreaEditor;

        private bool handlingForcedConstraint;
        private bool handlingSettingsChanging;

        private AbsoluteModeSettings? settings;
        public AbsoluteModeSettings? Settings
        {
            set
            {
                this.settings = value;
                this.OnSettingsChanged();
            }
            get => this.settings;
        }

        public event EventHandler<EventArgs>? SettingsChanged;

        protected virtual void OnSettingsChanged()
        {
            handlingSettingsChanging = true;
            SettingsChanged?.Invoke(this, EventArgs.Empty);
            handlingSettingsChanging = false;
        }

        public BindableBinding<PassthroughArtistModeEditor, AbsoluteModeSettings?> SettingsBinding
        {
            get
            {
                return new BindableBinding<PassthroughArtistModeEditor, AbsoluteModeSettings?>(
                    this,
                    c => c.Settings,
                    (c, v) => c.Settings = v,
                    (c, h) => c.SettingsChanged += h,
                    (c, h) => c.SettingsChanged -= h
                );
            }
        }

        private void HandleTabletAreaConstraint(object? sender, EventArgs args)
        {
            var display = tabletAreaEditor.Display;
            if (!handlingForcedConstraint && !handlingSettingsChanging && display.LockToUsableArea && display.Area != null && display.FullAreaBounds.HasValue)
            {
                handlingForcedConstraint = true;
                AbsoluteModeEditor.ApplyAreaConstraint(display);
                handlingForcedConstraint = false;
            }
        }
    }
}
