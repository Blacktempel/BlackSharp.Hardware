// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel system management frequency domain values.
    /// </summary>
    internal enum IntelSystemManagementFrequencyDomain
    {
        /// <summary>
        /// Identifies the GPU Intel system management frequency domain option.
        /// </summary>
        Gpu     = 0,

        /// <summary>
        /// Identifies the memory Intel system management frequency domain option.
        /// </summary>
        Memory  = 1,

        /// <summary>
        /// Identifies the media Intel system management frequency domain option.
        /// </summary>
        Media   = 2,

        /// <summary>
        /// Indicates that the Intel system management frequency domain value could not be determined.
        /// </summary>
        Unknown = -1,
    }
}
