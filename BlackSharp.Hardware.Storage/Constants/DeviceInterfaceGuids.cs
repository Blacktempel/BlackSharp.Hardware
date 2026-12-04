// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the device interface guids implementation used by the hardware monitoring system.
    /// </summary>
    internal static class DeviceInterfaceGuids
    {
        #region Fields

        /// <summary>
        /// Stores the shared disk state used across component instances.
        /// </summary>
        public static readonly Guid Disk = new("53F56307-B6BF-11D0-94F2-00A0C91EFB8B");

        /// <summary>
        /// Stores the shared volume state used across component instances.
        /// </summary>
        public static readonly Guid Volume = new("53F5630D-B6BF-11D0-94F2-00A0C91EFB8B");

        #endregion
    }
}
