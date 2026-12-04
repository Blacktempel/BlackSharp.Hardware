// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA power topology domain values.
    /// </summary>
    internal enum NvidiaPowerTopologyDomain : uint
    {
        /// <summary>
        /// Identifies the GPU NVIDIA power topology domain option.
        /// </summary>
        Gpu   = 0,

        /// <summary>
        /// Identifies the board NVIDIA power topology domain option.
        /// </summary>
        Board = 1,
    }
}
