// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Display.Provider
{
    /// <summary>
    /// Specifies configuration used by the display hardware provider component.
    /// </summary>
    public sealed class DisplayHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the enable physical monitor queries.
        /// </summary>
        public bool EnablePhysicalMonitorQueries { get; set; } = true;

        /// <summary>
        /// Gets or sets whether to query DDC/CI VCP brightness and power values.
        /// Disabled by default because a query may wake a display.
        /// </summary>
        public bool EnableVCPQueries { get; set; } = false;

        /// <summary>
        /// Gets or sets the enable hardware change monitoring.
        /// </summary>
        public bool EnableHardwareChangeMonitoring { get; set; } = true;

        /// <summary>
        /// Gets or sets the hardware change polling interval milliseconds.
        /// </summary>
        public int HardwareChangePollingIntervalMilliseconds { get; set; } = 1000;

        /// <summary>
        /// Gets or sets the include disconnected displays.
        /// </summary>
        public bool IncludeDisconnectedDisplays { get; set; } = false;

        /// <summary>
        /// Gets or sets the include raw EDID information.
        /// </summary>
        public bool IncludeRawEDIDInformation { get; set; } = false;

        /// <summary>
        /// Gets or sets the maximum displays.
        /// </summary>
        public int MaximumDisplays { get; set; } = 32;

        /// <summary>
        /// Gets or sets the Linux DRM class directory used to discover connected displays.
        /// </summary>
        public string LinuxDrmPath { get; set; } = "/sys/class/drm";

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the display hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public DisplayHardwareProviderOptions Clone()
        {
            return new DisplayHardwareProviderOptions
            {
                EnablePhysicalMonitorQueries              = EnablePhysicalMonitorQueries,
                EnableVCPQueries                          = EnableVCPQueries,
                EnableHardwareChangeMonitoring            = EnableHardwareChangeMonitoring,
                HardwareChangePollingIntervalMilliseconds = HardwareChangePollingIntervalMilliseconds,
                IncludeDisconnectedDisplays               = IncludeDisconnectedDisplays,
                IncludeRawEDIDInformation                 = IncludeRawEDIDInformation,
                MaximumDisplays                           = MaximumDisplays,
                LinuxDrmPath                              = LinuxDrmPath,
                LogFilePath                               = LogFilePath,
            };
        }

        #endregion
    }
}
