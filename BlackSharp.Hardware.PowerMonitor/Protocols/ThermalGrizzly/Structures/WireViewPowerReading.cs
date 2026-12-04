// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures
{
    /// <summary>
    /// Represents the voltage, current, and power telemetry for one WireView connector pin.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct WireViewPowerReading
    {
        /// <summary>
        /// Contains the raw pin voltage in millivolts.
        /// </summary>
        public short Voltage;

        /// <summary>
        /// Contains the raw pin current in milliamperes.
        /// </summary>
        public uint Current;

        /// <summary>
        /// Contains the raw pin power in milliwatts.
        /// </summary>
        public uint Power;
    }
}
