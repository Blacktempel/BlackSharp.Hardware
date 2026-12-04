// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents PARTITION INFORMATION EX RAW data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Explicit)]
    public struct PARTITION_INFORMATION_EX_RAW
    {
        #region Fields

        /// <summary>
        /// Carries the partition style value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public int                             PartitionStyle;

        /// <summary>
        /// Defines the byte offset used to locate starting offset in the native payload.
        /// </summary>
        [FieldOffset(8)]
        public long                            StartingOffset;

        /// <summary>
        /// Defines the expected size of partition length.
        /// </summary>
        [FieldOffset(16)]
        public long                            PartitionLength;

        /// <summary>
        /// Carries the partition number value exchanged with the native API.
        /// </summary>
        [FieldOffset(24)]
        public uint                            PartitionNumber;

        /// <summary>
        /// Carries the rewrite partition value exchanged with the native API.
        /// </summary>
        [FieldOffset(28)]
        public byte                            RewritePartition;

        /// <summary>
        /// Carries the is service partition value exchanged with the native API.
        /// </summary>
        [FieldOffset(29)]
        public byte                            IsServicePartition;

        /// <summary>
        /// Carries the layout value exchanged with the native API.
        /// </summary>
        [FieldOffset(32)]
        public PARTITION_INFORMATION_UNION_RAW Layout;

        #endregion
    }
}
