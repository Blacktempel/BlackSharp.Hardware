// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines WireView Pro II display timeout behavior.
    /// </summary>
    internal enum WireViewTimeoutMode : byte
    {
        /// <summary>
        /// Keeps the selected screen visible.
        /// </summary>
        Static = 0,

        /// <summary>
        /// Cycles through the configured screens.
        /// </summary>
        Cycle  = 1,

        /// <summary>
        /// Turns the display off after the configured timeout.
        /// </summary>
        Sleep  = 2,
    }
}
