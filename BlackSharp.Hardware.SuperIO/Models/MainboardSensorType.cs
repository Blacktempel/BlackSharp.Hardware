// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.Models
{
    /// <summary>
    /// Defines the supported mainboard sensor type values.
    /// </summary>
    public enum MainboardSensorType
    {
        /// <summary>
        /// Indicates that the mainboard sensor type value could not be determined.
        /// </summary>
        Unknown     = 0,

        /// <summary>
        /// Identifies the voltage mainboard sensor type option.
        /// </summary>
        Voltage     = 1,

        /// <summary>
        /// Identifies the fan mainboard sensor type option.
        /// </summary>
        Fan         = 2,

        /// <summary>
        /// Identifies the temperature mainboard sensor type option.
        /// </summary>
        Temperature = 3,

        /// <summary>
        /// Identifies the flow mainboard sensor type option.
        /// </summary>
        Flow        = 4,

        /// <summary>
        /// Identifies the power mainboard sensor type option.
        /// </summary>
        Power       = 5,

        /// <summary>
        /// Identifies the current mainboard sensor type option.
        /// </summary>
        Current     = 6,

        /// <summary>
        /// Identifies the other mainboard sensor type option.
        /// </summary>
        Other       = 255,
    }
}
