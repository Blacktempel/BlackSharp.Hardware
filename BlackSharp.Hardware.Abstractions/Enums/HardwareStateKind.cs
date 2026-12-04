// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Enums
{
    /// <summary>
    /// Defines the supported hardware state kind values.
    /// </summary>
    public enum HardwareStateKind
    {
        /// <summary>
        /// Indicates that the hardware state kind value could not be determined.
        /// </summary>
        Unknown     = 0,

        /// <summary>
        /// Identifies the boolean hardware state kind option.
        /// </summary>
        Boolean     = 1,

        /// <summary>
        /// Identifies the enumeration hardware state kind option.
        /// </summary>
        Enumeration = 2,

        /// <summary>
        /// Identifies the identifier hardware state kind option.
        /// </summary>
        Identifier  = 3,

        /// <summary>
        /// Identifies the integer hardware state kind option.
        /// </summary>
        Integer     = 4,

        /// <summary>
        /// Identifies the list hardware state kind option.
        /// </summary>
        List        = 5,

        /// <summary>
        /// Identifies the number hardware state kind option.
        /// </summary>
        Number      = 6,

        /// <summary>
        /// Identifies the text hardware state kind option.
        /// </summary>
        Text        = 7,

        /// <summary>
        /// Identifies the other hardware state kind option.
        /// </summary>
        Other       = 255,
    }
}
