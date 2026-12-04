// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Cooler.Protocols.Asetek
{
    /// <summary>
    /// Exchanges protocol requests with an Asetek hydro controller.
    /// </summary>
    internal interface IAsetekHydroTransport : IDisposable
    {
        /// <summary>
        /// Writes a request and reads its response.
        /// </summary>
        /// <param name="request">The protocol request.</param>
        /// <param name="responseLength">The maximum response length.</param>
        /// <param name="timeoutMilliseconds">The I/O timeout in milliseconds.</param>
        /// <param name="response">When this method returns, contains the received response.</param>
        /// <returns><see langword="true"/> when the exchange succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryExchange(
            byte[] request,
            int responseLength,
            int timeoutMilliseconds,
            out byte[] response);
    }
}
