// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.AMD.Enums
{
    /// <summary>
    /// Defines the supported AMD display library power type values.
    /// </summary>
    internal enum AmdDisplayLibraryPowerType
    {
        /// <summary>
        /// Identifies the total AMD display library power type option.
        /// </summary>
        Total  = 0,

        /// <summary>
        /// Identifies the ppt AMD display library power type option.
        /// </summary>
        Ppt    = 1,

        /// <summary>
        /// Identifies the socket AMD display library power type option.
        /// </summary>
        Socket = 2,

        /// <summary>
        /// Identifies the chip AMD display library power type option.
        /// </summary>
        Chip   = 3,
    }
}
