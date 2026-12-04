// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents DISK GEOMETRY data exchanged with the underlying platform.
    /// </summary>
    public struct DISK_GEOMETRY
    {
        #region Fields

        /// <summary>
        /// Carries the cylinders value exchanged with the native API.
        /// </summary>
        public long Cylinders;

        /// <summary>
        /// Carries the media type value exchanged with the native API.
        /// </summary>
        public uint MediaType;

        /// <summary>
        /// Carries the tracks per cylinder value exchanged with the native API.
        /// </summary>
        public uint TracksPerCylinder;

        /// <summary>
        /// Carries the sectors per track value exchanged with the native API.
        /// </summary>
        public uint SectorsPerTrack;

        /// <summary>
        /// Carries the bytes per sector value exchanged with the native API.
        /// </summary>
        public uint BytesPerSector;

        #endregion
    }
}
