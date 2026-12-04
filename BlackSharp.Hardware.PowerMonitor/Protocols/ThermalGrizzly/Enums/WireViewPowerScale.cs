// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines WireView Pro II display power scales.
    /// </summary>
    internal enum WireViewPowerScale : byte
    {
        /// <summary>
        /// Selects the power scale automatically.
        /// </summary>
        Automatic = 0,

        /// <summary>
        /// Uses a 300-watt display scale.
        /// </summary>
        Watts300  = 1,

        /// <summary>
        /// Uses a 600-watt display scale.
        /// </summary>
        Watts600  = 2,
    }
}
