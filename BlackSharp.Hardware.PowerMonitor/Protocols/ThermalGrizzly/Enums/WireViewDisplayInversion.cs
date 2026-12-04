// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines WireView Pro II display inversion states.
    /// </summary>
    internal enum WireViewDisplayInversion : byte
    {
        /// <summary>
        /// Leaves the display colors unchanged.
        /// </summary>
        Off = 0,

        /// <summary>
        /// Inverts the display colors.
        /// </summary>
        On  = 1,
    }
}
