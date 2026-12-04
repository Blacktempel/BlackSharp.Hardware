// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Defines the contract for optional miniport backend operations.
    /// </summary>
    public interface IOptionalMiniportBackend
    {
        #region Public

        /// <summary>
        /// Attempts to probe csmi.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryProbeCsmi(StorageDevice device, IStorageIoControl ioControl);

        /// <summary>
        /// Attempts to probe Intel raid.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryProbeIntelRaid(StorageDevice device, IStorageIoControl ioControl);

        #endregion
    }
}
