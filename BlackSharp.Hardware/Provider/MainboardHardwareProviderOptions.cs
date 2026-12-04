// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.Provider
{
    /// <summary>
    /// Specifies configuration used by the mainboard hardware provider component.
    /// </summary>
    public sealed class MainboardHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include hidden sensors.
        /// </summary>
        public bool IncludeHiddenSensors { get; set; }

        /// <summary>
        /// Gets or sets the include embedded controller.
        /// </summary>
        public bool IncludeEmbeddedController { get; set; } = true;

        /// <summary>
        /// Gets or sets whether uncategorized hardware is included.
        /// </summary>
        public bool IncludeOther { get; set; } = true;

        /// <summary>
        /// Gets or sets the include super I/O.
        /// </summary>
        public bool IncludeSuperIO { get; set; } = true;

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
        /// Gets or sets the Linux hwmon class directory used for mainboard-sensor discovery.
        /// </summary>
        public string LinuxHwmonPath { get; set; } = "/sys/class/hwmon";

        /// <summary>
        /// Gets or sets the optional identity source for mainboard sensor readers, fan controls and Legion discovery.
        /// </summary>
        internal IMainboardIdentityProvider MainboardIdentityProvider { get; set; }

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        /// <summary>
        /// Gets or sets an optional destination for the embedded-controller assembly's diagnostic file.
        /// </summary>
        public string EmbeddedControllerLogFilePath { get; set; }

        /// <summary>
        /// Gets or sets an optional destination for the SuperIO assembly's diagnostic file.
        /// </summary>
        public string SuperIOLogFilePath { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Processes clone for the mainboard hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        internal MainboardHardwareProviderOptions Clone()
        {
            return new MainboardHardwareProviderOptions
            {
                IncludeHiddenSensors                = IncludeHiddenSensors,
                IncludeEmbeddedController           = IncludeEmbeddedController,
                IncludeOther                        = IncludeOther,
                IncludeSuperIO                      = IncludeSuperIO,
                EnableFanControlWrites              = EnableFanControlWrites,
                EnableFanCurveWrites                = EnableFanCurveWrites,
                EnableFanControlConfigurationWrites = EnableFanControlConfigurationWrites,
                SensorLifecycleOptions              = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                LinuxHwmonPath                      = LinuxHwmonPath,
                MainboardIdentityProvider           = MainboardIdentityProvider,
                LogFilePath                         = LogFilePath,
                EmbeddedControllerLogFilePath       = EmbeddedControllerLogFilePath,
                SuperIOLogFilePath                  = SuperIOLogFilePath,
            };
        }

        #endregion
    }
}
