// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT LOGICAL DEVICE INFO V 4 data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct HPT_LOGICAL_DEVICE_INFO_V4
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint Size;

        /// <summary>
        /// Carries the revision value exchanged with the native API.
        /// </summary>
        public byte   Revision;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 7)]
        public byte[] Reserved;

        /// <summary>
        /// Carries the type value exchanged with the native API.
        /// </summary>
        public byte Type;

        /// <summary>
        /// Carries the cache policy value exchanged with the native API.
        /// </summary>
        public byte CachePolicy;

        /// <summary>
        /// Carries the V bus ID value exchanged with the native API.
        /// </summary>
        public byte VBusID;

        /// <summary>
        /// Carries the target ID value exchanged with the native API.
        /// </summary>
        public byte TargetID;

        /// <summary>
        /// Carries the capacity value exchanged with the native API.
        /// </summary>
        public ulong Capacity;

        /// <summary>
        /// Carries the parent array value exchanged with the native API.
        /// </summary>
        public uint ParentArray;

        /// <summary>
        /// Carries the total I os value exchanged with the native API.
        /// </summary>
        public uint TotalIOs;

        /// <summary>
        /// Carries the total M bs value exchanged with the native API.
        /// </summary>
        public uint TotalMBs;

        /// <summary>
        /// Carries the I/O per sec value exchanged with the native API.
        /// </summary>
        public uint IoPerSec;

        /// <summary>
        /// Carries the mb per sec value exchanged with the native API.
        /// </summary>
        public uint MbPerSec;

        /// <summary>
        /// Carries the device value exchanged with the native API.
        /// </summary>
        public HPT_DEVICE_INFO_V2 Device;

        #endregion
    }
}
