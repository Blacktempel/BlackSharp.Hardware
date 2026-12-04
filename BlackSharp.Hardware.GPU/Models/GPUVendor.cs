// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Defines the supported GPU vendor values.
    /// </summary>
    public enum GPUVendor
    {
        /// <summary>
        /// Indicates that the GPU vendor value could not be determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// Identifies the NVIDIA GPU vendor option.
        /// </summary>
        NVIDIA  = 1,

        /// <summary>
        /// Identifies the AMD GPU vendor option.
        /// </summary>
        AMD     = 2,

        /// <summary>
        /// Identifies the Intel GPU vendor option.
        /// </summary>
        Intel   = 3,
    }
}
