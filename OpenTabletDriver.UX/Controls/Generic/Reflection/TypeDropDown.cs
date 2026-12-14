using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Eto.Forms;
using OpenTabletDriver.Desktop;

namespace OpenTabletDriver.UX.Controls.Generic.Reflection
{
    public class TypeDropDown<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicConstructors)] T> : DropDown<TypeInfo> where T : class
    {
        public TypeDropDown()
        {
            this.ItemTextBinding = Binding.Property<TypeInfo, string>(t => t.GetFriendlyName());
            this.ItemKeyBinding = Binding.Property<TypeInfo, string>(t => t.FullName!);

            AppInfo.PluginManager.AssembliesChanged += HandleAssembliesChanged;
        }

        public T? ConstructSelectedType()
        {
            return SelectedItem != null ? AppInfo.PluginManager.ConstructObject<T>(SelectedItem.FullName!) : null;
        }

        public void Select(Func<T?, bool> predicate)
        {
            foreach (TypeInfo type in DataStore)
            {
                var obj = AppInfo.PluginManager.ConstructObject<T>(type.FullName!);
                if (predicate(obj))
                {
                    this.SelectedValue = type;
                    break;
                }
            }
        }

        protected override IEnumerable<object> CreateDefaultDataStore()
        {
            var query = from type in AppInfo.PluginManager.GetChildTypes<T>()
                        orderby type.GetFriendlyName()
                        select type;
            return query.ToList();
        }

        private void HandleAssembliesChanged(object? sender, EventArgs e) =>
            Application.Instance.AsyncInvoke(() => this.DataStore = CreateDefaultDataStore());
    }
}
