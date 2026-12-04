// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines WireView Pro II display rotations.
    /// </summary>
    internal enum WireViewDisplayRotation : byte
    {
        /// <summary>
        /// Uses the normal display orientation.
        /// </summary>
        Degrees0   = 0,

        /// <summary>
        /// Rotates the display by 180 degrees.
        /// </summary>
        Degrees180 = 1,
    }
}
