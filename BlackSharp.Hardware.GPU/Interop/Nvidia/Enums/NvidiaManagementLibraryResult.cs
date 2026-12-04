// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA management library result values.
    /// </summary>
    internal enum NvidiaManagementLibraryResult
    {
        /// <summary>
        /// Identifies the success NVIDIA management library result option.
        /// </summary>
        Success = 0,

        /// <summary>
        /// Indicates that the process-wide NVML session is no longer initialized.
        /// </summary>
        Uninitialized = 1,

        /// <summary>
        /// Indicates that the NVIDIA driver is not currently loaded.
        /// </summary>
        DriverNotLoaded = 9,

        /// <summary>
        /// Indicates that the target GPU is no longer accessible.
        /// </summary>
        GpuIsLost = 15,
    }
}
