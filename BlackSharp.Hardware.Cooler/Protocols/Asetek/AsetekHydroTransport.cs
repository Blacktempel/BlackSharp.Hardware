// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.Ports;

namespace BlackSharp.Hardware.Cooler.Protocols.Asetek
{
    /// <summary>
    /// Exchanges Asetek USBXpress packets through the shared cross-platform USB stream.
    /// </summary>
    internal sealed class AsetekHydroTransport : IAsetekHydroTransport
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsetekHydroTransport"/> class.
        /// </summary>
        private AsetekHydroTransport(USBDeviceStream stream)
        {
            _stream = stream ?? throw new ArgumentNullException(nameof(stream));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Requests one input packet from the installed Windows USBXpress driver.
        /// </summary>
        private const uint AIOControlCode = 0x222080;

        /// <summary>
        /// Identifies a vendor-specific host-to-device control transfer.
        /// </summary>
        private const byte VendorDeviceOut = 0x40;

        /// <summary>
        /// Identifies the USBXpress control request.
        /// </summary>
        private const byte USBXpressRequest = 0x02;

        /// <summary>
        /// Flushes the USBXpress buffers before a libusb transaction.
        /// </summary>
        private const ushort FlushBuffers = 0x0001;

        /// <summary>
        /// Enables USBXpress transfers from the device to the host.
        /// </summary>
        private const ushort ClearToSend = 0x0002;

        /// <summary>
        /// Stores the cross-platform USB stream.
        /// </summary>
        private readonly USBDeviceStream _stream;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            _stream.Dispose();
        }

        /// <summary>
        /// Opens an Asetek transport through the platform backend selected by the device descriptor.
        /// </summary>
        /// <param name="deviceInfo">The USB device to open.</param>
        /// <param name="proProtocol">Whether the device uses the Hydro Pro endpoints.</param>
        /// <param name="timeoutMilliseconds">The I/O timeout in milliseconds.</param>
        /// <returns>The open transport, or <see langword="null"/> when opening fails.</returns>
        public static AsetekHydroTransport Open(
            USBDeviceInfo deviceInfo,
            bool proProtocol,
            int timeoutMilliseconds)
        {
            if (deviceInfo == null || timeoutMilliseconds <= 0)
            {
                return null;
            }

            var stream = USBDeviceStream.Open(
                deviceInfo,
                new USBDeviceStreamOptions
                {
                    InterfaceNumber        = 0,
                    ReadEndpoint           = proProtocol ? (byte)0x81 : (byte)0x82,
                    WriteEndpoint          = proProtocol ? (byte)0x01 : (byte)0x02,
                    WindowsReadControlCode = AIOControlCode,
                });

            if (stream == null)
            {
                return null;
            }

            if (stream.TransportKind == USBDeviceTransportKind.LibUsb
             && !TryControlTransfer(stream, ClearToSend, timeoutMilliseconds))
            {
                stream.Dispose();

                return null;
            }

            return new AsetekHydroTransport(stream);
        }

        /// <inheritdoc/>
        public bool TryExchange(
            byte[] request,
            int responseLength,
            int timeoutMilliseconds,
            out byte[] response)
        {
            return TryExchangeCore(
                request,
                responseLength,
                timeoutMilliseconds,
                _stream.TransportKind == USBDeviceTransportKind.LibUsb,
                value => TryControlTransfer(_stream, value, timeoutMilliseconds),
                (buffer, timeout) => _stream.Write(buffer, timeout, out var bytesWritten) ? bytesWritten : -1,
                (buffer, timeout) => _stream.Read(buffer, timeout, out var bytesRead) ? bytesRead : -1,
                out response);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Performs one Asetek exchange independently from the platform USB stream.
        /// </summary>
        internal static bool TryExchangeCore(
            byte[] request,
            int responseLength,
            int timeoutMilliseconds,
            bool requiresFlush,
            Func<ushort, bool> flush,
            Func<byte[], int, int> write,
            Func<byte[], int, int> read,
            out byte[] response)
        {
            response = null;

            if (request == null
             || request.Length == 0
             || responseLength <= 0
             || timeoutMilliseconds <= 0
             || flush == null
             || write == null
             || read == null)
            {
                return false;
            }

            try
            {
                if (requiresFlush && !flush(FlushBuffers))
                {
                    return false;
                }

                if (write(request, timeoutMilliseconds) != request.Length)
                {
                    return false;
                }

                var data = new byte[responseLength];
                var bytesRead = read(data, timeoutMilliseconds);

                if (bytesRead <= 0 || bytesRead > data.Length)
                {
                    return false;
                }

                if (bytesRead != data.Length)
                {
                    Array.Resize(ref data, bytesRead);
                }

                response = data;

                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (TimeoutException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Sends a zero-length USBXpress control request through libusb.
        /// </summary>
        private static bool TryControlTransfer(
            USBDeviceStream stream,
            ushort value,
            int timeoutMilliseconds)
        {
            return stream.ControlTransfer(
                VendorDeviceOut,
                USBXpressRequest,
                value,
                0,
                null,
                timeoutMilliseconds,
                out var bytesTransferred)
                && bytesTransferred == 0;
        }

        #endregion
    }
}
