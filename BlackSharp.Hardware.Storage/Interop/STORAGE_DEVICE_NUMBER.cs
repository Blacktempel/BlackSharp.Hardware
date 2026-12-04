// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents STORAGE DEVICE NUMBER data exchanged with the underlying platform.
    /// </summary>
    public struct STORAGE_DEVICE_NUMBER
    {
        #region Fields

        /// <summary>
        /// Carries the device type value exchanged with the native API.
        /// </summary>
        public uint DeviceType;

        /// <summary>
        /// Carries the device number value exchanged with the native API.
        /// </summary>
        public uint DeviceNumber;

        /// <summary>
        /// Carries the partition number value exchanged with the native API.
        /// </summary>
        public uint PartitionNumber;

        #endregion
    }
}
