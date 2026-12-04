// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA GPU public clock ID values.
    /// </summary>
    internal enum NvidiaGpuPublicClockID
    {
        /// <summary>
        /// Identifies the graphics NVIDIA GPU public clock ID option.
        /// </summary>
        Graphics  = 0,

        /// <summary>
        /// Identifies the memory NVIDIA GPU public clock ID option.
        /// </summary>
        Memory    = 4,

        /// <summary>
        /// Identifies the processor NVIDIA GPU public clock ID option.
        /// </summary>
        Processor = 7,

        /// <summary>
        /// Identifies the video NVIDIA GPU public clock ID option.
        /// </summary>
        Video     = 8,
    }
}
