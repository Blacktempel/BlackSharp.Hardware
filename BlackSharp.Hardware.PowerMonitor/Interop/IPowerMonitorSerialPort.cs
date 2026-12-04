// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Interop
{
    /// <summary>
    /// Exchanges bytes over one open serial power-monitor port.
    /// </summary>
    internal interface IPowerMonitorSerialPort : IDisposable
    {
        #region Properties

        /// <summary>
        /// Gets the number of bytes available in the receive buffer.
        /// </summary>
        int BytesToRead { get; }

        /// <summary>
        /// Sets the request-to-send signal for the firmware handshake.
        /// </summary>
        bool RtsEnable { set; }

        #endregion

        #region Public

        /// <summary>
        /// Reads into the specified range of the receive buffer.
        /// </summary>
        /// <param name="buffer">The destination buffer.</param>
        /// <param name="offset">The first byte to fill.</param>
        /// <param name="count">The maximum number of bytes to read.</param>
        /// <returns>The number of bytes read.</returns>
        int Read(byte[] buffer, int offset, int count);

        /// <summary>
        /// Transmits a range of bytes from the supplied buffer.
        /// </summary>
        /// <param name="buffer">The data to transmit.</param>
        /// <param name="offset">The index of the first byte to transmit.</param>
        /// <param name="count">The number of bytes to transmit.</param>
        void Write(byte[] buffer, int offset, int count);

        #endregion
    }
}
