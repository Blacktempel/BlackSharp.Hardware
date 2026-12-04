// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Devices
{
    /// <summary>
    /// Abstracts the serial operations required by PSU protocols.
    /// </summary>
    internal interface ISerialPSUStream : IDisposable
    {
        /// <summary>
        /// Removes pending input and output data from the transport.
        /// </summary>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool Purge();

        /// <summary>
        /// Reads at least the requested number of bytes.
        /// </summary>
        bool ReadAtLeast(int minimumLength, int maximumLength, int timeoutMilliseconds, out byte[] data);

        /// <summary>
        /// Writes a protocol packet to the transport.
        /// </summary>
        bool Write(byte[] data, int timeoutMilliseconds, out int bytesWritten);
    }
}
