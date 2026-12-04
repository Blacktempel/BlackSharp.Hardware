// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Models
{
    /// <summary>
    /// Provides the disk geometry info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DiskGeometryInfo
    {
        #region Properties

        /// <summary>
        /// Gets or sets the cylinders.
        /// </summary>
        public long Cylinders { get; set; }

        /// <summary>
        /// Gets or sets the media type.
        /// </summary>
        public uint MediaType { get; set; }

        /// <summary>
        /// Gets or sets the tracks per cylinder.
        /// </summary>
        public uint TracksPerCylinder { get; set; }

        /// <summary>
        /// Gets or sets the sectors per track.
        /// </summary>
        public uint SectorsPerTrack { get; set; }

        /// <summary>
        /// Gets or sets the bytes per sector.
        /// </summary>
        public uint BytesPerSector { get; set; }

        /// <summary>
        /// Gets or sets the disk size.
        /// </summary>
        public ulong DiskSize { get; set; }

        #endregion
    }
}
