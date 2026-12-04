// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Devices
{
    /// <summary>
    /// Represents storage SCSI info.
    /// </summary>
    public sealed class StorageScsiInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageScsiInfo"/> class.
        /// </summary>
        public StorageScsiInfo()
        {
            InquiryVendorID        = string.Empty;
            InquiryProductID       = string.Empty;
            InquiryProductRevision = string.Empty;
            DeviceIdentifier       = string.Empty;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the port number.
        /// </summary>
        public byte? PortNumber { get; set; }

        /// <summary>
        /// Gets or sets the path id.
        /// </summary>
        public byte? PathID { get; set; }

        /// <summary>
        /// Gets or sets the target id.
        /// </summary>
        public byte? TargetID { get; set; }

        /// <summary>
        /// Gets or sets the lun.
        /// </summary>
        public byte? Lun { get; set; }

        /// <summary>
        /// Gets or sets the last logical block address.
        /// </summary>
        public ulong? LastLogicalBlockAddress { get; set; }

        /// <summary>
        /// Gets or sets the logical block length.
        /// </summary>
        public uint? LogicalBlockLength { get; set; }

        /// <summary>
        /// Gets or sets the peripheral device type.
        /// </summary>
        public byte? PeripheralDeviceType { get; set; }

        /// <summary>
        /// Gets or sets the removable media.
        /// </summary>
        public bool? RemovableMedia { get; set; }

        /// <summary>
        /// Gets or sets the inquiry vendor id.
        /// </summary>
        public string InquiryVendorID { get; set; }

        /// <summary>
        /// Gets or sets the inquiry product id.
        /// </summary>
        public string InquiryProductID { get; set; }

        /// <summary>
        /// Gets or sets the inquiry product revision.
        /// </summary>
        public string InquiryProductRevision { get; set; }

        /// <summary>
        /// Gets or sets the device identifier.
        /// </summary>
        public string DeviceIdentifier { get; set; }

        #endregion
    }
}
