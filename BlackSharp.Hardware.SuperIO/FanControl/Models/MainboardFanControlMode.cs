// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.FanControl.Models
{
    /// <summary>
    /// Defines the supported mainboard fan control mode values.
    /// </summary>
    public enum MainboardFanControlMode
    {
        /// <summary>
        /// Indicates that the mainboard fan control mode value could not be determined.
        /// </summary>
        Unknown              = 0,

        /// <summary>
        /// Identifies the manual duty mainboard fan control mode option.
        /// </summary>
        ManualDuty           = 1,

        /// <summary>
        /// Identifies the automatic temperature mainboard fan control mode option.
        /// </summary>
        AutomaticTemperature = 2,

        /// <summary>
        /// Identifies the automatic speed mainboard fan control mode option.
        /// </summary>
        AutomaticSpeed       = 3,

        /// <summary>
        /// Identifies the SMART fan III mainboard fan control mode option.
        /// </summary>
        SmartFanIII          = 4,

        /// <summary>
        /// Identifies the SMART fan IV mainboard fan control mode option.
        /// </summary>
        SmartFanIV           = 5,

        /// <summary>
        /// Identifies the off mainboard fan control mode option.
        /// </summary>
        Off                  = 6,
    }
}
