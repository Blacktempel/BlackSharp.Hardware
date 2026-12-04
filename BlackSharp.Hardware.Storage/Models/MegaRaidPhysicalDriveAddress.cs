// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Models
{
    /// <summary>
    /// Provides the mega raid physical drive address implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class MegaRaidPhysicalDriveAddress
    {
        #region Properties

        /// <summary>
        /// Gets or sets the device ID.
        /// </summary>
        public ushort DeviceID { get; set; }

        /// <summary>
        /// Gets or sets the enclosure device ID.
        /// </summary>
        public ushort EnclosureDeviceID { get; set; }

        /// <summary>
        /// Gets or sets the enclosure index.
        /// </summary>
        public byte EnclosureIndex { get; set; }

        /// <summary>
        /// Gets or sets the slot.
        /// </summary>
        public byte Slot { get; set; }

        /// <summary>
        /// Gets or sets the SCSI device type.
        /// </summary>
        public byte ScsiDeviceType { get; set; }

        /// <summary>
        /// Gets or sets the connect port bitmap.
        /// </summary>
        public byte ConnectPortBitmap { get; set; }

        /// <summary>
        /// Gets or sets the SAS address 0.
        /// </summary>
        public ulong SasAddress0 { get; set; }

        /// <summary>
        /// Gets or sets the SAS address 1.
        /// </summary>
        public ulong SasAddress1 { get; set; }

        #endregion
    }
}
