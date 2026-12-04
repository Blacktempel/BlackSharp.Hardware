// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines WireView Pro II display current scales.
    /// </summary>
    internal enum WireViewCurrentScale : byte
    {
        /// <summary>
        /// Uses a 5-ampere display scale.
        /// </summary>
        Amperes5  = 0,

        /// <summary>
        /// Uses a 10-ampere display scale.
        /// </summary>
        Amperes10 = 1,

        /// <summary>
        /// Uses a 15-ampere display scale.
        /// </summary>
        Amperes15 = 2,

        /// <summary>
        /// Uses a 20-ampere display scale.
        /// </summary>
        Amperes20 = 3,
    }
}
