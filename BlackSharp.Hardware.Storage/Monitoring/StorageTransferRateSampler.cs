// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using System.Diagnostics;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Calculates one disk's transfer rates from successive counter samples.
    /// </summary>
    internal sealed class StorageTransferRateSampler
    {
        #region Constructor

        /// <summary>
        /// Initializes a sampler for the supplied operating-system counters.
        /// </summary>
        /// <param name="reader">The source of cumulative disk I/O counters.</param>
        /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <see langword="null"/>.</exception>
        internal StorageTransferRateSampler(IStorageTransferCounterReader reader)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Supplies cumulative byte counters for this sampler.
        /// </summary>
        private readonly IStorageTransferCounterReader _reader;

        /// <summary>
        /// Stores the last successful counter sample.
        /// </summary>
        private StorageTransferCounters? _previous;

        /// <summary>
        /// Stores the primary device path of the last sample.
        /// </summary>
        private string _devicePath;

        /// <summary>
        /// Stores the alternate device path of the last sample.
        /// </summary>
        private string _alternateDevicePath;

        /// <summary>
        /// Stores the device instance ID of the last sample.
        /// </summary>
        private string _deviceInstanceID;

        /// <summary>
        /// Stores the disk number of the last sample.
        /// </summary>
        private uint? _storageDeviceNumber;

        #endregion

        #region Internal

        /// <summary>
        /// Reads the current byte counters and calculates the rates from the previous sample.
        /// </summary>
        /// <param name="device">The disk to sample.</param>
        /// <param name="readRate">Receives the read rate in bytes per second on success.</param>
        /// <param name="writeRate">Receives the write rate in bytes per second on success.</param>
        /// <returns><see langword="true"/> when the two samples produce valid rates; otherwise, <see langword="false"/>.</returns>
        internal bool TrySample(StorageDevice device, out double readRate, out double writeRate)
        {
            readRate  = 0;
            writeRate = 0;

            ResetIfSourceChanged(device);

            if (!_reader.TryRead(device, out var current))
            {
                Reset();

                return false;
            }

            var previous = _previous;

            _previous            = current;
            _devicePath          = device.DevicePath;
            _alternateDevicePath = device.AlternateDevicePath;
            _deviceInstanceID    = device.DeviceInstanceID;
            _storageDeviceNumber = device.StorageDeviceNumber;

            // A dropped counter starts a new measurement interval.
            if (!previous.HasValue
             || current.BytesRead < previous.Value.BytesRead
             || current.BytesWritten < previous.Value.BytesWritten
             || current.Timestamp <= previous.Value.Timestamp)
            {
                return false;
            }

            var seconds = (current.Timestamp - previous.Value.Timestamp) / (double)Stopwatch.Frequency;

            readRate  = (current.BytesRead    - previous.Value.BytesRead   ) / seconds;
            writeRate = (current.BytesWritten - previous.Value.BytesWritten) / seconds;

            return true;
        }

        /// <summary>
        /// Clears the previous counter sample.
        /// </summary>
        internal void Reset()
        {
            _previous = null;
        }

        /// <summary>
        /// Clears the previous sample if the disk's operating-system identity changed.
        /// </summary>
        /// <param name="device">The disk to compare with the previous sample.</param>
        /// <returns>Whether a sample was cleared.</returns>
        internal bool ResetIfSourceChanged(StorageDevice device)
        {
            if (!_previous.HasValue)
            {
                return false;
            }

            if (string.Equals(_devicePath         , device.DevicePath         , StringComparison.Ordinal)
             && string.Equals(_alternateDevicePath, device.AlternateDevicePath, StringComparison.Ordinal)
             && string.Equals(_deviceInstanceID   , device.DeviceInstanceID   , StringComparison.Ordinal)
             && _storageDeviceNumber == device.StorageDeviceNumber)
            {
                return false;
            }

            Reset();

            return true;
        }

        #endregion
    }
}
