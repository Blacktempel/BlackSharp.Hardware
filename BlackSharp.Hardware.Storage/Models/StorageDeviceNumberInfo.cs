// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Models
{
    /// <summary>
    /// Provides the storage device number info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class StorageDeviceNumberInfo
    {
        #region Properties

        /// <summary>
        /// Gets or sets the device type.
        /// </summary>
        public uint DeviceType { get; set; }

        /// <summary>
        /// Gets or sets the device number.
        /// </summary>
        public uint DeviceNumber { get; set; }

        /// <summary>
        /// Gets or sets the partition number.
        /// </summary>
        public uint PartitionNumber { get; set; }

        #endregion
    }
}
