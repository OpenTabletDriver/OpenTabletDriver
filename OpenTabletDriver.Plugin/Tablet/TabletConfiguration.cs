using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json.Serialization;

namespace OpenTabletDriver.Plugin.Tablet
{
    /// <summary>
    /// Specifications and identifiers for a full tablet configuration
    /// </summary>
    public class TabletConfiguration : IJsonOnDeserialized
    {
        /// <summary>
        /// The tablet's name.
        /// </summary>
        public required string Name { set; get; } = string.Empty;

        /// <summary>
        /// The tablet's specifications.
        /// </summary>
        public required TabletSpecifications Specifications { set; get; }

        /// <summary>
        /// The digitizer device identifier.
        /// </summary>
        [MinLength(1, ErrorMessage = "Requires at least 1 identifier")]
        public required List<DeviceIdentifier> DigitizerIdentifiers { set; get; }

        /// <summary>
        /// The auxiliary device identifier.
        /// </summary>
        public List<DeviceIdentifier>? AuxiliaryDeviceIdentifiers { set; get; }

        /// <summary>
        /// Other information about the tablet that can be used in tools or other applications.
        /// </summary>
        public Dictionary<string, string>? Attributes { set; get; }

        #region Legacy Properties

        // ReSharper disable twice IdentifierTypo
        private List<DeviceIdentifier>? _auxilaryDeviceIdentifiers;

        [Obsolete(Globals.LegacyTabletConfigurationProperty)]
        [JsonIgnore]
        public List<DeviceIdentifier>? AuxilaryDeviceIdentifiers
        {
            set => _auxilaryDeviceIdentifiers = AuxiliaryDeviceIdentifiers = value;
            get => AuxiliaryDeviceIdentifiers;
        }

        // hack which allows us to deserialize the object for backwards compatibility, but not emit it in serialization
#pragma warning disable CS0618 // Type or member is obsolete
        [JsonPropertyName(nameof(AuxilaryDeviceIdentifiers))]
        private List<DeviceIdentifier>? AuxilaryDeviceIdentifiers2
        {
            set => AuxilaryDeviceIdentifiers = value;
        }
#pragma warning restore CS0618 // Type or member is obsolete

        public bool HasLegacyProperties()
        {
            return _auxilaryDeviceIdentifiers is { Count: > 0 };
        }

        #endregion

        #region Implementation of IJsonOnDeserialized

        /// <inheritdoc />
        public void OnDeserialized()
        {
            Attributes = Attributes?.ToDictionary(x => string.Intern(x.Key), x => string.Intern(x.Value));
        }

        #endregion
    }
}
