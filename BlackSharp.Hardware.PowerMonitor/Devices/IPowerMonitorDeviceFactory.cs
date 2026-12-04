// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PowerMonitor.Devices
{
    /// <summary>
    /// Resolves power-monitor protocols for enumerated HID and serial endpoints.
    /// </summary>
    internal interface IPowerMonitorDeviceFactory
    {
        #region Public

        /// <summary>
        /// Creates a power-monitor device for a supported HID endpoint.
        /// </summary>
        /// <param name="device">The HID endpoint descriptor.</param>
        /// <param name="options">The device settings.</param>
        /// <returns>The device, or <see langword="null"/> when the endpoint is not recognized.</returns>
        IPowerMonitorDevice Create(HIDDevice device, PowerMonitorHardwareProviderOptions options);

        /// <summary>
        /// Identifies the power-monitor protocol of a serial endpoint and creates the device.
        /// </summary>
        /// <param name="device">The serial endpoint descriptor.</param>
        /// <param name="options">The device settings.</param>
        /// <returns>The device, or <see langword="null"/> when the endpoint is not recognized.</returns>
        IPowerMonitorDevice Create(SerialDeviceInfo device, PowerMonitorHardwareProviderOptions options);

        #endregion
    }
}
