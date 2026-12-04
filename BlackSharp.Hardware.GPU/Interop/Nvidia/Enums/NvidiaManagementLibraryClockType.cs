// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA management library clock type values.
    /// </summary>
    internal enum NvidiaManagementLibraryClockType
    {
        /// <summary>
        /// Identifies the graphics NVIDIA management library clock type option.
        /// </summary>
        Graphics = 0,

        /// <summary>
        /// Identifies the shader NVIDIA management library clock type option.
        /// </summary>
        Shader   = 1,

        /// <summary>
        /// Identifies the memory NVIDIA management library clock type option.
        /// </summary>
        Memory   = 2,

        /// <summary>
        /// Identifies the video NVIDIA management library clock type option.
        /// </summary>
        Video    = 3,
    }
}
