// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Enums
{
    /// <summary>
    /// Defines the address spaces exposed by an SMBus-attached memory module.
    /// </summary>
    public enum MemorySMBusAccessKind : byte
    {
        /// <summary>
        /// Accesses the module EEPROM window.
        /// </summary>
        Default = 0x00,

        /// <summary>
        /// Accesses a DDR5 SPD hub control register.
        /// </summary>
        SPDHubRegister = 0x01,
    }
}
