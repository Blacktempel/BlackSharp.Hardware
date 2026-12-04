// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines temperature sources available to the WireView Pro II fan controller.
    /// </summary>
    internal enum WireViewTemperatureSource : byte
    {
        /// <summary>
        /// Uses the connector input temperature.
        /// </summary>
        Input     = 0,

        /// <summary>
        /// Uses the connector output temperature.
        /// </summary>
        Output    = 1,

        /// <summary>
        /// Uses the first external temperature input.
        /// </summary>
        External1 = 2,

        /// <summary>
        /// Uses the second external temperature input.
        /// </summary>
        External2 = 3,

        /// <summary>
        /// Uses the highest available temperature.
        /// </summary>
        Maximum   = 4,
    }
}
