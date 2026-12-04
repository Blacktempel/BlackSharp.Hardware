// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA utilization domain values.
    /// </summary>
    internal enum NvidiaUtilizationDomain
    {
        /// <summary>
        /// Identifies the GPU NVIDIA utilization domain option.
        /// </summary>
        Gpu          = 0,

        /// <summary>
        /// Identifies the frame buffer NVIDIA utilization domain option.
        /// </summary>
        FrameBuffer  = 1,

        /// <summary>
        /// Identifies the video engine NVIDIA utilization domain option.
        /// </summary>
        VideoEngine  = 2,

        /// <summary>
        /// Identifies the bus interface NVIDIA utilization domain option.
        /// </summary>
        BusInterface = 3,
    }
}
