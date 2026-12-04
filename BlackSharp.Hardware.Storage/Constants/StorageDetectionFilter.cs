// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the storage detection filter implementation used by the hardware monitoring system.
    /// </summary>
    internal static class StorageDetectionFilter
    {
        #region Fields

        /// <summary>
        /// Stores the shared drobo 5 D state used across component instances.
        /// </summary>
        public static readonly string Drobo5D     = "Drobo5D";

        /// <summary>
        /// Stores the shared virtual disk state used across component instances.
        /// </summary>
        public static readonly string VirtualDisk = "VirtualDisk";

        #endregion
    }
}
