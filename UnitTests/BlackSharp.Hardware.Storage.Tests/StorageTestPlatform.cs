// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;

namespace BlackSharp.Hardware.Storage.Tests
{
    /// <summary>
    /// Supplies synthetic disks and a monitor that waits for shutdown.
    /// </summary>
    internal class StorageTestPlatform : IStoragePlatform
    {
        #region Fields

        /// <summary>
        /// Counts the starts of this fixture's monitoring worker.
        /// </summary>
        private int _monitorStarts;

        /// <summary>
        /// Counts the monitoring workers that received a stop signal.
        /// </summary>
        private int _monitorStops;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the raw disks returned by discovery.
        /// </summary>
        public List<StorageDevice> Disks { get; set; } = new();

        /// <summary>
        /// Gets or sets the synthetic storage I/O access, or null to reject requests for I/O.
        /// </summary>
        public IStorageIoControl IoControl { get; set; }

        /// <summary>
        /// Gets the number of monitoring workers started by this fixture.
        /// </summary>
        public int MonitorStarts => Volatile.Read(ref _monitorStarts);

        /// <summary>
        /// Gets the number of monitoring workers that received a stop signal.
        /// </summary>
        public int MonitorStops => Volatile.Read(ref _monitorStops);

        #endregion

        #region Public

        /// <inheritdoc/>
        public virtual List<StorageDevice> EnumerateRawDisks(bool excludeUsbDevices)
        {
            return Disks;
        }

        /// <inheritdoc/>
        public IStorageIoControl CreateIoControl()
        {
            return IoControl ?? throw new AssertFailedException("The operation unexpectedly requested storage I/O.");
        }

        /// <inheritdoc/>
        public IStorageTransferCounterReader CreateTransferCounterReader()
        {
            return null;
        }

        /// <inheritdoc/>
        public bool IsMediaWatchCandidate(StorageDevice device)
        {
            return device?.IsRemovable == true;
        }

        /// <inheritdoc/>
        public bool? GetMediaPresentState(StorageDevice device)
        {
            return IsMediaWatchCandidate(device) ? false : (bool?)null;
        }

        /// <inheritdoc/>
        public bool ShouldHideNoMediaDevice(StorageDevice device)
        {
            return false;
        }

        /// <inheritdoc/>
        public void WakeUp(StorageDevice device)
        {
            throw new AssertFailedException("The operation unexpectedly attempted to wake a device.");
        }

        /// <inheritdoc/>
        public void WatchDeviceChanges(WaitHandle stopSignal, AutoResetEvent rescanSignal)
        {
            Interlocked.Increment(ref _monitorStarts);

            stopSignal.WaitOne();
            Interlocked.Increment(ref _monitorStops);
        }

        /// <inheritdoc/>
        public void WakeDeviceChangeMonitor()
        {
        }

        /// <inheritdoc/>
        public void ClearDeviceOpenCooldowns(IEnumerable<StorageDevice> devices)
        {
        }

        #endregion
    }
}
