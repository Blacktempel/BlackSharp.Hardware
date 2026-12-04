// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Devices
{
    /// <summary>
    /// Creates report connections for PSU HID endpoints.
    /// </summary>
    internal interface IPSUHIDConnectionFactory
    {
        #region Public

        /// <summary>
        /// Creates a connection for the specified HID endpoint.
        /// </summary>
        /// <param name="device">The HID endpoint descriptor.</param>
        /// <param name="timeoutMilliseconds">The I/O timeout in milliseconds.</param>
        /// <returns>The report connection for the endpoint.</returns>
        IHIDReportConnection Create(HIDDevice device, int timeoutMilliseconds);

        #endregion
    }
}
