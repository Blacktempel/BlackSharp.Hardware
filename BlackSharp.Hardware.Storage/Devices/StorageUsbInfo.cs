// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Devices
{
    /// <summary>
    /// Represents storage USB info.
    /// </summary>
    public sealed class StorageUsbInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageUsbInfo"/> class.
        /// </summary>
        public StorageUsbInfo()
        {
            BridgeFamily            = string.Empty;
            MassStorageProtocolName = string.Empty;
            NvmeSetupMode           = string.Empty;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the bridge family.
        /// </summary>
        public string BridgeFamily { get; set; }

        /// <summary>
        /// Gets or sets the mass storage protocol name.
        /// </summary>
        public string MassStorageProtocolName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether mass storage like.
        /// </summary>
        public bool IsMassStorageLike { get; set; }

        /// <summary>
        /// Gets or sets the NVMe setup mode.
        /// </summary>
        public string NvmeSetupMode { get; set; }

        #endregion
    }
}
