// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Defines the supported CPU vendor values.
    /// </summary>
    public enum CPUVendor
    {
        /// <summary>
        /// Indicates that the CPU vendor value could not be determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// Identifies the Intel CPU vendor option.
        /// </summary>
        Intel   = 1,

        /// <summary>
        /// Identifies the AMD CPU vendor option.
        /// </summary>
        Amd     = 2,
    }
}
