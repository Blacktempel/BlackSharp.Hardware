// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Enums
{
    /// <summary>
    /// Defines the supported sensor type values.
    /// </summary>
    public enum SensorType
    {
        /// <summary>
        /// Indicates that the sensor type value could not be determined.
        /// </summary>
        Unknown     = 0,

        /// <summary>
        /// Identifies the capacity sensor type option.
        /// </summary>
        Capacity    = 1,

        /// <summary>
        /// Identifies the clock sensor type option.
        /// </summary>
        Clock       = 2,

        /// <summary>
        /// Identifies the current sensor type option.
        /// </summary>
        Current     = 3,

        /// <summary>
        /// Identifies the data sensor type option.
        /// </summary>
        Data        = 4,

        /// <summary>
        /// Identifies the energy sensor type option.
        /// </summary>
        Energy      = 5,

        /// <summary>
        /// Identifies the fan sensor type option.
        /// </summary>
        Fan         = 6,

        /// <summary>
        /// Identifies the flow sensor type option.
        /// </summary>
        Flow        = 7,

        /// <summary>
        /// Identifies the humidity sensor type option.
        /// </summary>
        Humidity    = 8,

        /// <summary>
        /// Identifies the level sensor type option.
        /// </summary>
        Level       = 9,

        /// <summary>
        /// Identifies the load sensor type option.
        /// </summary>
        Load        = 10,

        /// <summary>
        /// Identifies the noise sensor type option.
        /// </summary>
        Noise       = 11,

        /// <summary>
        /// Identifies the power sensor type option.
        /// </summary>
        Power       = 12,

        /// <summary>
        /// Identifies the pressure sensor type option.
        /// </summary>
        Pressure    = 13,

        /// <summary>
        /// Identifies the temperature sensor type option.
        /// </summary>
        Temperature = 14,

        /// <summary>
        /// Identifies the throughput sensor type option.
        /// </summary>
        Throughput  = 15,

        /// <summary>
        /// Identifies the time sensor type option.
        /// </summary>
        Time        = 16,

        /// <summary>
        /// Identifies the voltage sensor type option.
        /// </summary>
        Voltage     = 17,

        /// <summary>
        /// Identifies the other sensor type option.
        /// </summary>
        Other       = 255,
    }
}
