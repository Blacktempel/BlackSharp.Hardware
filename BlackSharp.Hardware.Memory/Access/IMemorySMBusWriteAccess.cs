// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Defines the contract for memory SMBus write access operations.
    /// </summary>
    public interface IMemorySMBusWriteAccess : IMemorySMBusAccess
    {
        #region Public

        /// <summary>
        /// Attempts to write SMBus.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        /// <param name="accessKind">The access kind used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="error">When this method returns, contains normalized error information, including an I/O control failure when available.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryWriteSMBus(
            uint controllerIndex,
            ushort address,
            ushort command,
            byte[] data,
            MemorySMBusAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            out MemoryAccessError error);

        #endregion
    }
}
