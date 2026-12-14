using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Eto.Forms;
using OpenTabletDriver.Desktop;

namespace OpenTabletDriver.UX.Controls.Generic.Reflection
{
    public class TypeListBox<T> : ListBox<TypeInfo> where T : class
    {
        public TypeListBox()
        {
            this.ItemTextBinding = Binding.Property<TypeInfo, string>(t => t.GetFriendlyName());
            this.ItemKeyBinding = Binding.Property<TypeInfo, string>(t => t.FullName!);

            AppInfo.PluginManager.AssembliesChanged += HandleAssembliesChanged;
            // Manual update of the DataStore seems to be required, however it isn't on DropDown. Bug?
            this.DataStore = CreateDefaultDataStore();
        }

        protected override IEnumerable<object> CreateDefaultDataStore()
        {
            var query = from type in AppInfo.PluginManager.GetChildTypes<T>()
                        orderby type.GetFriendlyName()
                        select type;
            return query.ToList();
        }

        private void HandleAssembliesChanged(object? sender, EventArgs e) => Application.Instance.AsyncInvoke(() => this.DataStore = CreateDefaultDataStore());
    }
}
