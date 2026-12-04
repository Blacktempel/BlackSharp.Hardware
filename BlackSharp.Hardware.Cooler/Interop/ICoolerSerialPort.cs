// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Cooler.Interop
{
    /// <summary>
    /// Opens serial communication for cooler protocols.
    /// </summary>
    internal interface ICoolerSerialPort
    {
        #region Public

        /// <summary>
        /// Opens the port using the protocol's serial configuration.
        /// </summary>
        /// <param name="portName">The system serial port name or path.</param>
        /// <param name="baudRate">The serial transmission rate in baud.</param>
        /// <param name="timeoutMilliseconds">The initial read and write timeout in milliseconds.</param>
        /// <param name="enableRTS">Whether to assert the request-to-send signal.</param>
        /// <param name="purgeAfterConfigure">Whether to discard buffered data after configuring the port.</param>
        /// <returns>An owned connection, or <see langword="null"/> when the port cannot be opened.</returns>
        ICoolerSerialConnection Open(string portName, uint baudRate, int timeoutMilliseconds, bool enableRTS, bool purgeAfterConfigure);

        #endregion
    }
}
