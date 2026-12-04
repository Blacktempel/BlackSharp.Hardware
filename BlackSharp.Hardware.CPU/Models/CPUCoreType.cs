// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Defines the supported CPU core type values.
    /// </summary>
    public enum CPUCoreType : byte
    {
        /// <summary>
        /// Indicates that the CPU core type value could not be determined.
        /// </summary>
        Unknown     = 0x00,

        /// <summary>
        /// Identifies the efficiency CPU core type option.
        /// </summary>
        Efficiency  = 0x20,

        /// <summary>
        /// Identifies the performance CPU core type option.
        /// </summary>
        Performance = 0x40,
    }
}
