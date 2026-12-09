// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents the Windows disk performance counter response.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Size = 88)]
    internal unsafe struct DISK_PERFORMANCE
    {
        #region Fields

        /// <summary>
        /// Stores the cumulative number of bytes read.
        /// </summary>
        public long BytesRead;

        /// <summary>
        /// Stores the cumulative number of bytes written.
        /// </summary>
        public long BytesWritten;

        /// <summary>
        /// Stores the cumulative time spent reading in 100-nanosecond units.
        /// </summary>
        public long ReadTime;

        /// <summary>
        /// Stores the cumulative time spent writing in 100-nanosecond units.
        /// </summary>
        public long WriteTime;

        /// <summary>
        /// Stores the cumulative idle time in 100-nanosecond units.
        /// </summary>
        public long IdleTime;

        /// <summary>
        /// Stores the cumulative number of read requests.
        /// </summary>
        public uint ReadCount;

        /// <summary>
        /// Stores the cumulative number of write requests.
        /// </summary>
        public uint WriteCount;

        /// <summary>
        /// Stores the number of queued I/O requests.
        /// </summary>
        public uint QueueDepth;

        /// <summary>
        /// Stores the cumulative number of split I/O requests.
        /// </summary>
        public uint SplitCount;

        /// <summary>
        /// Stores the query time in 100-nanosecond units since January 1, 1601 UTC.
        /// </summary>
        public long QueryTime;

        /// <summary>
        /// Stores the device number in the reporting storage driver's number space.
        /// </summary>
        public uint StorageDeviceNumber;

        /// <summary>
        /// Stores the UTF-16 identifier of the storage driver that supplied the counters.
        /// </summary>
        public fixed ushort StorageManagerName[8];

        #endregion
    }
}
