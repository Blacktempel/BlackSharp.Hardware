// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the path constants implementation used by the hardware monitoring system.
    /// </summary>
    internal static class PathConstants
    {
        #region Fields

        /// <summary>
        /// Defines the stable prefix used when creating SCSI device path prefix identifiers.
        /// </summary>
        public const string ScsiDevicePathPrefix = @"\\.\SCSI";

        /// <summary>
        /// Defines the stable prefix used when creating physical device object prefix identifiers.
        /// </summary>
        public const string PhysicalDeviceObjectPrefix = @"\Device\0000";

        #endregion
    }
}
