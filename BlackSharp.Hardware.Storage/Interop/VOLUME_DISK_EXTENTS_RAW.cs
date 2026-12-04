// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents VOLUME DISK EXTENTS RAW data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct VOLUME_DISK_EXTENTS_RAW
    {
        #region Fields

        /// <summary>
        /// Carries the number of disk extents value exchanged with the native API.
        /// </summary>
        public uint              NumberOfDiskExtents;

        /// <summary>
        /// Stores the known first extent entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
        public DISK_EXTENT_RAW[] FirstExtent;

        #endregion
    }
}
