// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads thermal registers on a selected DDR5 SPD hub.
    /// </summary>
    internal interface IDDR5ThermalRegisterAccess
    {
        /// <summary>
        /// Reads one byte from the register.
        /// </summary>
        /// <param name="register">The register address.</param>
        /// <param name="value">Receives the byte on success.</param>
        /// <returns>Whether the read succeeded.</returns>
        bool TryReadByte(byte register, out byte value);

        /// <summary>
        /// Reads a little-endian 16-bit register value.
        /// </summary>
        /// <param name="register">The address of the low byte.</param>
        /// <param name="value">Receives the decoded value on success.</param>
        /// <returns>Whether the read succeeded.</returns>
        bool TryReadWord(byte register, out ushort value);
    }
}
