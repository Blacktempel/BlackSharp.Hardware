// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Mutexes;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Provider
{
    /// <summary>
    /// Specifies configuration used by the PSU hardware provider component.
    /// </summary>
    public sealed class PSUHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include HID devices.
        /// </summary>
        public bool IncludeHIDDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include USB xpress devices.
        /// </summary>
        public bool IncludeUSBXpressDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include serial devices.
        /// </summary>
        public bool IncludeSerialDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the enable fan control writes.
        /// </summary>
        public bool EnableFanControlWrites { get; set; }

        /// <summary>
        /// Gets or sets the Corsair HID zero RPM duty threshold percent.
        /// </summary>
        public int CorsairHIDZeroRPMDutyThresholdPercent { get; set; } = 30;

        /// <summary>
        /// Gets or sets the Corsair USB xpress zero RPM duty threshold percent.
        /// </summary>
        public int CorsairUSBXpressZeroRPMDutyThresholdPercent { get; set; } = 15;

        /// <summary>
        /// Gets or sets the I/O timeout milliseconds.
        /// </summary>
        public int IOTimeoutMilliseconds { get; set; } = 1500;

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        /// <summary>
        /// Gets or sets an alternate HID connection source for this provider.
        /// </summary>
        internal IPSUHIDConnectionFactory HIDConnectionFactory { get; set; }

        /// <summary>
        /// Gets or sets the mutex for Corsair Link access. A <see langword="null"/> value selects the shared system mutex.
        /// </summary>
        internal WorldMutex CorsairLinkAccessMutex { get; set; }

        /// <summary>
        /// Gets or sets an alternate serial transport source for this provider.
        /// </summary>
        internal ISerialPSUStreamFactory SerialStreamFactory { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Creates a report connection with the configured timeout.
        /// </summary>
        /// <param name="device">The HID endpoint to open.</param>
        /// <returns>The connection for the specified endpoint.</returns>
        internal IHIDReportConnection CreateHIDConnection(HIDDevice device)
        {
            return HIDConnectionFactory == null
                 ? new HIDDeviceConnection    (device, IOTimeoutMilliseconds)
                 : HIDConnectionFactory.Create(device, IOTimeoutMilliseconds);
        }

        /// <summary>
        /// Processes clone for the PSU hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        internal PSUHardwareProviderOptions Clone()
        {
            return new PSUHardwareProviderOptions
            {
                IncludeHIDDevices                           = IncludeHIDDevices,
                IncludeUSBXpressDevices                     = IncludeUSBXpressDevices,
                IncludeSerialDevices                        = IncludeSerialDevices,
                EnableFanControlWrites                      = EnableFanControlWrites,
                CorsairHIDZeroRPMDutyThresholdPercent       = CorsairHIDZeroRPMDutyThresholdPercent,
                CorsairUSBXpressZeroRPMDutyThresholdPercent = CorsairUSBXpressZeroRPMDutyThresholdPercent,
                IOTimeoutMilliseconds                       = IOTimeoutMilliseconds,
                LogFilePath                                 = LogFilePath,
                HIDConnectionFactory                        = HIDConnectionFactory,
                CorsairLinkAccessMutex                      = CorsairLinkAccessMutex,
                SerialStreamFactory                         = SerialStreamFactory,
            };
        }

        #endregion
    }
}
