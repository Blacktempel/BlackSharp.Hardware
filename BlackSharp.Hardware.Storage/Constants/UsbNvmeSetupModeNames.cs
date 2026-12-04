// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the USB NVMe setup mode names implementation used by the hardware monitoring system.
    /// </summary>
    internal static class UsbNvmeSetupModeNames
    {
        #region Fields

        /// <summary>
        /// Defines the fixed Samsung vendor SCSI value used by this component.
        /// </summary>
        public const string SamsungVendorScsi = "SamsungVendorScsi";

        /// <summary>
        /// Defines the fixed JMicron pass through value used by this component.
        /// </summary>
        public const string JMicronPassThrough = "JMicronPassThrough";

        /// <summary>
        /// Defines the fixed Realtek pass through value used by this component.
        /// </summary>
        public const string RealtekPassThrough = "RealtekPassThrough";

        /// <summary>
        /// Defines the fixed AS media pass through value used by this component.
        /// </summary>
        public const string ASMediaPassThrough = "ASMediaPassThrough";

        /// <summary>
        /// Defines the fixed standard storage query value used by this component.
        /// </summary>
        public const string StandardStorageQuery = "StandardStorageQuery";

        #endregion
    }
}
