// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Partitions
{
    /// <summary>
    /// Defines disk partition style values.
    /// </summary>
    public enum DiskPartitionStyle
    {
        /// <summary>
        /// Identifies the mbr disk partition style option.
        /// </summary>
        Mbr = 0,

        /// <summary>
        /// Identifies the gpt disk partition style option.
        /// </summary>
        Gpt = 1,

        /// <summary>
        /// Identifies the raw disk partition style option.
        /// </summary>
        Raw = 2,

        /// <summary>
        /// Identifies a partition whose disk-label style is not available from the platform metadata.
        /// </summary>
        Unknown = 3
    }
}
