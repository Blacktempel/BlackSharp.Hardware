// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Interop
{
    /// <summary>
    /// Defines the supported USB xpress transport kind values.
    /// </summary>
    internal enum USBXpressTransportKind
    {
        /// <summary>
        /// Identifies the Windows device USB xpress transport kind option.
        /// </summary>
        WindowsDevice = 0,

        /// <summary>
        /// Identifies the serial port USB xpress transport kind option.
        /// </summary>
        SerialPort    = 1,

        /// <summary>
        /// Identifies the lib USB USB xpress transport kind option.
        /// </summary>
        LibUsb        = 2,
    }
}
