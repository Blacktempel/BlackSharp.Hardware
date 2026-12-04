// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines power-cable capabilities reported by WireView devices.
    /// </summary>
    internal enum WireViewPowerCapability : byte
    {
        /// <summary>
        /// Identifies a 600-watt power capability.
        /// </summary>
        Watts600 = 0,

        /// <summary>
        /// Identifies a 450-watt power capability.
        /// </summary>
        Watts450 = 1,

        /// <summary>
        /// Identifies a 300-watt power capability.
        /// </summary>
        Watts300 = 2,

        /// <summary>
        /// Identifies a 150-watt power capability.
        /// </summary>
        Watts150 = 3,
    }
}
