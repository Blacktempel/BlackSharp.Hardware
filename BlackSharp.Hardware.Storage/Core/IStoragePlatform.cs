// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Supplies the operating-system storage operations used by one runtime.
    /// </summary>
    internal interface IStoragePlatform
    {
        #region Methods

        /// <summary>
        /// Enumerates disks with their current partition snapshots.
        /// </summary>
        /// <param name="excludeUsbDevices">Whether to avoid probing USB disks.</param>
        /// <returns>The disks found by the platform, or null when none were supplied.</returns>
        List<StorageDevice> EnumerateRawDisks(bool excludeUsbDevices);

        /// <summary>
        /// Creates the I/O access for a storage operation.
        /// </summary>
        /// <returns>The storage I/O access.</returns>
        IStorageIoControl CreateIoControl();

        /// <summary>
        /// Creates a reader for a disk's operating-system transfer counters.
        /// </summary>
        /// <returns>The counter reader, or <see langword="null"/> if counters are unavailable on this platform.</returns>
        IStorageTransferCounterReader CreateTransferCounterReader();

        /// <summary>
        /// Determines whether to poll the presence of media in the device.
        /// </summary>
        /// <param name="device">The detected device.</param>
        /// <returns>Whether the device is a media-watch candidate.</returns>
        bool IsMediaWatchCandidate(StorageDevice device);

        /// <summary>
        /// Reads the current presence of media in the device.
        /// </summary>
        /// <param name="device">The detected device.</param>
        /// <returns>Whether media is present, or null when its state is unknown.</returns>
        bool? GetMediaPresentState(StorageDevice device);

        /// <summary>
        /// Checks whether the platform reports that an empty removable device should be hidden.
        /// </summary>
        /// <param name="device">The detected device.</param>
        /// <returns>Whether to hide the device.</returns>
        bool ShouldHideNoMediaDevice(StorageDevice device);

        /// <summary>
        /// Attempts to wake the device by reading from it.
        /// </summary>
        /// <param name="device">The device to wake.</param>
        void WakeUp(StorageDevice device);

        /// <summary>
        /// Watches storage changes until monitoring is stopped.
        /// </summary>
        /// <param name="stopSignal">The signal to stop monitoring.</param>
        /// <param name="rescanSignal">The signal to set after a topology notification.</param>
        void WatchDeviceChanges(WaitHandle stopSignal, AutoResetEvent rescanSignal);

        /// <summary>
        /// Wakes the notification loop so it can observe the stop signal.
        /// </summary>
        void WakeDeviceChangeMonitor();

        /// <summary>
        /// Invalidates the platform's device-open cooldowns for the affected devices.
        /// </summary>
        /// <param name="devices">The devices whose topology changed.</param>
        void ClearDeviceOpenCooldowns(IEnumerable<StorageDevice> devices);

        #endregion
    }
}
