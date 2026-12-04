// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory volatile data implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryVolatileData
    {
        #region Properties

        /// <summary>
        /// Gets or sets the temperature celsius.
        /// </summary>
        public double? TemperatureCelsius { get; set; }

        /// <summary>
        /// Gets or sets the temperature resolution celsius.
        /// </summary>
        public double? TemperatureResolutionCelsius { get; set; }

        /// <summary>
        /// Gets or sets the raw temperature.
        /// </summary>
        public ushort? RawTemperature { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this instance has thermal sensor.
        /// </summary>
        public bool? HasThermalSensor { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor enabled.
        /// </summary>
        public bool? ThermalSensorEnabled { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor capabilities register.
        /// </summary>
        public ushort? ThermalSensorCapabilitiesRegister { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor configuration register.
        /// </summary>
        public ushort? ThermalSensorConfigurationRegister { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor low limit celsius.
        /// </summary>
        public double? ThermalSensorLowLimitCelsius { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor high limit celsius.
        /// </summary>
        public double? ThermalSensorHighLimitCelsius { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor critical limit celsius.
        /// </summary>
        public double? ThermalSensorCriticalLimitCelsius { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor critical low limit celsius.
        /// </summary>
        public double? ThermalSensorCriticalLowLimitCelsius { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor critical high limit celsius.
        /// </summary>
        public double? ThermalSensorCriticalHighLimitCelsius { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor manufacturer identifier.
        /// </summary>
        public ushort? ThermalSensorManufacturerID { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor device identifier.
        /// </summary>
        public ushort? ThermalSensorDeviceID { get; set; }

        /// <summary>
        /// Gets or sets the thermal sensor status.
        /// </summary>
        public string ThermalSensorStatus { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the temperature source.
        /// </summary>
        public string TemperatureSource { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the PMIC telemetry associated with this instance.
        /// </summary>
        public IReadOnlyList<MemoryPMICTelemetryData> PMICTelemetry { get; set; } = Array.Empty<MemoryPMICTelemetryData>();

        /// <summary>
        /// Gets or sets the timestamp utc.
        /// </summary>
        public DateTime? TimestampUtc { get; set; }

        #endregion
    }
}
