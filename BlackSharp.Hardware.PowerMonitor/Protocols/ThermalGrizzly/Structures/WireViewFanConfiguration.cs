// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures
{
    /// <summary>
    /// Represents the fan-controller configuration embedded in WireView Pro II configuration records.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct WireViewFanConfiguration
    {
        /// <summary>
        /// Contains the active fan-control mode.
        /// </summary>
        public WireViewFanMode Mode;

        /// <summary>
        /// Contains the temperature source used by curve control.
        /// </summary>
        public WireViewTemperatureSource TemperatureSource;

        /// <summary>
        /// Contains the minimum fan duty percentage.
        /// </summary>
        public byte MinimumDuty;

        /// <summary>
        /// Contains the maximum fan duty percentage.
        /// </summary>
        public byte MaximumDuty;

        /// <summary>
        /// Contains the lower temperature bound in tenths of a degree Celsius.
        /// </summary>
        public short MinimumTemperature;

        /// <summary>
        /// Contains the upper temperature bound in tenths of a degree Celsius.
        /// </summary>
        public short MaximumTemperature;
    }
}
