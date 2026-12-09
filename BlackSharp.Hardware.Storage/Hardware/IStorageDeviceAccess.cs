// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.StorageSpaces;

namespace BlackSharp.Hardware.Storage.Hardware
{
    /// <summary>
    /// Defines the contract for storage device access operations.
    /// </summary>
    internal interface IStorageDeviceAccess
    {
        #region Public

        /// <summary>
        /// Retrieves disks.
        /// </summary>
        /// <returns>The requested disks entries.</returns>
        IReadOnlyList<StorageDevice> GetDisks();

        /// <summary>
        /// Reads storage pools associated with the supplied disks.
        /// </summary>
        /// <param name="disks">The detected disks used to resolve pool members.</param>
        /// <returns>The discovered storage pools.</returns>
        IReadOnlyList<StoragePool> GetStoragePools(IReadOnlyList<StorageDevice> disks);

        /// <summary>
        /// Processes refresh for the storage device access component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="refreshProbeData">The refresh probe data used by the operation.</param>
        /// <param name="refreshPartitions">The refresh partitions used by the operation.</param>
        /// <param name="refreshSmartData">The refresh SMART data used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        bool Refresh(StorageDevice device, bool refreshProbeData, bool refreshPartitions, bool refreshSmartData);

        /// <summary>
        /// Creates a reader for the operating system's disk transfer counters.
        /// </summary>
        /// <returns>The counter reader, or <see langword="null"/> if counters are unavailable.</returns>
        IStorageTransferCounterReader CreateTransferCounterReader();

        #endregion

        #region Events

        /// <summary>
        /// Occurs when devices changed.
        /// </summary>
        event EventHandler<StorageDevicesChangedEventArgs> DevicesChanged;

        #endregion
    }
}
