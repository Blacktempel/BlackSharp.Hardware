// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA fan cooler control data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaFanCoolerControl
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
        /// Defines the expected size of count.
        /// </summary>
        public uint           Count;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8, ArraySubType = UnmanagedType.U4)]
        public uint[] Reserved;

        /// <summary>
        /// Stores the known items entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = NvidiaGpuNativeMethods.MaxFanCoolers)]
        public NvidiaFanCoolerControlItem[] Items;

        #endregion
    }
}
