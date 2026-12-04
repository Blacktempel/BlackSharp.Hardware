// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines the supported WireView Pro II fan modes.
    /// </summary>
    internal enum WireViewFanMode : byte
    {
        /// <summary>
        /// Controls the fan with the configured temperature curve.
        /// </summary>
        Curve = 0,

        /// <summary>
        /// Controls the fan with a fixed duty setting.
        /// </summary>
        Fixed = 1,
    }
}
