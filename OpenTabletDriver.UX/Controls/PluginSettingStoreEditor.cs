using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Eto.Forms;
using OpenTabletDriver.Desktop.Reflection;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Attributes;
using OpenTabletDriver.UX.Controls.Generic;

namespace OpenTabletDriver.UX.Controls
{
    public class PluginSettingStoreEditor<TSource> : Panel
    {
        public PluginSettingStoreEditor()
        {
            this.Content = layout = new StackLayout
            {
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Spacing = 5
            };
        }

        private StackLayout layout;

        private PluginSettingStore? store;
        public PluginSettingStore? Store
        {
            set
            {
                this.store = value;
                this.OnStoreChanged();
            }
            get => this.store;
        }

        public event EventHandler<EventArgs>? StoreChanged;

        public void ResizeLayoutItems()
        {
            foreach (var layoutItem in layout.Items)
            {
                if (layoutItem.Control is Group groupControl && groupControl.Content != null)
                {
                    groupControl.Content.Width = this.Parent.Size.Width / 2;
                }
            }
        }

        protected virtual void OnStoreChanged()
        {
            StoreChanged?.Invoke(this, new EventArgs());

            layout.Items.Clear();
            if (Store != null)
            {
                foreach (var control in GetHeaderControlsForStore(Store).Concat(GetControlsForStore(Store)))
                {
                    layout.Items.Add(control);
                }
            }
        }

        public BindableBinding<PluginSettingStoreEditor<TSource>, PluginSettingStore?> StoreBinding
        {
            get
            {
                return new BindableBinding<PluginSettingStoreEditor<TSource>, PluginSettingStore?>(
                    this,
                    c => c.Store,
                    (c, v) => c.Store = v,
                    (c, h) => c.StoreChanged += h,
                    (c, h) => c.StoreChanged -= h
                );
            }
        }

        protected virtual IEnumerable<Control> GetHeaderControlsForStore(PluginSettingStore store)
        {
            return Array.Empty<Control>();
        }

        private IEnumerable<Control> GetControlsForStore(PluginSettingStore store)
        {
            var type = store.GetTypeInfo<TSource>();

            if (type != null)
            {
                var width = int.Max(240, this.Parent.Size.Width / 2);
                return GetControlsForType(store, type, width);
            }
            else
            {
                var isStorePathNull = store.Path == null ? "(store path is null)" : "";
                Log.Write("PluginSettingStoreEditor", $"Failed to get type info. {isStorePathNull}", LogLevel.Error);
            }

            return Array.Empty<Control>();
        }

        private static IEnumerable<Control> GetControlsForType(PluginSettingStore store, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicFields)] Type type, int width)
        {
            var properties = from property in type.GetProperties()
                             let attrs = property.GetCustomAttributes(true)
                             where attrs.Any(a => a is PropertyAttribute)
                             select property;

            foreach (var property in properties)
                yield return GeneratedControls.GetControlForProperty(store, property, type, width);
        }
    }
}
