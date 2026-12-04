// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA management library device handle data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct NvidiaManagementLibraryDeviceHandle
    {
        #region Fields

        /// <summary>
        /// Carries the pointer value exchanged with the native API.
        /// </summary>
        private readonly IntPtr _pointer;

        #endregion
    }
}
