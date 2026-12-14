using System;
using System.Diagnostics.CodeAnalysis;

namespace OpenTabletDriver.Plugin.Attributes
{
    [AttributeUsage(AttributeTargets.Class)]
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    public class DeviceHubAttribute : Attribute
    {
    }
}
