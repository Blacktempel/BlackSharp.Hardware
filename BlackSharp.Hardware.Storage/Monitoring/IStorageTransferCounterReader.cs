// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Reads cumulative I/O counters for a storage device.
    /// </summary>
    internal interface IStorageTransferCounterReader
    {
        #region Public

        /// <summary>
        /// Reads the operating system's read and write byte counters.
        /// </summary>
        /// <param name="device">The device whose counters are requested.</param>
        /// <param name="counters">Receives the counter sample on success.</param>
        /// <returns><see langword="true"/> when the counters are available; otherwise, <see langword="false"/>.</returns>
        bool TryRead(StorageDevice device, out StorageTransferCounters counters);

        #endregion
    }
}
