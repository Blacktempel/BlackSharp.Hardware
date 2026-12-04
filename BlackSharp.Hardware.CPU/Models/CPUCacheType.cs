// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Defines the supported CPU cache type values.
    /// </summary>
    public enum CPUCacheType
    {
        /// <summary>
        /// Indicates that the CPU cache type value could not be determined.
        /// </summary>
        Unknown     = 0,

        /// <summary>
        /// Identifies the data CPU cache type option.
        /// </summary>
        Data        = 1,

        /// <summary>
        /// Identifies the instruction CPU cache type option.
        /// </summary>
        Instruction = 2,

        /// <summary>
        /// Identifies the unified CPU cache type option.
        /// </summary>
        Unified     = 3,
    }
}
