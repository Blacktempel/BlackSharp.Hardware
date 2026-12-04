// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA fan coolers status item data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaFanCoolersStatusItem
    {
        #region Fields

        /// <summary>
        /// Carries the cooler ID value exchanged with the native API.
        /// </summary>
        public uint CoolerID;

        /// <summary>
        /// Carries the current RPM value exchanged with the native API.
        /// </summary>
        public uint CurrentRpm;

        /// <summary>
        /// Carries the current min level value exchanged with the native API.
        /// </summary>
        public uint CurrentMinLevel;

        /// <summary>
        /// Carries the current max level value exchanged with the native API.
        /// </summary>
        public uint CurrentMaxLevel;

        /// <summary>
        /// Carries the current level value exchanged with the native API.
        /// </summary>
        public uint CurrentLevel;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8, ArraySubType = UnmanagedType.U4)]
        private readonly uint[] _reserved;

        #endregion
    }
}
