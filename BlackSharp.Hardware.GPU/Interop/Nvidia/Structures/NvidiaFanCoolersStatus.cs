// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA fan coolers status data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaFanCoolersStatus
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint            Version;

        /// <summary>
        /// Defines the expected size of count.
        /// </summary>
        public uint            Count;

        /// <summary>
        /// Carries the reserved 1 value exchanged with the native API.
        /// </summary>
        private readonly ulong _reserved1;

        /// <summary>
        /// Carries the reserved 2 value exchanged with the native API.
        /// </summary>
        private readonly ulong _reserved2;

        /// <summary>
        /// Carries the reserved 3 value exchanged with the native API.
        /// </summary>
        private readonly ulong _reserved3;

        /// <summary>
        /// Carries the reserved 4 value exchanged with the native API.
        /// </summary>
        private readonly ulong _reserved4;

        /// <summary>
        /// Stores the known items entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = NvidiaGpuNativeMethods.MaxFanCoolers)]
        public NvidiaFanCoolersStatusItem[] Items;

        #endregion
    }
}
