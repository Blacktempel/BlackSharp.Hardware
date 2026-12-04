// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents DISK GEOMETRY EX data exchanged with the underlying platform.
    /// </summary>
    public struct DISK_GEOMETRY_EX
    {
        #region Fields

        /// <summary>
        /// Carries the geometry value exchanged with the native API.
        /// </summary>
        public DISK_GEOMETRY Geometry;

        /// <summary>
        /// Defines the expected size of disk size.
        /// </summary>
        public long DiskSize;

        #endregion
    }
}
