// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.StorageSpaces;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Binds Windows kernel SMART requests to one driver.
    /// </summary>
    internal sealed class DriverStorageDeviceAccess : IStorageDeviceAccess
    {
        #region Constructor

        /// <summary>
        /// Creates a driver-bound adapter for a storage runtime.
        /// </summary>
        /// <param name="runtime">The runtime that supplies storage operations and topology notifications.</param>
        /// <param name="driver">The driver used for kernel SMART requests.</param>
        internal DriverStorageDeviceAccess(StorageRuntime runtime, DriverDevice driver)
        {
            Runtime = runtime;
            _driver = driver;
        }

        #endregion

        #region Fields

        /// <summary>
        /// References the driver used for kernel SMART requests.
        /// </summary>
        private readonly DriverDevice _driver;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the runtime that supplies the storage operations.
        /// </summary>
        internal StorageRuntime Runtime { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<StorageDevice> GetDisks()
        {
            return Runtime.GetDisks(_driver);
        }

        /// <inheritdoc/>
        public IReadOnlyList<StoragePool> GetStoragePools(IReadOnlyList<StorageDevice> disks)
        {
            return Runtime.GetStoragePools(disks);
        }

        /// <inheritdoc/>
        public bool Refresh(StorageDevice device, bool refreshProbeData, bool refreshPartitions, bool refreshSmartData)
        {
            return Runtime.Refresh(device, refreshProbeData, refreshPartitions, refreshSmartData, _driver);
        }

        /// <inheritdoc/>
        public IStorageTransferCounterReader CreateTransferCounterReader()
        {
            return Runtime.CreateTransferCounterReader();
        }

        /// <inheritdoc/>
        public event EventHandler<StorageDevicesChangedEventArgs> DevicesChanged
        {
            add    => Runtime.DevicesChanged += value;
            remove => Runtime.DevicesChanged -= value;
        }

        #endregion
    }
}
