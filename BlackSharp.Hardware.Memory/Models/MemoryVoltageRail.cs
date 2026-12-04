// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Defines the supported memory voltage rail values.
    /// </summary>
    public enum MemoryVoltageRail
    {
        /// <summary>
        /// Indicates that the memory voltage rail value could not be determined.
        /// </summary>
        Unknown          = 0,

        /// <summary>
        /// Identifies the VDD memory voltage rail option.
        /// </summary>
        VDD              = 1,

        /// <summary>
        /// Identifies the VDDQ memory voltage rail option.
        /// </summary>
        VDDQ             = 2,

        /// <summary>
        /// Identifies the VPP memory voltage rail option.
        /// </summary>
        VPP              = 3,

        /// <summary>
        /// Identifies the VDDP memory voltage rail option.
        /// </summary>
        VDDP             = 4,

        /// <summary>
        /// Identifies the memory controller memory voltage rail option.
        /// </summary>
        MemoryController = 5,

        /// <summary>
        /// Identifies the VDD1 memory voltage rail option.
        /// </summary>
        VDD1             = 6,

        /// <summary>
        /// Identifies the VDD2H memory voltage rail option.
        /// </summary>
        VDD2H            = 7,

        /// <summary>
        /// Identifies the VDD2L memory voltage rail option.
        /// </summary>
        VDD2L            = 8,

        /// <summary>
        /// Identifies the VDD2 memory voltage rail option.
        /// </summary>
        VDD2             = 9,
    }
}
