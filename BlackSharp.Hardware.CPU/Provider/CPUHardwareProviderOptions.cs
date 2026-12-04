// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.CPU.Provider
{
    /// <summary>
    /// Specifies configuration used by the CPU hardware provider component.
    /// </summary>
    public sealed class CPUHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include load sensors.
        /// </summary>
        public bool IncludeLoadSensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include detailed load sensors.
        /// </summary>
        public bool IncludeDetailedLoadSensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include clock sensors.
        /// </summary>
        public bool IncludeClockSensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include ratio sensors.
        /// </summary>
        public bool IncludeRatioSensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include temperature sensors.
        /// </summary>
        public bool IncludeTemperatureSensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include voltage sensors.
        /// </summary>
        public bool IncludeVoltageSensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include power sensors.
        /// </summary>
        public bool IncludePowerSensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include energy sensors.
        /// </summary>
        public bool IncludeEnergySensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include residency sensors.
        /// </summary>
        public bool IncludeResidencySensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include status sensors.
        /// </summary>
        public bool IncludeStatusSensors { get; set; } = true;

        /// <summary>
        /// Gets or sets the include AMD PMT sensors.
        /// </summary>
        public bool IncludeAmdPmtSensors { get; set; } = true;

        /// <summary>
        /// Gets or sets whether Intel last-level cache misses are sampled when a free PMU counter is available.
        /// </summary>
        public bool IncludeIntelLastLevelCacheMisses { get; set; } = true;

        /// <summary>
        /// Gets or sets the clock measurement duration microseconds.
        /// </summary>
        public uint ClockMeasurementDurationMicroseconds { get; set; } = 10000;

        /// <summary>
        /// Gets or sets the AMD host bridge index.
        /// </summary>
        public uint AmdHostBridgeIndex { get; set; }

        /// <summary>
        /// Gets or sets the maximum AMD CCD sensors.
        /// </summary>
        public int MaximumAmdCCDSensors { get; set; } = 16;

        /// <summary>
        /// Gets or sets the sensor lifecycle options.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new();

        /// <summary>
        /// Gets or sets the Linux sysfs root used for CPU discovery and telemetry.
        /// </summary>
        public string LinuxSysfsRoot { get; set; } = "/sys";

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Processes clone for the CPU hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        internal CPUHardwareProviderOptions Clone()
        {
            return new CPUHardwareProviderOptions
            {
                IncludeLoadSensors                   = IncludeLoadSensors,
                IncludeDetailedLoadSensors           = IncludeDetailedLoadSensors,
                IncludeClockSensors                  = IncludeClockSensors,
                IncludeRatioSensors                  = IncludeRatioSensors,
                IncludeTemperatureSensors            = IncludeTemperatureSensors,
                IncludeVoltageSensors                = IncludeVoltageSensors,
                IncludePowerSensors                  = IncludePowerSensors,
                IncludeEnergySensors                 = IncludeEnergySensors,
                IncludeResidencySensors              = IncludeResidencySensors,
                IncludeStatusSensors                 = IncludeStatusSensors,
                IncludeAmdPmtSensors                 = IncludeAmdPmtSensors,
                IncludeIntelLastLevelCacheMisses     = IncludeIntelLastLevelCacheMisses,
                ClockMeasurementDurationMicroseconds = ClockMeasurementDurationMicroseconds,
                AmdHostBridgeIndex                   = AmdHostBridgeIndex,
                MaximumAmdCCDSensors                 = MaximumAmdCCDSensors,
                SensorLifecycleOptions               = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                LinuxSysfsRoot                       = LinuxSysfsRoot,
                LogFilePath                          = LogFilePath,
            };
        }

        #endregion
    }
}
