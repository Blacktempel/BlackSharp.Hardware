// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Enums
{
    /// <summary>
    /// Identifies the SMBus controller implementation exposed by a memory transport.
    /// </summary>
    public enum MemorySMBusControllerType
    {
        /// <summary>
        /// The controller type is unknown.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// An Intel I801-compatible host controller.
        /// </summary>
        IntelI801 = 1,

        /// <summary>
        /// An AMD PIIX4-compatible host controller.
        /// </summary>
        AmdPiix4 = 2,

        /// <summary>
        /// An Intel Skylake-family integrated memory-controller mailbox.
        /// </summary>
        IntelSkylakeIMC = 3,

        /// <summary>
        /// A Nuvoton NCT679x SMBus controller.
        /// </summary>
        NuvotonNct679x = 4,
    }
}
