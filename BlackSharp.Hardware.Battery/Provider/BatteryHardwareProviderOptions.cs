// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.Battery.Provider
{
    /// <summary>
    /// Configures battery discovery and the destination of the assembly's diagnostic file.
    /// </summary>
    public sealed class BatteryHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the lifecycle policy for battery sensors.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new();

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Creates a copy with independent mutable lifecycle settings.
        /// </summary>
        /// <returns>The copied options.</returns>
        internal BatteryHardwareProviderOptions Clone()
        {
            return new BatteryHardwareProviderOptions
            {
                SensorLifecycleOptions = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                LogFilePath            = LogFilePath,
            };
        }

        #endregion
    }
}
