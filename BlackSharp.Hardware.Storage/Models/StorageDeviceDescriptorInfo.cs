// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Models
{
    /// <summary>
    /// Provides the storage device descriptor info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class StorageDeviceDescriptorInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageDeviceDescriptorInfo"/> class.
        /// </summary>
        public StorageDeviceDescriptorInfo()
        {
            VendorID        = string.Empty;
            ProductID       = string.Empty;
            ProductRevision = string.Empty;
            SerialNumber    = string.Empty;
            BusType         = StorageBusType.Unknown;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the vendor identifier.
        /// </summary>
        public string VendorID { get; set; }

        /// <summary>
        /// Gets or sets the product identifier.
        /// </summary>
        public string ProductID { get; set; }

        /// <summary>
        /// Gets or sets the product revision.
        /// </summary>
        public string ProductRevision { get; set; }

        /// <summary>
        /// Gets or sets the serial number.
        /// </summary>
        public string SerialNumber { get; set; }

        /// <summary>
        /// Gets or sets the removable media.
        /// </summary>
        public bool RemovableMedia { get; set; }

        /// <summary>
        /// Gets or sets the bus type.
        /// </summary>
        public StorageBusType BusType { get; set; }

        #endregion
    }
}
