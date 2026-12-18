using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace OpenTabletDriver.Plugin.Devices
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    public interface IDeviceHub
    {
        event EventHandler<DevicesChangedEventArgs>? DevicesChanged;

        IEnumerable<IDeviceEndpoint> GetDevices();
    }
}
