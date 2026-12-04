// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.Ports;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.PowerMonitor.Interop
{
    /// <summary>
    /// Owns one system serial port opened for a power-monitor transaction.
    /// </summary>
    internal sealed class PowerMonitorSerialPort : IPowerMonitorSerialPort
    {
        #region Constructor

        /// <summary>
        /// Takes ownership of the open port.
        /// </summary>
        /// <param name="port">The port to close on disposal.</param>
        private PowerMonitorSerialPort(SerialPort port)
        {
            _port = port;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the system port owned by this transaction.
        /// </summary>
        private readonly SerialPort _port;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public int BytesToRead => _port.BytesToRead;

        /// <inheritdoc/>
        public bool RtsEnable { set => _port.RtsEnable = value; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public int Read(byte[] buffer, int offset, int count) => _port.Read(buffer, offset, count);

        /// <inheritdoc/>
        public void Write(byte[] buffer, int offset, int count) => _port.Write(buffer, offset, count);

        /// <inheritdoc/>
        public void Dispose() => _port.Dispose();

        #endregion

        #region Internal

        /// <summary>
        /// Opens a system port and discards pending input.
        /// </summary>
        /// <param name="portName">The system serial port name.</param>
        /// <param name="baudRate">The transmission rate.</param>
        /// <param name="timeoutMilliseconds">The read and write timeout in milliseconds.</param>
        /// <param name="enableRTS">Whether to assert RTS before returning the port.</param>
        /// <param name="error">Receives the serial setup failure, or <see langword="null"/> on success.</param>
        /// <returns>The caller-owned port, or null if it could not be opened.</returns>
        internal static PowerMonitorSerialPort Open(string portName, int baudRate, int timeoutMilliseconds, bool enableRTS, out Exception error)
        {
            error = null;

            SerialPort port = null;

            try
            {
                port = CreatePort(portName, baudRate, timeoutMilliseconds);

                port.Open();
                port.DiscardInBuffer();

                if (enableRTS)
                {
                    port.RtsEnable = true;
                    Thread.Sleep(10);
                }

                return new PowerMonitorSerialPort(port);
            }
            catch (Exception ex)
            {
                error = ex;
                port?.Dispose();

                return null;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a serial port with DTR and RTS enabled on Linux.
        /// </summary>
        /// <param name="portName">The system serial port name.</param>
        /// <param name="baudRate">The transmission rate.</param>
        /// <param name="timeoutMilliseconds">The read and write timeout in milliseconds.</param>
        /// <returns>A configured, unopened serial port.</returns>
        private static SerialPort CreatePort(string portName, int baudRate, int timeoutMilliseconds)
        {
            var enableControlLines = PlatformOperatingSystem.IsLinux();

            return new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One)
            {
                ReadTimeout  = timeoutMilliseconds,
                WriteTimeout = timeoutMilliseconds,
                DtrEnable    = enableControlLines,
                RtsEnable    = enableControlLines,
            };
        }

        #endregion
    }
}
