using System.Text.Json.Serialization;

namespace OpenTabletDriver.Plugin.Tablet
{
    public class DigitizerSpecifications
    {
        /// <summary>
        /// The width of the digitizer in millimeters.
        /// </summary>
        [JsonIgnore]
        public float Width
        {
            set => WidthAsDecimal = (decimal)value;
            get => (float)WidthAsDecimal;
        }

        /// <summary>
        /// Width decoded as `decimal` type
        ///
        /// TODO: On API bump, make 'Width' decimal type instead?
        /// </summary>
        [JsonPropertyName(nameof(Width))]
        public required decimal WidthAsDecimal { set; get; }

        /// <summary>
        /// The height of the digitizer in millimeters.
        /// </summary>
        [JsonIgnore]
        public float Height
        {
            set => HeightAsDecimal = (decimal)value;
            get => (float)HeightAsDecimal;
        }

        /// <summary>
        /// Height decoded as `decimal` type
        ///
        /// TODO: On API bump, make 'Height' decimal type instead?
        /// </summary>
        [JsonPropertyName(nameof(Height))]
        public required decimal HeightAsDecimal { set; get; }

        /// <summary>
        /// The maximum X coordinate for the digitizer.
        /// </summary>
        public required float MaxX { set; get; }

        /// <summary>
        /// The maximum Y coordinate for the digitizer.
        /// </summary>
        public required float MaxY { set; get; }
    }
}
