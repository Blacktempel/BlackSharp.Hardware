// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.PowerMonitor.Interop;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.Ports.Models;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.PowerMonitor.Provider.PowerMonitorHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly
{
    /// <summary>
    /// Identifies the WireView product behind a shared STM32 virtual COM-port hardware ID.
    /// </summary>
    internal static class ThermalGrizzlyWireViewProbe
    {
        #region Fields

        /// <summary>
        /// The baud rate for WireView identification.
        /// </summary>
        internal const int BaudRate = 115200;

        /// <summary>
        /// The vendor identifier expected in the WireView vendor record.
        /// </summary>
        private const byte ExpectedVendorID = 0xEF;

        /// <summary>
        /// The common prefix of supported WireView welcome messages.
        /// </summary>
        private const string WelcomePrefix = "Thermal Grizzly WireView";

        #endregion

        #region Public

        /// <summary>
        /// Probes a serial device and identifies its supported WireView product variant.
        /// </summary>
        /// <param name="deviceInfo">The serial device information.</param>
        /// <param name="options">The provider options controlling serial timeouts.</param>
        /// <param name="product">Receives the detected product identifier.</param>
        /// <returns><see langword="true"/> when the device exposes a supported WireView product; otherwise, <see langword="false"/>.</returns>
        public static bool TryIdentify(
            SerialDeviceInfo deviceInfo,
            PowerMonitorHardwareProviderOptions options,
            out WireViewProduct product)
        {
            product = default;

            if (deviceInfo == null || options == null || string.IsNullOrWhiteSpace(deviceInfo.PortName))
            {
                return false;
            }

            if (!TryReadIdentity(deviceInfo.PortName, options.IOTimeoutMilliseconds, PlatformOperatingSystem.IsWindows(), out var vendorData))
            {
                return false;
            }

            product = vendorData.ProductID;

            return true;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Reads the binary vendor record. Optionally retries with the legacy RTS handshake.
        /// </summary>
        /// <param name="portName">The name of the serial endpoint.</param>
        /// <param name="timeoutMilliseconds">The serial I/O timeout in milliseconds.</param>
        /// <param name="allowWelcomeHandshake">Whether to retry with a welcome request.</param>
        /// <param name="vendorData">Receives the validated vendor record, or the default value on failure.</param>
        /// <param name="portFactory">The serial port source. A null value selects system ports.</param>
        /// <returns>Whether a response identifies a supported WireView variant.</returns>
        internal static bool TryReadIdentity(
            string portName,
            int timeoutMilliseconds,
            bool allowWelcomeHandshake,
            out WireViewVendorData vendorData,
            IPowerMonitorSerialPortFactory portFactory = null)
        {
            if (TryReadIdentityOnce(portName, timeoutMilliseconds, false, portFactory, out vendorData))
            {
                return true;
            }

            // Reopen the port for the retry to discard any bytes from the first request.
            if (allowWelcomeHandshake && TryReadIdentityOnce(portName, timeoutMilliseconds, true, portFactory, out vendorData))
            {
                return true;
            }

            vendorData = default;

            return false;
        }

        /// <summary>
        /// Decodes and validates the binary identity of a supported WireView device.
        /// </summary>
        /// <param name="response">The response to the vendor identification command.</param>
        /// <param name="vendorData">Receives the decoded product and firmware information.</param>
        /// <returns>Whether the response identifies a supported WireView variant.</returns>
        internal static bool TryReadVendorData(byte[] response, out WireViewVendorData vendorData)
        {
            return WireViewStructureMarshal.TryRead(response, out vendorData)
                && vendorData.VendorID == ExpectedVendorID
                && IsSupported(vendorData.ProductID);
        }

        /// <summary>
        /// Determines whether a product identifier represents an implemented WireView variant.
        /// </summary>
        /// <param name="product">The product identifier to check.</param>
        /// <returns><see langword="true"/> when the product is supported; otherwise, <see langword="false"/>.</returns>
        internal static bool IsSupported(WireViewProduct product)
        {
            switch (product)
            {
                case WireViewProduct.Pro2:
                case WireViewProduct.Pro2Noctua:
                case WireViewProduct.WireView2:
                case WireViewProduct.WireView2Phanteks:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Accumulates fragmented reads until the requested byte count or the shared timeout is reached.
        /// </summary>
        /// <param name="read">Reads the next response fragment into the supplied buffer.</param>
        /// <param name="length">The required byte count.</param>
        /// <param name="timeoutMilliseconds">The overall operation timeout in milliseconds.</param>
        /// <param name="data">Receives the complete response.</param>
        /// <returns><see langword="true"/> when exactly <paramref name="length"/> bytes were read; otherwise, <see langword="false"/>.</returns>
        internal static bool TryReadExactlyCore(
            Func<byte[], int, int, int> read,
            int length,
            int timeoutMilliseconds,
            out byte[] data)
        {
            data = new byte[length];

            int offset = 0;
            var stopwatch = Stopwatch.StartNew();

            // Read until we have the expected number of bytes or the timeout is reached.
            while (offset < length && stopwatch.ElapsedMilliseconds < timeoutMilliseconds)
            {
                try
                {
                    int readLength = read(data, offset, length - offset);

                    if (readLength > 0)
                    {
                        offset += readLength;
                    }
                }
                catch (TimeoutException)
                {
                    break;
                }
            }

            if (offset == length)
            {
                return true;
            }

            data = null;

            return false;
        }

        /// <summary>
        /// Reads and decodes a fragmented, null-terminated welcome message.
        /// </summary>
        /// <param name="getBytesToRead">Returns the currently available byte count.</param>
        /// <param name="read">Reads the next available response fragment.</param>
        /// <param name="disableRTS">Disables the serial handshake after reading.</param>
        /// <param name="wait">Pauses briefly on an empty input queue.</param>
        /// <param name="timeoutMilliseconds">The overall operation timeout in milliseconds.</param>
        /// <param name="welcomeMessage">Receives the decoded ASCII welcome message.</param>
        /// <returns><see langword="true"/> when a non-empty message was read; otherwise, <see langword="false"/>.</returns>
        internal static bool TryReadWelcomeMessageCore(
            Func<int> getBytesToRead,
            Func<byte[], int, int, int> read,
            Action disableRTS,
            Action<int> wait,
            int timeoutMilliseconds,
            out string welcomeMessage)
        {
            var data      = new byte[64];
            int offset    = 0;
            var stopwatch = Stopwatch.StartNew();

            // Try to read the welcome message until we find a null terminator or the timeout is reached.
            while (offset < data.Length && stopwatch.ElapsedMilliseconds < timeoutMilliseconds)
            {
                int available = getBytesToRead();

                if (available <= 0)
                {
                    wait(1);

                    continue;
                }

                int readLength = read(data, offset, Math.Min(available, data.Length - offset));

                if (readLength <= 0)
                {
                    continue;
                }

                int terminator = Array.IndexOf(data, (byte)0, offset, readLength);

                offset += readLength;

                if (terminator >= 0)
                {
                    offset = terminator;

                    break;
                }
            }

            disableRTS();

            welcomeMessage = Encoding.ASCII.GetString(data, 0, offset).TrimEnd('\r', '\n', ' ');

            return offset > 0;
        }

        #endregion

        #region Private

        /// <summary>
        /// Opens the serial port and validates the vendor record from a single attempt.
        /// </summary>
        /// <param name="portName">The name of the serial endpoint.</param>
        /// <param name="timeoutMilliseconds">The serial I/O timeout in milliseconds.</param>
        /// <param name="requestWelcome">Whether to perform the RTS handshake.</param>
        /// <param name="portFactory">The serial port source. A null value selects system ports.</param>
        /// <param name="vendorData">Receives the decoded vendor record.</param>
        /// <returns>Whether a response identifies a supported WireView variant.</returns>
        private static bool TryReadIdentityOnce(
            string portName,
            int timeoutMilliseconds,
            bool requestWelcome,
            IPowerMonitorSerialPortFactory portFactory,
            out WireViewVendorData vendorData)
        {
            vendorData = default;

            try
            {
                Exception openError = null;

                using var port = portFactory == null
                    ? PowerMonitorSerialPort.Open(portName, BaudRate, timeoutMilliseconds, requestWelcome, out openError)
                    : portFactory.Open           (portName, BaudRate, timeoutMilliseconds, requestWelcome);

                if (port == null)
                {
                    LogIdentityFailure(portName, requestWelcome, "Opening or configuring the serial port failed.", openError);

                    return false;
                }

                if (requestWelcome)
                {
                    port.Write(new[] { (byte)WireViewCommand.Welcome }, 0, 1);

                    if (!TryReadWelcomeMessage(port, timeoutMilliseconds, out var welcomeMessage)
                     || !welcomeMessage.StartsWith(WelcomePrefix, StringComparison.Ordinal))
                    {
                        LogIdentityFailure(portName, requestWelcome, "The port did not return a WireView welcome message.");

                        return false;
                    }
                }

                port.Write(new[] { (byte)WireViewCommand.ReadVendorData }, 0, 1);

                if (!TryReadExactlyCore(port.Read, WireViewStructureMarshal.SizeOf<WireViewVendorData>(), timeoutMilliseconds, out var vendorBytes))
                {
                    LogIdentityFailure(portName, requestWelcome, "The port did not return a complete vendor record.");

                    return false;
                }

                if (!TryReadVendorData(vendorBytes, out vendorData))
                {
                    LogIdentityFailure(portName, requestWelcome,
                        $"The vendor record is not supported. Vendor: 0x{vendorData.VendorID:X2}; product: 0x{(byte)vendorData.ProductID:X2}.");

                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                LogIdentityFailure(portName, requestWelcome, "The serial transaction failed.", ex);

                return false;
            }
        }

        /// <summary>
        /// Logs the failed identity attempt. Includes the native Windows error code when available.
        /// </summary>
        /// <param name="portName">The serial endpoint that was probed.</param>
        /// <param name="requestWelcome">Whether the attempt requested a welcome message.</param>
        /// <param name="message">The reason the attempt failed.</param>
        /// <param name="error">The exception from the serial operation, if any.</param>
        private static void LogIdentityFailure(string portName, bool requestWelcome, string message, Exception error = null)
        {
            var win32Error = error as Win32Exception ?? error?.InnerException as Win32Exception;
            var nativeCode = win32Error == null ? string.Empty : $" Win32 error: {win32Error.NativeErrorCode}.";

            HardwareLog.Logger?.Log(LogLevel.Debug, nameof(ThermalGrizzlyWireViewProbe),
                $"WireView identity on '{portName}' (RTS handshake: {requestWelcome}): {message}{nativeCode}", error);
        }

        /// <summary>
        /// Reads the null-terminated welcome message for the RTS handshake.
        /// </summary>
        /// <param name="port">The open serial port to read.</param>
        /// <param name="timeoutMilliseconds">The overall operation timeout in milliseconds.</param>
        /// <param name="welcomeMessage">Receives the decoded ASCII welcome message.</param>
        /// <returns><see langword="true"/> when the device returned a non-empty message; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadWelcomeMessage(
            IPowerMonitorSerialPort port,
            int timeoutMilliseconds,
            out string welcomeMessage)
        {
            return TryReadWelcomeMessageCore(
                () => port.BytesToRead,
                port.Read,
                () => port.RtsEnable = false,
                Thread.Sleep,
                timeoutMilliseconds,
                out welcomeMessage);
        }

        #endregion
    }
}
