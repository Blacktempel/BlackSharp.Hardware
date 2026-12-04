// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Enums
{
    /// <summary>
    /// Defines optional transformations applied to an SMBus transfer.
    /// </summary>
    public enum MemorySMBusTransferFlags : byte
    {
        /// <summary>
        /// Applies no transformation.
        /// </summary>
        None = 0,

        /// <summary>
        /// Swaps the bytes of a 16-bit value.
        /// </summary>
        WordSwap = 1,
    }
}
