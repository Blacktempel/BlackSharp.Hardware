// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.Ports;

namespace BlackSharp.Hardware.Cooler.Interop
{
    /// <summary>
    /// Opens cooler connections through the serial device stream.
    /// </summary>
    internal sealed class CoolerSerialPort : ICoolerSerialPort
    {
        #region Constructor

        /// <summary>
        /// Creates the serial port opener.
        /// </summary>
        private CoolerSerialPort()
        {
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the shared, stateless opener for cooler serial connections.
        /// </summary>
        public static CoolerSerialPort Instance { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public ICoolerSerialConnection Open(string portName, uint baudRate, int timeoutMilliseconds, bool enableRTS, bool purgeAfterConfigure)
        {
            var stream = SerialDeviceStream.Open(portName, baudRate, timeoutMilliseconds, enableRTS, purgeAfterConfigure);

            return stream != null ? new Connection(stream) : null;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Owns the serial device stream for one cooler connection.
        /// </summary>
        private sealed class Connection : ICoolerSerialConnection
        {
            #region Constructor

            /// <summary>
            /// Takes ownership of an open serial device stream.
            /// </summary>
            /// <param name="stream">The stream to use for serial I/O.</param>
            public Connection(SerialDeviceStream stream)
            {
                _stream = stream;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Holds the stream used for the connection's I/O.
            /// </summary>
            private readonly SerialDeviceStream _stream;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool ReadAtLeast(int minimumLength, int bufferLength, int timeoutMilliseconds, out byte[] data)
            {
                return _stream.ReadAtLeast(minimumLength, bufferLength, timeoutMilliseconds, out data);
            }

            /// <inheritdoc/>
            public bool Write(byte[] data, int timeoutMilliseconds, out int bytesWritten)
            {
                return _stream.Write(data, timeoutMilliseconds, out bytesWritten);
            }

            /// <inheritdoc/>
            public void Dispose()
            {
                _stream.Dispose();
            }

            #endregion
        }

        #endregion
    }
}
