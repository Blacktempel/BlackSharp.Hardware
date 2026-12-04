// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Specifies configuration used by the memory reader component.
    /// </summary>
    public sealed class MemoryReaderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the maximum slot count.
        /// </summary>
        public int MaximumSlotCount { get; set; } = 8;

        /// <summary>
        /// Gets or sets the maximum SMBus read length.
        /// </summary>
        public int MaximumSMBusReadLength { get; set; } = 32;

        /// <summary>
        /// Gets or sets the SPD data retries.
        /// </summary>
        public int SPDDataRetries { get; set; } = 2;

        /// <summary>
        /// Gets or sets the SPD thermal sensor retries.
        /// </summary>
        public int SPDThermalSensorRetries { get; set; } = 12;

        /// <summary>
        /// Gets or sets the SPD configuration retries.
        /// </summary>
        public int SPDConfigurationRetries { get; set; } = 50;

        /// <summary>
        /// Gets or sets the PMIC probe retries.
        /// </summary>
        public int PMICProbeRetries { get; set; } = 1;

        /// <summary>
        /// Gets or sets the PMIC telemetry retries.
        /// </summary>
        public int PMICTelemetryRetries { get; set; } = 1;

        /// <summary>
        /// Gets or sets the PMICADC selection delay milliseconds.
        /// </summary>
        public int PMICADCSelectionDelayMilliseconds { get; set; } = 10;

        /// <summary>
        /// Gets or sets the PMIC total power selection delay milliseconds.
        /// </summary>
        public int PMICTotalPowerSelectionDelayMilliseconds { get; set; } = 1;

        /// <summary>
        /// Gets or sets the I/O read delay milliseconds.
        /// </summary>
        public int IOReadDelayMilliseconds { get; set; } = 0;

        /// <summary>
        /// Gets or sets the read volatile data.
        /// </summary>
        public bool ReadVolatileData { get; set; } = true;

        /// <summary>
        /// Gets or sets the PMIC telemetry access mode.
        /// </summary>
        public MemoryPMICTelemetryAccessMode PMICTelemetryAccessMode { get; set; } = MemoryPMICTelemetryAccessMode.ActiveTelemetry;

        /// <summary>
        /// Gets or sets the PMIC voltage refresh mode.
        /// </summary>
        public MemoryPMICVoltageRefreshMode PMICVoltageRefreshMode { get; set; } = MemoryPMICVoltageRefreshMode.RoundRobin;

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the memory reader component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public MemoryReaderOptions Clone()
        {
            return new MemoryReaderOptions
            {
                MaximumSlotCount                         = MaximumSlotCount,
                MaximumSMBusReadLength                   = MaximumSMBusReadLength,
                SPDDataRetries                           = SPDDataRetries,
                SPDThermalSensorRetries                  = SPDThermalSensorRetries,
                SPDConfigurationRetries                  = SPDConfigurationRetries,
                PMICProbeRetries                         = PMICProbeRetries,
                PMICTelemetryRetries                     = PMICTelemetryRetries,
                PMICADCSelectionDelayMilliseconds        = PMICADCSelectionDelayMilliseconds,
                PMICTotalPowerSelectionDelayMilliseconds = PMICTotalPowerSelectionDelayMilliseconds,
                IOReadDelayMilliseconds                  = IOReadDelayMilliseconds,
                ReadVolatileData                         = ReadVolatileData,
                PMICTelemetryAccessMode                  = PMICTelemetryAccessMode,
                PMICVoltageRefreshMode                   = PMICVoltageRefreshMode,
            };
        }

        #endregion
    }
}
