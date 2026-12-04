// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA management library memory info data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct NvidiaManagementLibraryMemoryInfo
    {
        #region Fields

        /// <summary>
        /// Carries the total value exchanged with the native API.
        /// </summary>
        public ulong Total;

        /// <summary>
        /// Carries the free value exchanged with the native API.
        /// </summary>
        public ulong Free;

        /// <summary>
        /// Carries the used value exchanged with the native API.
        /// </summary>
        public ulong Used;

        #endregion
    }
}
