using System.Collections.Generic;

namespace OpenTabletDriver.Plugin.Tablet
{
    public class TabletSpecifications
    {
        /// <summary>
        /// Specifications for the tablet digitizer.
        /// </summary>
        public required DigitizerSpecifications Digitizer { get; init; }

        /// <summary>
        /// Specifications for the tablet's pen.
        /// </summary>
        public required PenSpecifications Pen { get; init; }

        /// <summary>
        /// Specifications for the auxiliary buttons.
        /// </summary>
        public ButtonSpecifications? AuxiliaryButtons { set; get; }

        /// <summary>
        /// Specifications for the mouse buttons.
        /// </summary>
        public ButtonSpecifications? MouseButtons { set; get; }

        /// <summary>
        /// Specifications for the wheels.
        /// </summary>
        public List<WheelSpecifications>? Wheels { get; set; }

        /// <summary>
        /// Specifications for the strips.
        /// </summary>
        public List<AnalogSpecifications>? Strips { set; get; }

        /// <summary>
        /// Specifications for the touch digitizer.
        /// </summary>
        public DigitizerSpecifications? Touch { set; get; }
    }
}
