// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Identifies a WireView Pro II configuration layout version.
    /// </summary>
    internal enum WireViewConfigurationVersion : byte
    {
        /// <summary>
        /// Selects the first WireView Pro II configuration layout.
        /// </summary>
        Version1 = 0,

        /// <summary>
        /// Selects the second WireView Pro II configuration layout.
        /// </summary>
        Version2 = 1,

        /// <summary>
        /// Selects the third WireView Pro II configuration layout.
        /// </summary>
        Version3 = 2,
    }
}
