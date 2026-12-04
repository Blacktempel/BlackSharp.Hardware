// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory volatile data merger implementation used by the hardware monitoring system.
    /// </summary>
    internal static class MemoryVolatileDataMerger
    {
        #region Public

        /// <summary>
        /// Processes merge probe and refresh for the memory volatile data merger component.
        /// </summary>
        /// <param name="probeData">The probe data used by the operation.</param>
        /// <param name="refreshData">The refresh data used by the operation.</param>
        /// <returns>The value produced by merge probe and refresh.</returns>
        public static MemoryVolatileData MergeProbeAndRefresh(MemoryVolatileData probeData, MemoryVolatileData refreshData)
        {
            // Probe data contains stable capabilities and limits, while refresh data contains current temperature and
            // PMIC samples. Start from the probe snapshot and overlay only values actually supplied by the refresh.
            var result = Clone(probeData);

            if (refreshData == null)
            {
                return result;
            }

            if (refreshData.HasThermalSensor.HasValue)
            {
                result.HasThermalSensor = refreshData.HasThermalSensor;
            }

            if (refreshData.ThermalSensorEnabled.HasValue)
            {
                result.ThermalSensorEnabled = refreshData.ThermalSensorEnabled;
            }

            if (!string.IsNullOrWhiteSpace(refreshData.TemperatureSource))
            {
                result.TemperatureSource = refreshData.TemperatureSource;
            }

            if (refreshData.TemperatureResolutionCelsius.HasValue)
            {
                result.TemperatureResolutionCelsius = refreshData.TemperatureResolutionCelsius;
            }

            // A refresh can also complete a thermal probe that has not succeeded yet.
            result.ThermalSensorLowLimitCelsius          = refreshData.ThermalSensorLowLimitCelsius          ?? result.ThermalSensorLowLimitCelsius;
            result.ThermalSensorHighLimitCelsius         = refreshData.ThermalSensorHighLimitCelsius         ?? result.ThermalSensorHighLimitCelsius;
            result.ThermalSensorCriticalLimitCelsius     = refreshData.ThermalSensorCriticalLimitCelsius     ?? result.ThermalSensorCriticalLimitCelsius;
            result.ThermalSensorCriticalLowLimitCelsius  = refreshData.ThermalSensorCriticalLowLimitCelsius  ?? result.ThermalSensorCriticalLowLimitCelsius;
            result.ThermalSensorCriticalHighLimitCelsius = refreshData.ThermalSensorCriticalHighLimitCelsius ?? result.ThermalSensorCriticalHighLimitCelsius;

            if (!string.IsNullOrEmpty(refreshData.ThermalSensorStatus))
            {
                result.ThermalSensorStatus = refreshData.ThermalSensorStatus;
            }

            // A null live temperature is meaningful: the sensor was present but unavailable during this refresh.
            result.RawTemperature     = refreshData.RawTemperature;
            result.TemperatureCelsius = refreshData.TemperatureCelsius;

            if (refreshData.PMICTelemetry != null && refreshData.PMICTelemetry.Count > 0)
            {
                result.PMICTelemetry = refreshData.PMICTelemetry.ToArray();
            }

            if (refreshData.TimestampUtc.HasValue)
            {
                result.TimestampUtc = refreshData.TimestampUtc;
            }

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes clone for the memory volatile data merger component.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <returns>The value produced by clone.</returns>
        private static MemoryVolatileData Clone(MemoryVolatileData source)
        {
            if (source == null)
            {
                return new MemoryVolatileData();
            }

            return new MemoryVolatileData
            {
                TemperatureCelsius                    = source.TemperatureCelsius,
                TemperatureResolutionCelsius          = source.TemperatureResolutionCelsius,
                RawTemperature                        = source.RawTemperature,
                HasThermalSensor                      = source.HasThermalSensor,
                ThermalSensorEnabled                  = source.ThermalSensorEnabled,
                ThermalSensorCapabilitiesRegister     = source.ThermalSensorCapabilitiesRegister,
                ThermalSensorConfigurationRegister    = source.ThermalSensorConfigurationRegister,
                ThermalSensorLowLimitCelsius          = source.ThermalSensorLowLimitCelsius,
                ThermalSensorHighLimitCelsius         = source.ThermalSensorHighLimitCelsius,
                ThermalSensorCriticalLimitCelsius     = source.ThermalSensorCriticalLimitCelsius,
                ThermalSensorCriticalLowLimitCelsius  = source.ThermalSensorCriticalLowLimitCelsius,
                ThermalSensorCriticalHighLimitCelsius = source.ThermalSensorCriticalHighLimitCelsius,
                ThermalSensorManufacturerID           = source.ThermalSensorManufacturerID,
                ThermalSensorDeviceID                 = source.ThermalSensorDeviceID,
                ThermalSensorStatus                   = source.ThermalSensorStatus,
                TemperatureSource                     = source.TemperatureSource,
                PMICTelemetry                         = source.PMICTelemetry != null
                    ? source.PMICTelemetry.ToArray()
                    : Array.Empty<MemoryPMICTelemetryData>(),
                TimestampUtc                          = source.TimestampUtc,
            };
        }

        #endregion
    }
}
