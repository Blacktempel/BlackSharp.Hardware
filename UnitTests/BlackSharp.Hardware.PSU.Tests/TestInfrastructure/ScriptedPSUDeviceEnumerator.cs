// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PSU.Tests.TestInfrastructure
{
    /// <summary>
    /// Supplies fixture endpoints or simulates an enumeration failure.
    /// </summary>
    internal sealed class ScriptedPSUDeviceEnumerator : IHIDDeviceEnumerator, ISerialDeviceEnumerator, IUSBXpressDeviceEnumerator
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
        /// Gets or sets the USBXpress fixtures to return.
        /// </summary>
        public IReadOnlyList<USBXpressDeviceInfo> USBXpressDevices { get; set; } = Array.Empty<USBXpressDeviceInfo>();

        /// <summary>
        /// Gets or sets whether enumeration throws for every transport.
        /// </summary>
        public bool FailEnumeration { get; set; }

        #endregion

        #region Private

        /// <summary>
        /// Returns the fixture result for a transport unless enumeration is configured to fail.
        /// </summary>
        /// <typeparam name="T">The endpoint descriptor type.</typeparam>
        /// <param name="fixtures">The endpoint fixtures to return.</param>
        /// <returns>The supplied fixtures.</returns>
        /// <exception cref="InvalidOperationException">Thrown when enumeration failure is enabled.</exception>
        private IReadOnlyList<T> GetFixtures<T>(IReadOnlyList<T> fixtures)
        {
            if (FailEnumeration)
            {
                throw new InvalidOperationException("Simulated device enumeration failure.");
            }

            return fixtures;
        }

        /// <inheritdoc/>
        IReadOnlyList<HIDDevice> IHIDDeviceEnumerator.GetDevices()
        {
            return GetFixtures(HIDDevices);
        }

        /// <inheritdoc/>
        IReadOnlyList<SerialDeviceInfo> ISerialDeviceEnumerator.GetDevices()
        {
            return GetFixtures(SerialDevices);
        }

        /// <inheritdoc/>
        IReadOnlyList<USBXpressDeviceInfo> IUSBXpressDeviceEnumerator.GetDevices()
        {
            return GetFixtures(USBXpressDevices);
        }

        #endregion
    }
}
