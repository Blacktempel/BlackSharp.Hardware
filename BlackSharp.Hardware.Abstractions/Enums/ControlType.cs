// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Enums
{
    /// <summary>
    /// Defines the supported control type values.
    /// </summary>
    public enum ControlType
    {
        /// <summary>
        /// Indicates that the control type value could not be determined.
        /// </summary>
        Unknown           = 0,

        /// <summary>
        /// Identifies the brightness control type option.
        /// </summary>
        Brightness        = 1,

        /// <summary>
        /// Identifies the clock control type option.
        /// </summary>
        Clock             = 2,

        /// <summary>
        /// Identifies the fan control type option.
        /// </summary>
        Fan               = 3,

        /// <summary>
        /// Identifies the power limit control type option.
        /// </summary>
        PowerLimit        = 4,

        /// <summary>
        /// Identifies the pump control type option.
        /// </summary>
        Pump              = 5,

        /// <summary>
        /// Identifies the temperature target control type option.
        /// </summary>
        TemperatureTarget = 6,

        /// <summary>
        /// Identifies the voltage control type option.
        /// </summary>
        Voltage           = 7,

        /// <summary>
        /// Identifies the other control type option.
        /// </summary>
        Other             = 255,
    }
}
