// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents STORAGE ADAPTER DESCRIPTOR data exchanged with the underlying platform.
    /// </summary>
    public struct STORAGE_ADAPTER_DESCRIPTOR
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint Version;

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint Size;

        /// <summary>
        /// Defines the expected size of maximum transfer length.
        /// </summary>
        public uint MaximumTransferLength;

        /// <summary>
        /// Carries the maximum physical pages value exchanged with the native API.
        /// </summary>
        public uint MaximumPhysicalPages;

        /// <summary>
        /// Defines the bit mask used to extract alignment mask.
        /// </summary>
        public uint AlignmentMask;

        /// <summary>
        /// Carries the adapter uses pio value exchanged with the native API.
        /// </summary>
        public byte AdapterUsesPio;

        /// <summary>
        /// Carries the adapter scans down value exchanged with the native API.
        /// </summary>
        public byte AdapterScansDown;

        /// <summary>
        /// Carries the command queueing value exchanged with the native API.
        /// </summary>
        public byte CommandQueueing;

        /// <summary>
        /// Carries the accelerated transfer value exchanged with the native API.
        /// </summary>
        public byte AcceleratedTransfer;

        /// <summary>
        /// Carries the bus type value exchanged with the native API.
        /// </summary>
        public byte BusType;

        /// <summary>
        /// Carries the bus major version value exchanged with the native API.
        /// </summary>
        public ushort BusMajorVersion;

        /// <summary>
        /// Carries the bus minor version value exchanged with the native API.
        /// </summary>
        public ushort BusMinorVersion;

        /// <summary>
        /// Carries the srb type value exchanged with the native API.
        /// </summary>
        public byte SrbType;

        /// <summary>
        /// Carries the address type value exchanged with the native API.
        /// </summary>
        public byte AddressType;

        #endregion
    }
}
