// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents DRIVE LAYOUT INFORMATION EX RAW data exchanged with the underlying platform.
    /// </summary>
    public struct DRIVE_LAYOUT_INFORMATION_EX_RAW
    {
        #region Fields

        /// <summary>
        /// Carries the partition style value exchanged with the native API.
        /// </summary>
        public uint PartitionStyle;

        /// <summary>
        /// Defines the expected size of partition count.
        /// </summary>
        public uint PartitionCount;

        /// <summary>
        /// Carries the layout value exchanged with the native API.
        /// </summary>
        public DRIVE_LAYOUT_INFORMATION_UNION_RAW Layout;

        /// <summary>
        /// Carries the partition information value exchanged with the native API.
        /// </summary>
        public PARTITION_INFORMATION_EX_RAW PartitionInformation;

        #endregion
    }
}
