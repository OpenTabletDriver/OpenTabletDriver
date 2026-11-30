namespace OpenTabletDriver.Plugin.Tablet
{
    /// <summary>
    /// The base interface for a device report.
    /// </summary>
    public interface IDeviceReport
    {
        /// <summary>
        /// The associated raw bytes with the device report.
        /// </summary>
        byte[] Raw { set; get; }
    }
}
