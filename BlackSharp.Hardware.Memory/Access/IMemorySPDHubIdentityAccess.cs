// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Provides a read-only DDR5 SPD hub identity probe.
    /// </summary>
    internal interface IMemorySPDHubIdentityAccess
    {
        /// <summary>
        /// Attempts to identify the SPD hub at the specified SMBus location.
        /// </summary>
        /// <param name="controllerIndex">The SMBus controller index.</param>
        /// <param name="address">The SPD device address.</param>
        /// <param name="isDDR5Hub">Whether the device reports the SPD5118 hub identity.</param>
        /// <param name="error">The transport error when the identity could not be read.</param>
        /// <returns><see langword="true"/> when the identity could be determined; otherwise, <see langword="false"/>.</returns>
        bool TryReadDDR5HubDeviceType(uint controllerIndex, ushort address, out bool isDDR5Hub, out MemoryAccessError error);
    }
}
