// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines screens available on the WireView Pro II display.
    /// </summary>
    internal enum WireViewScreen : byte
    {
        /// <summary>
        /// Selects the main overview screen.
        /// </summary>
        Main        = 0,

        /// <summary>
        /// Selects the simplified overview screen.
        /// </summary>
        Simple      = 1,

        /// <summary>
        /// Selects the current-monitoring screen.
        /// </summary>
        Current     = 2,

        /// <summary>
        /// Selects the temperature-monitoring screen.
        /// </summary>
        Temperature = 3,

        /// <summary>
        /// Selects the device-status screen.
        /// </summary>
        Status      = 4,
    }
}
