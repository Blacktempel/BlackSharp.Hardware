// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Specifies configuration used by the embedded controller hardware provider component.
    /// </summary>
    public sealed class EmbeddedControllerHardwareProviderOptions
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
        /// Gets or sets the include super I/O fan control fallback.
        /// </summary>
        public bool IncludeSuperIOFanControlFallback { get; set; } = true;

        /// <summary>
        /// Gets or sets the sensor lifecycle options.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new();

        /// <summary>
        /// Gets or sets the Linux hwmon class directory used for embedded-controller discovery.
        /// </summary>
        public string LinuxHwmonPath { get; set; } = "/sys/class/hwmon";

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        /// <summary>
        /// Gets or sets an optional validated Lenovo Legion EC transport.
        /// </summary>
        /// <remarks>
        /// The transport supplies session-scoped curve capture and restoration.
        /// A driver-device constructor supplies the default transport when this property is null.
        /// </remarks>
        public ILenovoLegionEcAccess LenovoLegionAccess { get; set; }

        /// <summary>
        /// Gets or sets the mainboard identity source for embedded-controller profile selection.
        /// Null uses the current operating system's SMBIOS provider.
        /// </summary>
        public IMainboardIdentityProvider MainboardIdentityProvider { get; set; }

        /// <summary>
        /// Gets or sets an optional read-only ChromeOS embedded-controller transport.
        /// </summary>
        internal IChromeOsEcAccess ChromeOsEcAccess { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Copies provider settings and retains the configured access implementation by reference.
        /// </summary>
        /// <returns>The copied options with sensor lifecycle settings.</returns>
        internal EmbeddedControllerHardwareProviderOptions Clone()
        {
            return new EmbeddedControllerHardwareProviderOptions
            {
                IncludeHiddenSensors                = IncludeHiddenSensors,
                EnableFanControlWrites              = EnableFanControlWrites,
                EnableFanCurveWrites                = EnableFanCurveWrites,
                EnableFanControlConfigurationWrites = EnableFanControlConfigurationWrites,
                IncludeSuperIOFanControlFallback    = IncludeSuperIOFanControlFallback,
                SensorLifecycleOptions              = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                LinuxHwmonPath                      = LinuxHwmonPath,
                LogFilePath                         = LogFilePath,
                LenovoLegionAccess                  = LenovoLegionAccess,
                MainboardIdentityProvider           = MainboardIdentityProvider,
                ChromeOsEcAccess                    = ChromeOsEcAccess,
            };
        }

        #endregion
    }
}
