// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Battery.Models
{
    /// <summary>
    /// Defines the supported battery chemistry values.
    /// </summary>
    public enum BatteryChemistry
    {
        /// <summary>
        /// Indicates that the battery chemistry value could not be determined.
        /// </summary>
        Unknown            = 0,

        /// <summary>
        /// Identifies the lead acid battery chemistry option.
        /// </summary>
        LeadAcid           = 1,

        /// <summary>
        /// Identifies the nickel cadmium battery chemistry option.
        /// </summary>
        NickelCadmium      = 2,

        /// <summary>
        /// Identifies the nickel metal hydride battery chemistry option.
        /// </summary>
        NickelMetalHydride = 3,

        /// <summary>
        /// Identifies the lithium ion battery chemistry option.
        /// </summary>
        LithiumIon         = 4,

        /// <summary>
        /// Identifies the nickel zinc battery chemistry option.
        /// </summary>
        NickelZinc         = 5,

        /// <summary>
        /// Identifies the alkaline manganese battery chemistry option.
        /// </summary>
        AlkalineManganese  = 6,
    }
}
