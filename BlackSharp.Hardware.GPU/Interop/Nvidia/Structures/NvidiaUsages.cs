// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA usages data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaUsages
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint           Version;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        private readonly uint _reserved;

        /// <summary>
        /// Stores the known entries entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = NvidiaGpuNativeMethods.MaxGpuUsages)]
        public NvidiaUsagesEntry[] Entries;

        #endregion
    }
}
