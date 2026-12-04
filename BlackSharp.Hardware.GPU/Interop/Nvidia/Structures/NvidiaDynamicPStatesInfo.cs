// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA dynamic P states info data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaDynamicPStatesInfo
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint Version;

        /// <summary>
        /// Carries the flags value exchanged with the native API.
        /// </summary>
        public uint Flags;

        /// <summary>
        /// Stores the known utilizations entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = NvidiaGpuNativeMethods.MaxGpuUsages)]
        public NvidiaDynamicPState[] Utilizations;

        #endregion
    }
}
