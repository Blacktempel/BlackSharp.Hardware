// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Exchanges datagrams on an open Linux generic-netlink socket.
    /// </summary>
    internal interface ILinuxNetlinkSocket : IDisposable
    {
        #region Public

        /// <summary>
        /// Sends one request datagram to the kernel.
        /// </summary>
        /// <param name="request">The complete datagram.</param>
        /// <returns>Whether the datagram was sent in full.</returns>
        bool Send(byte[] request);

        /// <summary>
        /// Waits for a datagram then reads it into the supplied buffer.
        /// </summary>
        /// <param name="buffer">The destination for the received bytes.</param>
        /// <param name="timeoutMilliseconds">The maximum wait in milliseconds.</param>
        /// <returns>The number of bytes read, or a nonpositive value on timeout or failure.</returns>
        int Receive(byte[] buffer, int timeoutMilliseconds);

        #endregion
    }
}
