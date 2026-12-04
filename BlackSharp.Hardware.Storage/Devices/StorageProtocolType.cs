// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Devices
{
    /// <summary>
    /// Defines storage protocol type values.
    /// </summary>
    public enum StorageProtocolType
    {
        /// <summary>
        /// Indicates that the storage protocol type value could not be determined.
        /// </summary>
        Unknown       = 0,

        /// <summary>
        /// Identifies the secure digital storage protocol type option.
        /// </summary>
        SecureDigital = 1,

        /// <summary>
        /// Identifies the multi media card storage protocol type option.
        /// </summary>
        MultiMediaCard = 2
    }
}
