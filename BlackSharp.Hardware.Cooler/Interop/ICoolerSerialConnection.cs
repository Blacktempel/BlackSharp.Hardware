// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Cooler.Interop
{
    /// <summary>
    /// Exchanges bytes over one open serial cooler connection.
    /// </summary>
    internal interface ICoolerSerialConnection : IDisposable
    {
        #region Public

        /// <summary>
        /// Reads at least the requested number of bytes before the timeout.
        /// </summary>
        /// <param name="minimumLength">The number of bytes required for success.</param>
        /// <param name="bufferLength">The maximum number of bytes to read.</param>
        /// <param name="timeoutMilliseconds">The total read timeout in milliseconds.</param>
        /// <param name="data">Receives the bytes read on success.</param>
        /// <returns>Whether the minimum number of bytes was read.</returns>
        bool ReadAtLeast(int minimumLength, int bufferLength, int timeoutMilliseconds, out byte[] data);

        /// <summary>
        /// Writes the supplied bytes with a timeout.
        /// </summary>
        /// <param name="data">The bytes to transmit.</param>
        /// <param name="timeoutMilliseconds">The write timeout in milliseconds.</param>
        /// <param name="bytesWritten">Receives the number of bytes reported as written.</param>
        /// <returns>Whether the write succeeded.</returns>
        bool Write(byte[] data, int timeoutMilliseconds, out int bytesWritten);

        #endregion
    }
}
