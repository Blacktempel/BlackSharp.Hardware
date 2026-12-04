// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.StorageSpaces;

namespace BlackSharp.Hardware.Storage.Hardware
{
    /// <summary>
    /// Supplies current snapshots for storage pool hardware.
    /// </summary>
    internal interface IStoragePoolSnapshotSource
    {
        #region Public

        /// <summary>
        /// Reads the current pool snapshots.
        /// </summary>
        /// <returns>The current pools.</returns>
        IReadOnlyList<StoragePool> ReadCurrentPools();

        #endregion
    }
}
