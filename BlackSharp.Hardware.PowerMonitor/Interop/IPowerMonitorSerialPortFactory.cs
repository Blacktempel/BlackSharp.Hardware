// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Interop
{
    /// <summary>
    /// Opens serial ports for power-monitor transactions.
    /// </summary>
    internal interface IPowerMonitorSerialPortFactory
    {
        /// <summary>
        /// Opens a port with 8 data bits, no parity and one stop bit.
        /// </summary>
        /// <param name="portName">The system serial port name.</param>
        /// <param name="baudRate">The transmission rate.</param>
        /// <param name="timeoutMilliseconds">The read and write timeout in milliseconds.</param>
        /// <param name="enableRTS">Whether to assert RTS before returning the port.</param>
        /// <returns>The caller-owned port, or null if it could not be opened.</returns>
        IPowerMonitorSerialPort Open(string portName, int baudRate, int timeoutMilliseconds, bool enableRTS);
    }
}
