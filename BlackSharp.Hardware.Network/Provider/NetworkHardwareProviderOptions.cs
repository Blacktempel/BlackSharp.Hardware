// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.Network.Provider
{
    /// <summary>
    /// Specifies configuration used by the network hardware provider component.
    /// </summary>
    public sealed class NetworkHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include loopback interfaces.
        /// </summary>
        public bool IncludeLoopbackInterfaces { get; set; }

        /// <summary>
        /// Gets or sets the include tunnel interfaces.
        /// </summary>
        public bool IncludeTunnelInterfaces { get; set; }

        /// <summary>
        /// Gets or sets the include virtual interfaces.
        /// </summary>
        public bool IncludeVirtualInterfaces { get; set; }

        /// <summary>
        /// Gets or sets the include inactive interfaces.
        /// </summary>
        public bool IncludeInactiveInterfaces { get; set; }

        /// <summary>
        /// Gets or sets the include hidden or filter interfaces.
        /// </summary>
        public bool IncludeHiddenOrFilterInterfaces { get; set; }

        /// <summary>
        /// Gets or sets the enable hardware change monitoring.
        /// </summary>
        public bool EnableHardwareChangeMonitoring { get; set; } = true;

        /// <summary>
        /// Gets or sets the hardware change debounce milliseconds.
        /// </summary>
        public int HardwareChangeDebounceMilliseconds { get; set; } = 250;

        /// <summary>
        /// Gets or sets the maximum interfaces.
        /// </summary>
        public int MaximumInterfaces { get; set; } = int.MaxValue;

        /// <summary>
        /// Gets or sets the sensor lifecycle options.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new SensorLifecycleOptions();

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the network hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public NetworkHardwareProviderOptions Clone()
        {
            return new NetworkHardwareProviderOptions
            {
                IncludeLoopbackInterfaces          = IncludeLoopbackInterfaces,
                IncludeTunnelInterfaces            = IncludeTunnelInterfaces,
                IncludeVirtualInterfaces           = IncludeVirtualInterfaces,
                IncludeInactiveInterfaces          = IncludeInactiveInterfaces,
                IncludeHiddenOrFilterInterfaces    = IncludeHiddenOrFilterInterfaces,
                EnableHardwareChangeMonitoring     = EnableHardwareChangeMonitoring,
                HardwareChangeDebounceMilliseconds = HardwareChangeDebounceMilliseconds,
                MaximumInterfaces                  = MaximumInterfaces,
                SensorLifecycleOptions             = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                LogFilePath                        = LogFilePath,
            };
        }

        #endregion
    }
}
