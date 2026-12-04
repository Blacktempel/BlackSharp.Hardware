// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT LOGICAL DEVICE INFO V 2 data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct HPT_LOGICAL_DEVICE_INFO_V2
    {
        #region Fields

        /// <summary>
        /// Carries the type value exchanged with the native API.
        /// </summary>
        public byte   Type;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
        public byte[] Reserved;

        /// <summary>
        /// Carries the capacity value exchanged with the native API.
        /// </summary>
        public ulong Capacity;

        /// <summary>
        /// Carries the parent array value exchanged with the native API.
        /// </summary>
        public uint ParentArray;

        /// <summary>
        /// Carries the device value exchanged with the native API.
        /// </summary>
        public HPT_DEVICE_INFO Device;

        #endregion
    }
}
