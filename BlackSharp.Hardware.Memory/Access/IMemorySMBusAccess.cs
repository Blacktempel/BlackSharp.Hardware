// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Defines the contract for high-level memory SMBus access operations.
    /// </summary>
    public interface IMemorySMBusAccess
    {
        #region Public

        /// <summary>
        /// Retrieves the system memory type.
        /// </summary>
        /// <returns>The requested system memory type.</returns>
        MemoryType GetSystemMemoryType();

        /// <summary>
        /// Attempts to retrieve the SMBus controllers exposed by the transport.
        /// </summary>
        /// <param name="controllers">Receives the controllers on success.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether controller enumeration succeeded.</returns>
        bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read SMBus.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="accessKind">The access kind used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <param name="error">When this method returns, contains normalized error information, including an I/O control failure when available.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadSMBus(
            uint controllerIndex,
            ushort address,
            ushort command,
            ushort length,
            MemorySMBusAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            out byte[] data,
            out MemoryAccessError error);

        #endregion
    }
}
