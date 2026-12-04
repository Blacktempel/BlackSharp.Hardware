// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.HID;
using BlackSharp.IO.Ports;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PowerMonitor.Tests.Provider
{
    /// <summary>
    /// Supplies fixture endpoints for power-monitor discovery.
    /// </summary>
    internal sealed class PowerMonitorTestDeviceEnumerator : IHIDDeviceEnumerator, ISerialDeviceEnumerator
    {
        #region Properties

        /// <summary>
        /// Gets or sets the HID fixtures to return.
        /// </summary>
        public IReadOnlyList<HIDDevice> HIDDevices { get; set; } = Array.Empty<HIDDevice>();

        /// <summary>
        /// Gets or sets the serial fixtures to return.
        /// </summary>
        public IReadOnlyList<SerialDeviceInfo> SerialDevices { get; set; } = Array.Empty<SerialDeviceInfo>();

        /// <summary>
        /// Gets or sets whether HID enumeration fails.
        /// </summary>
        public bool FailHIDEnumeration { get; set; }

        /// <summary>
        /// Gets or sets whether serial enumeration fails.
        /// </summary>
        public bool FailSerialEnumeration { get; set; }

        #endregion

        #region Private

        /// <inheritdoc/>
        IReadOnlyList<HIDDevice> IHIDDeviceEnumerator.GetDevices()
        {
            return FailHIDEnumeration
                ? throw new IOException("Simulated HID enumeration failure.")
                : HIDDevices;
        }

        /// <inheritdoc/>
        IReadOnlyList<SerialDeviceInfo> ISerialDeviceEnumerator.GetDevices()
        {
            return FailSerialEnumeration
                ? throw new IOException("Simulated serial enumeration failure.")
                : SerialDevices;
        }

        #endregion
    }
}
