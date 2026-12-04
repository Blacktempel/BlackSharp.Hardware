// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Enums
{
    /// <summary>
    /// Defines the supported thermal sensor status values.
    /// </summary>
    public enum ThermalSensorStatus
    {
        /// <summary>
        /// Identifies the good thermal sensor status option.
        /// </summary>
        Good                   = 0,

        /// <summary>
        /// Identifies the above high limit thermal sensor status option.
        /// </summary>
        AboveHighLimit         = 1,

        /// <summary>
        /// Identifies the below low limit thermal sensor status option.
        /// </summary>
        BelowLowLimit          = 2,

        /// <summary>
        /// Identifies the above critical high limit thermal sensor status option.
        /// </summary>
        AboveCriticalHighLimit = 3,

        /// <summary>
        /// Identifies the below critical low limit thermal sensor status option.
        /// </summary>
        BelowCriticalLowLimit  = 4,
    }
}
