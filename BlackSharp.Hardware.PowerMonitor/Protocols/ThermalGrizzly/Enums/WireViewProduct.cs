// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Identifies the Thermal Grizzly WireView product reported by the device firmware.
    /// </summary>
    internal enum WireViewProduct : byte
    {
        /// <summary>
        /// Identifies the standard WireView Pro II.
        /// </summary>
        Pro2              = 0x05,

        /// <summary>
        /// Identifies the WireView Pro II Noctua Edition.
        /// </summary>
        Pro2Noctua        = 0x06,

        /// <summary>
        /// Identifies the standard WireView II.
        /// </summary>
        WireView2         = 0x07,

        /// <summary>
        /// Identifies the WireView II Phanteks Edition.
        /// </summary>
        WireView2Phanteks = 0x08,
    }
}
