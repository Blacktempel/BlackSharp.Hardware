// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.Ports;

namespace BlackSharp.Hardware.PSU.Devices
{
    /// <summary>
    /// Adapts the shared serial-port stream to the operations used by PSU protocols.
    /// </summary>
    internal sealed class SerialPSUStream : ISerialPSUStream
    {
        #region Constructor

        /// <summary>
        /// Initializes a serial PSU stream adapter.
        /// </summary>
        /// <param name="stream">The underlying serial device stream.</param>
        internal SerialPSUStream(SerialDeviceStream stream)
        {
            _stream = stream ?? throw new ArgumentNullException(nameof(stream));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Provides the underlying serial device stream.
        /// </summary>
        private readonly SerialDeviceStream _stream;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            _stream.Dispose();
        }

        /// <inheritdoc/>
        public bool Purge()
        {
            return _stream.Purge();
        }

        /// <inheritdoc/>
        public bool ReadAtLeast(int minimumLength, int maximumLength, int timeoutMilliseconds, out byte[] data)
        {
            return _stream.ReadAtLeast(minimumLength, maximumLength, timeoutMilliseconds, out data);
        }

        /// <inheritdoc/>
        public bool Write(byte[] data, int timeoutMilliseconds, out int bytesWritten)
        {
            return _stream.Write(data, timeoutMilliseconds, out bytesWritten);
        }

        #endregion
    }
}
