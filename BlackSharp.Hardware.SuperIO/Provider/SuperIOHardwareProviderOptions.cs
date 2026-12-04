// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Specifies configuration used by the super I/O hardware provider component.
    /// </summary>
    public sealed class SuperIOHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include hidden sensors.
        /// </summary>
        public bool IncludeHiddenSensors { get; set; }

        /// <summary>
        /// Gets or sets the enable fan control writes.
        /// </summary>
        public bool EnableFanControlWrites { get; set; }

        /// <summary>
        /// Gets or sets the enable fan curve writes.
        /// </summary>
        public bool EnableFanCurveWrites { get; set; }

        /// <summary>
        /// Gets or sets the enable fan control configuration writes.
        /// </summary>
        public bool EnableFanControlConfigurationWrites { get; set; }

        /// <summary>
        /// Gets or sets the sensor lifecycle options.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new();

        /// <summary>
        /// Gets or sets the Linux hwmon class directory used for Super I/O discovery.
        /// </summary>
        public string LinuxHwmonPath { get; set; } = "/sys/class/hwmon";

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Processes clone for the super I/O hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        internal SuperIOHardwareProviderOptions Clone()
        {
            return new SuperIOHardwareProviderOptions
            {
                IncludeHiddenSensors                = IncludeHiddenSensors,
                EnableFanControlWrites              = EnableFanControlWrites,
                EnableFanCurveWrites                = EnableFanCurveWrites,
                EnableFanControlConfigurationWrites = EnableFanControlConfigurationWrites,
                SensorLifecycleOptions              = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                LinuxHwmonPath                      = LinuxHwmonPath,
                LogFilePath                         = LogFilePath,
            };
        }

        #endregion
    }
}
