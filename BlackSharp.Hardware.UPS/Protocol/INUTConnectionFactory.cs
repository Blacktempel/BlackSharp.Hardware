// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.UPS.Protocol
{
    /// <summary>
    /// Opens a timeout-capable stream for one NUT query.
    /// </summary>
    internal interface INUTConnectionFactory
    {
        /// <summary>
        /// Opens a connection to the specified NUT server.
        /// </summary>
        /// <param name="host">The server hostname or address.</param>
        /// <param name="port">The server port.</param>
        /// <param name="timeoutMilliseconds">The remaining connection budget in milliseconds.</param>
        /// <returns>The caller-owned stream, or <see langword="null"/> if no connection was established.</returns>
        Stream Open(string host, int port, int timeoutMilliseconds);
    }
}
