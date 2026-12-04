// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.GPU.Provider
{
    /// <summary>
    /// Specifies configuration used by the GPU hardware provider component.
    /// </summary>
    public sealed class GPUHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include unknown database devices.
        /// </summary>
        public bool IncludeUnknownDatabaseDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the enable fan control writes.
        /// </summary>
        public bool EnableFanControlWrites { get; set; }

        /// <summary>
        /// Gets or sets the maximum adapters.
        /// </summary>
        public int MaximumAdapters { get; set; } = 16;

        /// <summary>
        /// Gets or sets the sensor lifecycle options.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new();

        /// <summary>
        /// Gets or sets the Linux sysfs root used for GPU discovery and telemetry.
        /// </summary>
        public string LinuxSysfsRoot { get; set; } = "/sys";

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the GPU hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public GPUHardwareProviderOptions Clone()
        {
            return new GPUHardwareProviderOptions
            {
                IncludeUnknownDatabaseDevices = IncludeUnknownDatabaseDevices,
                EnableFanControlWrites        = EnableFanControlWrites,
                MaximumAdapters               = MaximumAdapters,
                SensorLifecycleOptions        = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                LinuxSysfsRoot                = LinuxSysfsRoot,
                LogFilePath                   = LogFilePath,
            };
        }

        #endregion
    }
}
