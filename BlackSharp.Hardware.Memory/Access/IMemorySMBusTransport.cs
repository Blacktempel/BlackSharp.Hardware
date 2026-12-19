// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Defines the raw SMBus operations a driver implementation must provide to the memory subsystem.
    /// </summary>
    /// <remarks>
    /// DDR4 SPD page recovery requires <see cref="IMemorySMBusReceiveByteTransport"/>.
    /// The controller must support SMBus receive byte transactions.
    /// Report a device NACK during the page status read as <see cref="MemoryAccessErrorKind.DeviceMissing"/>.
    /// If receive byte is unavailable, discovery can miss DDR4 modules with SPD page 1 still selected.
    /// </remarks>
    public interface IMemorySMBusTransport
    {
        #region Public

        /// <summary>
        /// Acquires exclusive access to SMBus operations.
        /// </summary>
        /// <returns>An object that releases exclusive access when disposed.</returns>
        IDisposable AcquireExclusiveAccess();

        /// <summary>
        /// Attempts to retrieve the controllers exposed by this transport.
        /// </summary>
        /// <param name="controllers">Receives the detected controllers on success.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether controller enumeration succeeded.</returns>
        bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read from an SMBus device.
        /// </summary>
        /// <param name="controllerIndex">The transport-assigned controller index.</param>
        /// <param name="address">The SMBus device address used by the operation.</param>
        /// <param name="command">The SMBus command used by the operation.</param>
        /// <param name="length">The number of bytes to read.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryRead(
            uint controllerIndex,
            ushort address,
            ushort command,
            ushort length,
            MemorySMBusTransferFlags flags,
            out byte[] data,
            out MemoryAccessError error);

        /// <summary>
        /// Attempts to write to an SMBus device.
        /// </summary>
        /// <param name="controllerIndex">The transport-assigned controller index.</param>
        /// <param name="address">The SMBus device address used by the operation.</param>
        /// <param name="command">The SMBus command used by the operation.</param>
        /// <param name="data">The raw data to write.</param>
        /// <param name="accessKind">The controller-level transaction variant used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryWrite(
            uint controllerIndex,
            ushort address,
            ushort command,
            byte[] data,
            MemorySMBusTransferAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            out MemoryAccessError error);

        #endregion
    }
}
