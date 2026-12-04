// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA management library utilization data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct NvidiaManagementLibraryUtilization
    {
        #region Fields

        /// <summary>
        /// Carries the GPU value exchanged with the native API.
        /// </summary>
        public uint Gpu;

        /// <summary>
        /// Carries the memory value exchanged with the native API.
        /// </summary>
        public uint Memory;

        #endregion
    }
}
