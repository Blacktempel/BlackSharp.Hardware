// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents DISK EXTENT RAW data exchanged with the underlying platform.
    /// </summary>
    public struct DISK_EXTENT_RAW
    {
        #region Fields

        /// <summary>
        /// Carries the disk number value exchanged with the native API.
        /// </summary>
        public uint DiskNumber;

        /// <summary>
        /// Defines the byte offset used to locate starting offset in the native payload.
        /// </summary>
        public long StartingOffset;

        /// <summary>
        /// Defines the expected size of extent length.
        /// </summary>
        public long ExtentLength;

        #endregion
    }
}
