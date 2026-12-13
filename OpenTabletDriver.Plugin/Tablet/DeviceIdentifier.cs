using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json.Serialization;

namespace OpenTabletDriver.Plugin.Tablet
{
    public class DeviceIdentifier : IJsonOnDeserialized
    {
        /// <summary>
        /// The Vendor ID of the device.
        /// </summary>
        [Required(ErrorMessage = $"{nameof(VendorID)} identifier must be defined")]
        [Range(0, 0xFFFF)]
        public int VendorID { set; get; }

        /// <summary>
        /// The Product ID of the device.
        /// </summary>
        [Required(ErrorMessage = $"{nameof(ProductID)} identifier must be defined")]
        [Range(0, 0xFFFF)]
        public int ProductID { set; get; }

        /// <summary>
        /// The maximum input report length reported by the device.
        /// </summary>
        public uint? InputReportLength { set; get; }

        /// <summary>
        /// The maximum output report length reported by the device.
        /// </summary>
        public uint? OutputReportLength { set; get; }

        /// <summary>
        /// The maximum feature report length reported by the device.
        /// </summary>
        public uint? FeatureReportLength { set; get; }

        /// <summary>
        /// The device report parser used by the detected device.
        /// </summary>
        [RegularExpression(@"^([A-Za-z]+\w*)(\.[A-Za-z]+\w*)+$", ErrorMessage = $"{nameof(ReportParser)} for identifier must match regular expression")]
        public string ReportParser { set; get; } = typeof(PassthroughReportParser).FullName ?? string.Empty;

        /// <summary>
        /// The feature report sent to initialize tablet functions.
        /// </summary>
        public List<byte[]>? FeatureInitReport { set; get; }

        /// <summary>
        /// The output report sent to initialize tablet functions.
        /// </summary>
        public List<byte[]>? OutputInitReport { set; get; }

        /// <summary>
        /// Device strings to match against, used for identification.
        /// </summary>
        /// <typeparam name="byte">The index to query</typeparam>
        /// <typeparam name="string">The value to match to the queried index</typeparam>
        public Dictionary<byte, string>? DeviceStrings { set; get; }

        /// <summary>
        /// Device strings to query to initialize device endpoints.
        /// </summary>
        public List<byte>? InitializationStrings { set; get; }

        /// <summary>
        /// Arbitrary devices attributes
        /// </summary>
        public Dictionary<string, string>? Attributes { set; get; }

        // intern some strings to reduce permanent memory usage
        #region Implementation of IJsonOnDeserialized

        /// <inheritdoc />
        public void OnDeserialized()
        {
            ReportParser = string.Intern(ReportParser);
            Attributes = Attributes?.ToDictionary(x => string.Intern(x.Key), x => string.Intern(x.Value));
        }

        #endregion
    }
}
