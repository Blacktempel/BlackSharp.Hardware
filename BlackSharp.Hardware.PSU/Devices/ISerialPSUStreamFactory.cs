// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PSU.Devices
{
    /// <summary>
    /// Opens serial transports for PSU protocol exchanges.
    /// </summary>
    internal interface ISerialPSUStreamFactory
    {
        #region Public

        /// <summary>
        /// Opens the specified serial endpoint.
        /// </summary>
        /// <param name="device">The serial endpoint descriptor.</param>
        /// <param name="baudRate">The line rate in baud.</param>
        /// <param name="timeoutMilliseconds">The I/O timeout in milliseconds.</param>
        /// <param name="enableRTS">Whether to assert the request-to-send signal.</param>
        /// <returns>The opened stream, or <see langword="null"/> if the endpoint is unavailable.</returns>
        ISerialPSUStream Open(SerialDeviceInfo device, uint baudRate, int timeoutMilliseconds, bool enableRTS);

        #endregion
    }
}
