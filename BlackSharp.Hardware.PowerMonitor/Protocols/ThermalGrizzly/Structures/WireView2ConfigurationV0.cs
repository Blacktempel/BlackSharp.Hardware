// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures
{
    /// <summary>
    /// Represents the WireView II configuration layout reported as protocol version 0.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4, CharSet = CharSet.Ansi)]
    internal struct WireView2ConfigurationV0
    {
        /// <summary>
        /// Contains the configuration checksum.
        /// </summary>
        public ushort CRC;

        /// <summary>
        /// Contains the firmware-reported configuration version.
        /// </summary>
        public byte Version;

        /// <summary>
        /// Contains the fixed-width device-friendly name.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] FriendlyName;

        /// <summary>
        /// Contains the encoded fault-buzzer enable setting.
        /// </summary>
        public ushort FaultBuzzerEnable;

        /// <summary>
        /// Contains the encoded soft-power fault action setting.
        /// </summary>
        public ushort FaultSoftPowerEnable;

        /// <summary>
        /// Contains the encoded hard-power fault action setting.
        /// </summary>
        public ushort FaultHardPowerEnable;

        /// <summary>
        /// Contains the configured temperature fault threshold.
        /// </summary>
        public short TemperatureFaultThreshold;

        /// <summary>
        /// Contains the configured total-current fault threshold.
        /// </summary>
        public byte OvercurrentFaultThreshold;

        /// <summary>
        /// Contains the configured per-wire overcurrent fault threshold.
        /// </summary>
        public byte WireOvercurrentFaultThreshold;

        /// <summary>
        /// Contains the configured overpower fault threshold.
        /// </summary>
        public ushort OverpowerFaultThreshold;

        /// <summary>
        /// Contains the configured current-imbalance fault threshold.
        /// </summary>
        public byte CurrentImbalanceFaultThreshold;

        /// <summary>
        /// Contains the minimum load at which current-imbalance detection is active.
        /// </summary>
        public byte CurrentImbalanceFaultMinimumLoad;

        /// <summary>
        /// Contains the delay before a configured shutdown action is applied.
        /// </summary>
        public byte ShutdownWaitTime;

        /// <summary>
        /// Contains the measurement averaging interval.
        /// </summary>
        public WireViewAveragingInterval Average;
    }
}
