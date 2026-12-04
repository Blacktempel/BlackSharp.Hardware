// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel control frequency domain values.
    /// </summary>
    internal enum IntelControlFrequencyDomain
    {
        /// <summary>
        /// Identifies the GPU Intel control frequency domain option.
        /// </summary>
        Gpu    = 0,

        /// <summary>
        /// Identifies the memory Intel control frequency domain option.
        /// </summary>
        Memory = 1,

        /// <summary>
        /// Identifies the media Intel control frequency domain option.
        /// </summary>
        Media  = 2,
    }
}
