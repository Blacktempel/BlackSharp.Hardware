// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA power topology data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaPowerTopology
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public int  Version;

        /// <summary>
        /// Defines the expected size of count.
        /// </summary>
        public uint Count;

        /// <summary>
        /// Stores the known entries entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = NvidiaGpuNativeMethods.MaxPowerTopologies)]
        public NvidiaPowerTopologyEntry[] Entries;

        #endregion
    }
}
