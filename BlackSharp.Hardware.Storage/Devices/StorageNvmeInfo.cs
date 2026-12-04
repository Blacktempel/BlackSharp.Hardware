// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Devices
{
    /// <summary>
    /// Represents storage NVMe info.
    /// </summary>
    public sealed class StorageNvmeInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageNvmeInfo"/> class.
        /// </summary>
        public StorageNvmeInfo()
        {
            IdentifyControllerData      = Array.Empty<byte>();
            IdentifyNamespaceData       = Array.Empty<byte>();
            SmartLogData                = Array.Empty<byte>();
            IntelIdentifyControllerData = Array.Empty<byte>();
            IntelSmartLogData           = Array.Empty<byte>();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the identify controller data.
        /// </summary>
        public byte[] IdentifyControllerData { get; set; }

        /// <summary>
        /// Gets or sets the identify namespace data.
        /// </summary>
        public byte[] IdentifyNamespaceData { get; set; }

        /// <summary>
        /// Gets or sets the smart log data.
        /// </summary>
        public byte[] SmartLogData { get; set; }

        /// <summary>
        /// Gets or sets the namespace size.
        /// </summary>
        public ulong? NamespaceSize { get; set; }

        /// <summary>
        /// Gets or sets the namespace capacity.
        /// </summary>
        public ulong? NamespaceCapacity { get; set; }

        /// <summary>
        /// Gets or sets the namespace utilization.
        /// </summary>
        public ulong? NamespaceUtilization { get; set; }

        /// <summary>
        /// Gets or sets the namespace lba data size.
        /// </summary>
        public uint? NamespaceLbaDataSize { get; set; }

        /// <summary>
        /// Gets or sets the namespace formatted lba index.
        /// </summary>
        public uint? NamespaceFormattedLbaIndex { get; set; }

        /// <summary>
        /// Gets or sets the Intel identify controller data.
        /// </summary>
        public byte[] IntelIdentifyControllerData { get; set; }

        /// <summary>
        /// Gets or sets the Intel smart log data.
        /// </summary>
        public byte[] IntelSmartLogData { get; set; }

        #endregion
    }
}
