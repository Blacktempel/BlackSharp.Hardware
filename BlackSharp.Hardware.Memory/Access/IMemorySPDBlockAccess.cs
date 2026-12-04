// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Defines the contract for logical, page-aware memory SPD block access operations.
    /// </summary>
    public interface IMemorySPDBlockAccess
    {
        #region Public

        /// <summary>
        /// Attempts to read a complete logical SPD block.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="maximumTransferLength">The maximum transfer length used by the operation.</param>
        /// <param name="interTransferDelayMilliseconds">
        /// The inter-transfer delay, in milliseconds, used by the operation.
        /// </param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadSPDBlock(
            uint controllerIndex,
            ushort address,
            ushort offset,
            ushort length,
            MemorySMBusTransferFlags flags,
            ushort maximumTransferLength,
            int interTransferDelayMilliseconds,
            out byte[] data,
            out MemoryAccessError error);

        #endregion
    }
}
