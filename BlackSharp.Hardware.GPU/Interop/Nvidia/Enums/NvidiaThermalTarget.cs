// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA thermal target values.
    /// </summary>
    internal enum NvidiaThermalTarget
    {
        /// <summary>
        /// Identifies the GPU NVIDIA thermal target option.
        /// </summary>
        Gpu         = 1,

        /// <summary>
        /// Identifies the memory NVIDIA thermal target option.
        /// </summary>
        Memory      = 2,

        /// <summary>
        /// Identifies the power supply NVIDIA thermal target option.
        /// </summary>
        PowerSupply = 4,

        /// <summary>
        /// Identifies the board NVIDIA thermal target option.
        /// </summary>
        Board       = 8,

        /// <summary>
        /// Includes all supported NVIDIA thermal target options.
        /// </summary>
        All         = 15,
    }
}
