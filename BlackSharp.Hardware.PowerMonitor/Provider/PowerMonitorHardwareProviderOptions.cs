// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Provider
{
    /// <summary>
    /// Specifies configuration used by the power monitor hardware provider component.
    /// </summary>
    public sealed class PowerMonitorHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include HID devices.
        /// </summary>
        public bool IncludeHIDDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include serial devices.
        /// </summary>
        public bool IncludeSerialDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the enable fan control writes.
        /// </summary>
        public bool EnableFanControlWrites { get; set; }

        /// <summary>
        /// Gets or sets the I/O timeout milliseconds.
        /// </summary>
        public int IOTimeoutMilliseconds { get; set; } = 1500;

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Processes clone for the power monitor hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        internal PowerMonitorHardwareProviderOptions Clone()
        {
            return new PowerMonitorHardwareProviderOptions
            {
                IncludeHIDDevices      = IncludeHIDDevices,
                IncludeSerialDevices   = IncludeSerialDevices,
                EnableFanControlWrites = EnableFanControlWrites,
                IOTimeoutMilliseconds  = IOTimeoutMilliseconds,
                LogFilePath            = LogFilePath,
            };
        }

        #endregion
    }
}
