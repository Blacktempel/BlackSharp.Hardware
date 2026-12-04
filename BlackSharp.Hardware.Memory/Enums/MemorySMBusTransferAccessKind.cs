// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Enums
{
    /// <summary>
    /// Defines controller-level SMBus transaction variants used by memory access.
    /// </summary>
    public enum MemorySMBusTransferAccessKind : byte
    {
        /// <summary>
        /// Uses the normal transaction selected by the payload shape.
        /// </summary>
        Default = 0,

        /// <summary>
        /// Uses the read-address form of an SMBus process call.
        /// </summary>
        ProcessCallRead = 1,
    }
}
