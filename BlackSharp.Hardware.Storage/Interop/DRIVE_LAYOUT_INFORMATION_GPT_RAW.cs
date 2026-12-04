// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents DRIVE LAYOUT INFORMATION GPT RAW data exchanged with the underlying platform.
    /// </summary>
    public struct DRIVE_LAYOUT_INFORMATION_GPT_RAW
    {
        #region Fields

        /// <summary>
        /// Carries the disk ID value exchanged with the native API.
        /// </summary>
        public Guid DiskID;

        /// <summary>
        /// Defines the byte offset used to locate starting usable offset in the native payload.
        /// </summary>
        public long StartingUsableOffset;

        /// <summary>
        /// Defines the expected size of usable length.
        /// </summary>
        public long UsableLength;

        /// <summary>
        /// Defines the expected size of max partition count.
        /// </summary>
        public uint MaxPartitionCount;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        public uint Reserved;

        #endregion
    }
}
