// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Display.Enums
{
    /// <summary>
    /// Defines the supported display connection type values.
    /// </summary>
    public enum DisplayConnectionType
    {
        /// <summary>
        /// Indicates that the display connection type value could not be determined.
        /// </summary>
        Unknown             = 0,

        /// <summary>
        /// Identifies the VGA display connection type option.
        /// </summary>
        VGA                 = 1,

        /// <summary>
        /// Identifies the S video display connection type option.
        /// </summary>
        SVideo              = 2,

        /// <summary>
        /// Identifies the composite video display connection type option.
        /// </summary>
        CompositeVideo      = 3,

        /// <summary>
        /// Identifies the component video display connection type option.
        /// </summary>
        ComponentVideo      = 4,

        /// <summary>
        /// Identifies the DVI display connection type option.
        /// </summary>
        DVI                 = 5,

        /// <summary>
        /// Identifies the HDMI display connection type option.
        /// </summary>
        HDMI                = 6,

        /// <summary>
        /// Identifies the LVDS display connection type option.
        /// </summary>
        LVDS                = 7,

        /// <summary>
        /// Identifies the display port display connection type option.
        /// </summary>
        DisplayPort         = 8,

        /// <summary>
        /// Identifies the embedded display port display connection type option.
        /// </summary>
        EmbeddedDisplayPort = 9,

        /// <summary>
        /// Identifies the wireless display connection type option.
        /// </summary>
        Wireless            = 10,

        /// <summary>
        /// Identifies the internal display connection type option.
        /// </summary>
        Internal            = 11,

        /// <summary>
        /// Identifies the virtual display connection type option.
        /// </summary>
        Virtual             = 12,

        /// <summary>
        /// Identifies the USB display connection type option.
        /// </summary>
        USB                 = 13,
    }
}
