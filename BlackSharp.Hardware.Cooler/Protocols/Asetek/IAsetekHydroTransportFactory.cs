// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.Ports;

namespace BlackSharp.Hardware.Cooler.Protocols.Asetek
{
    /// <summary>
    /// Supplies the USB transport for an Asetek protocol transaction.
    /// </summary>
    internal interface IAsetekHydroTransportFactory
    {
        #region Public

        /// <summary>
        /// Opens the endpoint pair required by the selected protocol.
        /// </summary>
        /// <param name="device">The detected USB endpoint.</param>
        /// <param name="usesProProtocol">Whether the device uses the Hydro Pro endpoints.</param>
        /// <param name="timeoutMilliseconds">The transaction timeout in milliseconds.</param>
        /// <returns>The transport for one transaction, or <see langword="null"/> if it cannot be opened.</returns>
        IAsetekHydroTransport Open(USBDeviceInfo device, bool usesProProtocol, int timeoutMilliseconds);

        #endregion
    }
}
