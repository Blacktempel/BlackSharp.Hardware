// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Enums
{
    /// <summary>
    /// Defines the supported fan control mode values.
    /// </summary>
    public enum FanControlMode
    {
        /// <summary>
        /// Indicates that the fan control mode value could not be determined.
        /// </summary>
        Unknown    = 0,

        /// <summary>
        /// Identifies the automatic fan control mode option.
        /// </summary>
        Automatic  = 1,

        /// <summary>
        /// Identifies the curve fan control mode option.
        /// </summary>
        Curve      = 2,

        /// <summary>
        /// Identifies the manual duty fan control mode option.
        /// </summary>
        ManualDuty = 3,

        /// <summary>
        /// Identifies the off fan control mode option.
        /// </summary>
        Off        = 4,
    }
}
