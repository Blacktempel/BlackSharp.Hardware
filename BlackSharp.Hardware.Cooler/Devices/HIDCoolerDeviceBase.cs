// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Devices
{
    /// <summary>
    /// Provides a base implementation for HID cooler device.
    /// </summary>
    internal abstract class HIDCoolerDeviceBase : CoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HIDCoolerDeviceBase"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        /// <param name="connection">The report connection. A <see langword="null"/> value uses the configured factory or the default HID connection.</param>
        protected HIDCoolerDeviceBase(
            HIDDevice device,
            CoolerHardwareProviderOptions options,
            string manufacturer,
            string model,
            CoolerProtocol protocol,
            IHIDReportConnection connection = null)
            : this(device, options, protocol, HIDDeviceMetadata.Create(device, manufacturer, model, "Cooler"), connection)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HIDCoolerDeviceBase"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        /// <param name="metadata">The metadata used by the operation.</param>
        /// <param name="connection">The report connection. A <see langword="null"/> value uses the configured factory or the default HID connection.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        private HIDCoolerDeviceBase(
            HIDDevice device,
            CoolerHardwareProviderOptions options,
            CoolerProtocol protocol,
            HIDDeviceMetadata metadata,
            IHIDReportConnection connection)
            : base(
                HardwareIDUtilities.CreatePathID(HardwareIDSegments.Cooler, protocol.ToString(), metadata.DevicePath),
                metadata.Name,
                metadata.Manufacturer,
                metadata.Model,
                metadata.SerialNumber,
                protocol)
        {
            Device  = device  ?? throw new ArgumentNullException(nameof(device ));
            Options = options ?? throw new ArgumentNullException(nameof(options));

            IOTimeoutMilliseconds = options.IOTimeoutMilliseconds;
            Connection            = connection
                                  ?? options.HIDConnectionFactory?.Create(device, IOTimeoutMilliseconds)
                                  ?? new HIDDeviceConnection(device, IOTimeoutMilliseconds);
            InputReportLength     = Connection.InputReportLength;
            OutputReportLength    = Connection.OutputReportLength;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the connection state associated with this instance.
        /// </summary>
        protected readonly IHIDReportConnection         Connection;

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        protected readonly HIDDevice                     Device;

        /// <summary>
        /// Defines the expected size of input report length.
        /// </summary>
        protected readonly int                           InputReportLength;

        /// <summary>
        /// Stores the read and write timeout configured when the device was created.
        /// </summary>
        protected readonly int                           IOTimeoutMilliseconds;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        protected readonly CoolerHardwareProviderOptions Options;

        /// <summary>
        /// Defines the expected size of output report length.
        /// </summary>
        protected readonly int                           OutputReportLength;

        #endregion

        #region Protected

        /// <summary>
        /// Attempts to read firmware version.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="minimumResponseLength">The minimum response length used by the operation.</param>
        /// <param name="responseReportID">The response report identifier.</param>
        /// <param name="responseCommand">The response command used by the operation.</param>
        /// <param name="majorOffset">The major offset used by the operation.</param>
        /// <param name="minorOffset">The minor offset used by the operation.</param>
        /// <param name="patchOffset">The patch offset used by the operation.</param>
        /// <param name="attempts">The attempts used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryReadFirmwareVersion(
            byte[] request,
            int minimumResponseLength,
            byte responseReportID,
            byte responseCommand,
            int majorOffset,
            int minorOffset,
            int patchOffset,
            int attempts)
        {
            var maximumOffset = Math.Max(majorOffset, Math.Max(minorOffset, patchOffset));

            // Validate every protocol offset before issuing retries so short feature reports cannot be indexed accidentally.
            if (request == null
             || minimumResponseLength <= maximumOffset
             || majorOffset < 0
             || minorOffset < 0
             || patchOffset < 0
             || attempts <= 0)
            {
                return false;
            }

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                if (!TryWrite(stream, request))
                {
                    return false;
                }

                // Retry input reports until the firmware response matching the requested command is received.
                for (int attempt = 0; attempt < attempts; ++attempt)
                {
                    if (TryReadInput(stream, minimumResponseLength, out var response)
                     && response[0] == responseReportID
                     && response[1] == responseCommand)
                    {
                        FirmwareVersion =
                            response[majorOffset] + "." +
                            response[minorOffset] + "." +
                            response[patchOffset];

                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to read input.
        /// </summary>
        /// <param name="minimumLength">The minimum length used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryReadInput(int minimumLength, out byte[] response)
        {
            response = null;

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                return TryReadInput(stream, minimumLength, out response);
            }
        }

        /// <summary>
        /// Attempts to read input.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="minimumLength">The minimum length used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryReadInput(Stream stream, int minimumLength, out byte[] response)
        {
            return TryReadInputCore(buffer => stream.Read(buffer, 0, buffer.Length), InputReportLength, minimumLength, out response);
        }

        /// <summary>
        /// Attempts to read feature.
        /// </summary>
        /// <param name="reportID">The report identifier.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryReadFeature(byte reportID, int length, out byte[] response)
        {
            response = null;

            if (!TryOpenFeatureStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                return TryReadFeatureCore(report => GetFeatureReport(stream, report), reportID, length, out response);
            }
        }

        /// <summary>
        /// Opens the HID stream used by feature-report commands.
        /// </summary>
        /// <param name="stream">Receives an opened stream when it supports feature reports.</param>
        /// <returns><see langword="true"/> when the opened connection supports feature reports.</returns>
        protected bool TryOpenFeatureStream(out Stream stream)
        {
            if (!Connection.TryOpenStream(out stream))
            {
                return false;
            }

            if (stream is HIDStream or IHIDFeatureReportStream)
            {
                return true;
            }

            stream?.Dispose();
            stream = null;

            return false;
        }

        /// <summary>
        /// Reads a feature report through the opened feature stream.
        /// </summary>
        /// <param name="stream">The stream opened by <see cref="TryOpenFeatureStream"/>.</param>
        /// <param name="report">The destination including the requested report identifier.</param>
        protected static void GetFeatureReport(Stream stream, byte[] report)
        {
            if (stream is HIDStream hidStream)
            {
                hidStream.GetFeature(report);
                return;
            }

            ((IHIDFeatureReportStream)stream).GetFeature(report);
        }

        /// <summary>
        /// Writes a feature report through the opened feature stream.
        /// </summary>
        /// <param name="stream">The stream opened by <see cref="TryOpenFeatureStream"/>.</param>
        /// <param name="report">The report including its identifier.</param>
        protected static void SetFeatureReport(Stream stream, byte[] report)
        {
            if (stream is HIDStream hidStream)
            {
                hidStream.SetFeature(report);
                return;
            }

            ((IHIDFeatureReportStream)stream).SetFeature(report);
        }

        /// <summary>
        /// Attempts to write.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryWrite(byte[] request)
        {
            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                return TryWrite(stream, request);
            }
        }

        /// <summary>
        /// Attempts to write.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryWrite(Stream stream, byte[] request)
        {
            return TryWriteCore(buffer => stream.Write(buffer, 0, buffer.Length), request, OutputReportLength);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Attempts to read a feature report through the supplied transport operation.
        /// </summary>
        /// <param name="getFeature">Reads a feature report into the supplied buffer.</param>
        /// <param name="reportID">The report identifier.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryReadFeatureCore(
            Action<byte[]> getFeature,
            byte reportID,
            int length,
            out byte[] response)
        {
            response = null;

            try
            {
                // HID feature buffers carry the report ID in byte zero for both Windows and
                // Linux transports.
                var data = new byte[Math.Max(length, 1)];

                data[0] = reportID;

                getFeature(data);

                if (data[0] != reportID)
                {
                    return false;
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

        /// <summary>
        /// Attempts to read an input report through the supplied transport operation.
        /// </summary>
        /// <param name="read">Reads an input report into the supplied buffer.</param>
        /// <param name="inputReportLength">The declared input report length.</param>
        /// <param name="minimumLength">The minimum response length required by the protocol.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryReadInputCore(
            Func<byte[], int> read,
            int inputReportLength,
            int minimumLength,
            out byte[] response)
        {
            response = null;

            try
            {
                // Allocate a buffer that fits the declared report and the protocol minimum.
                // Trim it to the length of a shorter valid response.
                var input = new byte[Math.Max(Math.Max(inputReportLength, minimumLength), 1)];

                var bytesRead = read(input);

                if (bytesRead < minimumLength)
                {
                    return false;
                }

                if (bytesRead != input.Length)
                {
                    Array.Resize(ref input, bytesRead);
                }

                response = input;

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

        /// <summary>
        /// Attempts to write an output report through the supplied transport operation.
        /// </summary>
        /// <param name="write">Writes the supplied output report.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="outputReportLength">The declared output report length.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryWriteCore(Action<byte[]> write, byte[] request, int outputReportLength)
        {
            try
            {
                // Device-specific framing adds the report ID and required padding before transport
                // I/O; protocol and permission failures are reported uniformly as false.
                var output = CreateOutputReport(request, outputReportLength);

                if (output == null)
                {
                    return false;
                }

                write(output);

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
        /// Creates output report.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="outputReportLength">The declared output report length.</param>
        /// <returns>The newly created output report entries.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="request"/> is <see langword="null"/>.
        /// </exception>
        private static byte[] CreateOutputReport(byte[] request, int outputReportLength)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (outputReportLength > 0)
            {
                if (request.Length > outputReportLength)
                {
                    return null;
                }

                var output = new byte[outputReportLength];

                Buffer.BlockCopy(request, 0, output, 0, request.Length);

                return output;
            }

            return request;
        }

        #endregion
    }
}
