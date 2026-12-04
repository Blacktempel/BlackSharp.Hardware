// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Models
{
    /// <summary>
    /// Provides the storage adapter descriptor info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class StorageAdapterDescriptorInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageAdapterDescriptorInfo"/> class.
        /// </summary>
        public StorageAdapterDescriptorInfo()
        {
            BusType = StorageBusType.Unknown;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the bus type.
        /// </summary>
        public StorageBusType BusType { get; set; }

        /// <summary>
        /// Gets or sets the maximum transfer length.
        /// </summary>
        public uint MaximumTransferLength { get; set; }

        /// <summary>
        /// Gets or sets the maximum physical pages.
        /// </summary>
        public uint MaximumPhysicalPages { get; set; }

        /// <summary>
        /// Gets or sets the alignment mask.
        /// </summary>
        public uint AlignmentMask { get; set; }

        #endregion
    }
}
