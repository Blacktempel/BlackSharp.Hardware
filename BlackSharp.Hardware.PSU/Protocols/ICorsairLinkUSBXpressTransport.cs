// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the byte-stream operations required by the Corsair Link USBXpress protocol.
    /// </summary>
    internal interface ICorsairLinkUSBXpressTransport : IDisposable
    {
        /// <summary>
        /// Gets whether the transport is open.
        /// </summary>
        bool IsOpen { get; }

        /// <summary>
        /// Opens the transport.
        /// </summary>
        bool Open();

        /// <summary>
        /// Discards pending transport data.
        /// </summary>
        bool Flush();

        /// <summary>
        /// Applies the bridge configuration.
        /// </summary>
        bool Configure();

        /// <summary>
        /// Reads at least the requested number of bytes.
        /// </summary>
        bool Read(byte[] buffer, int minimumLength, out int bytesReturned);

        /// <summary>
        /// Writes a complete encoded packet.
        /// </summary>
        bool Write(byte[] data, out int bytesWritten);
    }
}
