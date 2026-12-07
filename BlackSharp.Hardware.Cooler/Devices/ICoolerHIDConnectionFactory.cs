// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Devices
{
    /// <summary>
    /// Creates report connections for cooler HID endpoints.
    /// </summary>
    internal interface ICoolerHIDConnectionFactory
    {
        #region Public

        /// <summary>
        /// Creates a report connection for a discovered endpoint.
        /// </summary>
        /// <param name="device">The discovered HID endpoint.</param>
        /// <param name="timeoutMilliseconds">The transport timeout in milliseconds.</param>
        /// <returns>The report connection for the endpoint.</returns>
        IHIDReportConnection Create(HIDDevice device, int timeoutMilliseconds);

        #endregion
    }
}
