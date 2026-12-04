// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Enums
{
    /// <summary>
    /// Defines the supported power monitor protocol values.
    /// </summary>
    public enum PowerMonitorProtocol
    {
        /// <summary>
        /// Indicates that the power monitor protocol value could not be determined.
        /// </summary>
        Unknown                    = 0,

        /// <summary>
        /// Identifies the Thermal Grizzly WireView Pro II power monitor protocol.
        /// </summary>
        ThermalGrizzlyWireViewPro2 = 1,

        /// <summary>
        /// Identifies the Thermal Grizzly WireView II power monitor protocol.
        /// </summary>
        ThermalGrizzlyWireView2    = 2,

        /// <summary>
        /// Identifies the Aqua Computer AMPINEL HID power monitor protocol.
        /// </summary>
        AquaComputerAmpinelHID     = 3,
    }
}
