// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures
{
    /// <summary>
    /// Represents a complete WireView Pro II telemetry response.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct WireViewPro2SensorFrame
    {
        /// <summary>
        /// Contains the connector and external temperatures in tenths of a degree Celsius.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public short[] Temperatures;

        /// <summary>
        /// Contains the internal supply voltage in millivolts.
        /// </summary>
        public ushort InternalSupplyVoltage;

        /// <summary>
        /// Contains the reported fan duty percentage.
        /// </summary>
        public byte FanDuty;

        /// <summary>
        /// Contains the per-pin voltage, current, and power readings.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
        public WireViewPowerReading[] PowerReadings;

        /// <summary>
        /// Contains the total power in milliwatts.
        /// </summary>
        public uint TotalPower;

        /// <summary>
        /// Contains the total current in milliamperes.
        /// </summary>
        public uint TotalCurrent;

        /// <summary>
        /// Contains the average pin voltage in millivolts.
        /// </summary>
        public ushort AverageVoltage;

        /// <summary>
        /// Contains the detected power-cable capability.
        /// </summary>
        public WireViewPowerCapability PowerCapability;

        /// <summary>
        /// Contains the currently active fault bit mask.
        /// </summary>
        public ushort FaultStatus;

        /// <summary>
        /// Contains the latched fault-history bit mask.
        /// </summary>
        public ushort FaultLog;
    }
}
