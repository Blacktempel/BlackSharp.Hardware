// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Display.Enums
{
    /// <summary>
    /// Defines the supported display mode source values.
    /// </summary>
    public enum DisplayModeSource
    {
        /// <summary>
        /// Indicates that the display mode source value could not be determined.
        /// </summary>
        Unknown              = 0,

        /// <summary>
        /// Identifies the EDID display mode source option.
        /// </summary>
        EDID                 = 1,

        /// <summary>
        /// Identifies the operating system display mode source option.
        /// </summary>
        OperatingSystem      = 2,

        /// <summary>
        /// Identifies the current configuration display mode source option.
        /// </summary>
        CurrentConfiguration = 3,
    }
}
