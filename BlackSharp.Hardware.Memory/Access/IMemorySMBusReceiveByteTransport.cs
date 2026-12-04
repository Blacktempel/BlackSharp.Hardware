// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Exposes the SMBus receive byte protocol for transports that support it.
    /// </summary>
    public interface IMemorySMBusReceiveByteTransport
    {
        /// <summary>
        /// Receives a byte from an SMBus device. The transaction carries no command byte.
        /// </summary>
        /// <param name="controllerIndex">The transport-assigned SMBus controller index.</param>
        /// <param name="address">The SMBus device address.</param>
        /// <param name="value">The received byte, or zero on failure.</param>
        /// <param name="error">The transfer error on failure.</param>
        /// <returns><see langword="true"/> when a byte was received.</returns>
        bool TryReceiveByte(uint controllerIndex, ushort address, out byte value, out MemoryAccessError error);
    }
}
