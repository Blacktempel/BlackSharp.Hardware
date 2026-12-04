// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Enums
{
    /// <summary>
    /// Defines the supported memory extension profile kind values.
    /// </summary>
    public enum MemoryExtensionProfileKind
    {
        /// <summary>
        /// Indicates that the memory extension profile kind value could not be determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// Identifies the JEDEC memory extension profile kind option.
        /// </summary>
        JEDEC   = 1,

        /// <summary>
        /// Identifies the XMP memory extension profile kind option.
        /// </summary>
        XMP     = 2,

        /// <summary>
        /// Identifies the EXPO memory extension profile kind option.
        /// </summary>
        EXPO    = 3,
    }
}
