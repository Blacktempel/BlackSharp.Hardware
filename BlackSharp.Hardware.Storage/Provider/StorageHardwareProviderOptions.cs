// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Storage.Hardware;

namespace BlackSharp.Hardware.Storage.Provider
{
    /// <summary>
    /// Specifies configuration used by the storage hardware provider component.
    /// </summary>
    public sealed class StorageHardwareProviderOptions
    {
        #region Fields

        /// <summary>
        /// Defines the default SMART update cycle interval used when no explicit value is supplied.
        /// </summary>
        public const int DefaultSmartUpdateCycleInterval = 1;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the enable hardware change monitoring.
        /// </summary>
        public bool EnableHardwareChangeMonitoring { get; set; } = true;

        /// <summary>
        /// Gets or sets whether Microsoft Storage Spaces pools are exposed as hardware.
        /// </summary>
        /// <remarks>
        /// Disabled by default. Storage Spaces enumeration has not been tested with every version of the Spaceport driver.
        /// </remarks>
        public bool EnableStorageSpacesHardware { get; set; } = false;

        /// <summary>
        /// Gets or sets whether USB storage devices are excluded from discovery, refreshes, wake-up and monitoring.
        /// </summary>
        /// <remarks>
        /// Disabled by default. The provider applies this value to the process-wide <see cref="Storage.ExcludeUsbDevices"/>
        /// setting before starting storage-change monitoring.
        /// </remarks>
        public bool ExcludeUsbDevices { get; set; } = false;

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        /// <summary>
        /// Gets or sets the sensor lifecycle options.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new();

        /// <summary>
        /// Gets or sets the SMART update cycle interval.
        /// </summary>
        public int SmartUpdateCycleInterval { get; set; } =
            DefaultSmartUpdateCycleInterval;

        /// <summary>
        /// Gets or sets the optional storage device access used by the provider.
        /// </summary>
        internal IStorageDeviceAccess DeviceAccess { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the storage hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public StorageHardwareProviderOptions Clone()
        {
            return new StorageHardwareProviderOptions
            {
                EnableHardwareChangeMonitoring = EnableHardwareChangeMonitoring,
                EnableStorageSpacesHardware    = EnableStorageSpacesHardware,
                ExcludeUsbDevices              = ExcludeUsbDevices,
                LogFilePath                    = LogFilePath,
                SensorLifecycleOptions         = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                SmartUpdateCycleInterval       = SmartUpdateCycleInterval,
                DeviceAccess                   = DeviceAccess,
            };
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes validate for the storage hardware provider component.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <see cref="SmartUpdateCycleInterval"/> is outside the supported range.
        /// </exception>
        internal void Validate()
        {
            if (SmartUpdateCycleInterval < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(SmartUpdateCycleInterval),
                    "The SMART update cycle interval must be at least one.");
            }
        }

        #endregion
    }
}
