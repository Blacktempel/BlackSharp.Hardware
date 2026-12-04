// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Enums
{
    /// <summary>
    /// Defines the supported memory type values.
    /// </summary>
    public enum MemoryType : byte
    {
        /// <summary>
        /// Identifies the other memory type option.
        /// </summary>
        Other = 0,

        /// <summary>
        /// Identifies the DDR3 memory type option.
        /// </summary>
        DDR3  = 1,

        /// <summary>
        /// Identifies the DDR4 memory type option.
        /// </summary>
        DDR4  = 2,

        /// <summary>
        /// Identifies the DDR5 memory type option.
        /// </summary>
        DDR5  = 3,

        // DDR6  = 4,
    }
}
