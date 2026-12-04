// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.HID;
using BlackSharp.IO.Ports;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.Cooler.Tests.TestInfrastructure
{
    /// <summary>
    /// Returns fixture descriptors or simulates a failure during device enumeration.
    /// </summary>
    internal sealed class ScriptedCoolerDeviceEnumerator : IHIDDeviceEnumerator, ISerialDeviceEnumerator
    {
        #region Properties

        /// <summary>
        /// Gets or sets the HID fixture descriptors.
        /// </summary>
        public IReadOnlyList<HIDDevice> HIDDevices { get; set; } = Array.Empty<HIDDevice>();

        /// <summary>
        /// Gets or sets the serial fixture descriptors.
        /// </summary>
        public IReadOnlyList<SerialDeviceInfo> SerialDevices { get; set; } = Array.Empty<SerialDeviceInfo>();

        /// <summary>
        /// Gets or sets the failure raised during HID enumeration.
        /// </summary>
        public Exception HIDFailure { get; set; }

        /// <summary>
        /// Gets or sets the failure raised during serial enumeration.
        /// </summary>
        public Exception SerialFailure { get; set; }

        #endregion

        #region Private

        /// <inheritdoc/>
        IReadOnlyList<HIDDevice> IHIDDeviceEnumerator.GetDevices()
        {
            if (HIDFailure != null)
            {
                throw HIDFailure;
            }

            return HIDDevices;
        }

        /// <inheritdoc/>
        IReadOnlyList<SerialDeviceInfo> ISerialDeviceEnumerator.GetDevices()
        {
            if (SerialFailure != null)
            {
                throw SerialFailure;
            }

            return SerialDevices;
        }

        #endregion
    }
}
