using System;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Desktop.Binding
{
    public class BindingState : IDisposable
    {
        public IBinding? Binding { set; get; }

        protected bool PreviousState { set; get; }

        public bool RequiresPenPressure { set; get; } // "drag bindings"

        public virtual void Invoke(TabletReference tablet, IDeviceReport report, bool newState)
        {
            // Check if drag binding is needed or unnecessary
            // NOTE: report _must_ include pressure to work properly
            bool pressureThresholdIsMetOrUnneeded =
                !RequiresPenPressure || (RequiresPenPressure && report is ITabletReport { Pressure: > 0 });

            if (Binding is IStateBinding stateBinding)
            {
                if (newState && !PreviousState)
                {
                    if (pressureThresholdIsMetOrUnneeded)
                        stateBinding.Press(tablet, report);
                }
                else if (!newState && PreviousState)
                    stateBinding.Release(tablet, report);
            }

            if (!newState || pressureThresholdIsMetOrUnneeded) // don't update state to true without threshold
                PreviousState = newState;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private bool _isDisposed;

        protected virtual void Dispose(bool disposing)
        {
            if (_isDisposed) return;

            if (disposing && Binding is IDisposable disposable)
                disposable.Dispose();

            _isDisposed = true;
        }
    }
}
