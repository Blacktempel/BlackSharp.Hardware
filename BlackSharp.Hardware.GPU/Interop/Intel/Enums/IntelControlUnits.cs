// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel control units values.
    /// </summary>
    internal enum IntelControlUnits
    {
        /// <summary>
        /// Identifies the frequency M hz Intel control units option.
        /// </summary>
        FrequencyMHz       = 0,

        /// <summary>
        /// Identifies the voltage volts Intel control units option.
        /// </summary>
        VoltageVolts       = 3,

        /// <summary>
        /// Identifies the power watts Intel control units option.
        /// </summary>
        PowerWatts         = 4,

        /// <summary>
        /// Identifies the temperature celsius Intel control units option.
        /// </summary>
        TemperatureCelsius = 5,

        /// <summary>
        /// Identifies the energy joules Intel control units option.
        /// </summary>
        EnergyJoules       = 6,

        /// <summary>
        /// Identifies the time seconds Intel control units option.
        /// </summary>
        TimeSeconds        = 7,

        /// <summary>
        /// Identifies the memory bytes Intel control units option.
        /// </summary>
        MemoryBytes        = 8,

        /// <summary>
        /// Identifies the angular speed RPM Intel control units option.
        /// </summary>
        AngularSpeedRpm    = 9,

        /// <summary>
        /// Identifies the power milliwatts Intel control units option.
        /// </summary>
        PowerMilliwatts    = 10,

        /// <summary>
        /// Identifies the percent Intel control units option.
        /// </summary>
        Percent            = 11,

        /// <summary>
        /// Identifies the memory speed gbps Intel control units option.
        /// </summary>
        MemorySpeedGbps    = 12,

        /// <summary>
        /// Identifies the voltage millivolts Intel control units option.
        /// </summary>
        VoltageMillivolts  = 13,

        /// <summary>
        /// Identifies the bandwidth mbps Intel control units option.
        /// </summary>
        BandwidthMbps      = 14,

        /// <summary>
        /// Indicates that the Intel control units value could not be determined.
        /// </summary>
        Unknown            = 0x4800FFFF,
    }
}
