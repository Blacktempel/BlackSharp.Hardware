// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Devices
{
    /// <summary>
    /// Provides a base implementation for HIDPSU device.
    /// </summary>
    internal abstract class HIDPSUDeviceBase : PSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HIDPSUDeviceBase"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        protected HIDPSUDeviceBase(
            HIDDevice device,
            PSUHardwareProviderOptions options,
            string manufacturer,
            string model,
            PSUProtocol protocol)
            : this(device, options, protocol, HIDDeviceMetadata.Create(device, manufacturer, model, "Power Supply"))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HIDPSUDeviceBase"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        /// <param name="metadata">The metadata used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        HIDPSUDeviceBase(
            HIDDevice device,
            PSUHardwareProviderOptions options,
            PSUProtocol protocol,
            HIDDeviceMetadata metadata)
            : base(
                HardwareIDUtilities.CreatePathID(HardwareIDSegments.PSU, protocol.ToString(), metadata.DevicePath),
                metadata.Name,
                metadata.Manufacturer,
                metadata.Model,
                metadata.SerialNumber,
                protocol)
        {
            Device  = device  ?? throw new ArgumentNullException(nameof(device ));
            Options = options ?? throw new ArgumentNullException(nameof(options));

            Connection         = options.CreateHIDConnection(device);
            InputReportLength  = Connection.InputReportLength;
            OutputReportLength = Connection.OutputReportLength;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the connection state associated with this instance.
        /// </summary>
        protected readonly IHIDReportConnection       Connection;

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        protected readonly HIDDevice                  Device;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        protected readonly PSUHardwareProviderOptions Options;

        /// <summary>
        /// Defines the expected size of input report length.
        /// </summary>
        protected readonly int                        InputReportLength;

        /// <summary>
        /// Defines the expected size of output report length.
        /// </summary>
        protected readonly int                        OutputReportLength;

        #endregion

        #region Protected

        /// <summary>
        /// Attempts to exchange command pair.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="subcommand">The subcommand used by the operation.</param>
        /// <param name="delayMilliseconds">The delay milliseconds used by the operation.</param>
        /// <param name="payload">When this method returns, contains the payload result.</param>
        /// <param name="attempts">The maximum number of exchange attempts.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryExchangeCommandPair(
            byte command, byte subcommand, int delayMilliseconds, out byte[] payload, int attempts = 5)
        {
            payload = null;

            // Byte zero is the HID report ID; the device echoes the two command bytes before the actual payload.
            var request = new byte[] { 0, command, subcommand };

            if (!TryExchange(
                request,
                3,
                response =>
                    response.Length >= 3
                 && response[1] == command
                 && response[2] == subcommand,
                attempts,
                delayMilliseconds,
                out var response)
               )
            {
                return false;
            }

            payload = new byte[Math.Max(0, response.Length - 3)];

            if (payload.Length > 0)
            {
                Buffer.BlockCopy(response, 3, payload, 0, payload.Length);
            }

            return true;
        }

        /// <summary>
        /// Attempts to exchange.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="minimumResponseLength">The minimum response length used by the operation.</param>
        /// <param name="validator">The validator used by the operation.</param>
        /// <param name="retries">The retries used by the operation.</param>
        /// <param name="delayMilliseconds">The delay milliseconds used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryExchange(
            byte[] request,
            int minimumResponseLength,
            Func<byte[], bool> validator,
            int retries,
            int delayMilliseconds,
            out byte[] response)
        {
            response = null;

            // Retry the HID exchange until a report matching the expected command is received.
            for (int attempt = 0; attempt < retries; ++attempt)
            {
                if (Connection.TryOpenStream(out var stream))
                {
                    using (stream)
                    {
                        try
                        {
                            var output = CreateOutputReport(request);

                            if (output == null)
                            {
                                return false;
                            }

                            stream.Write(output, 0, output.Length);

                            var input = new byte[Math.Max(InputReportLength, minimumResponseLength)];

                            var bytesRead = stream.Read(input, 0, input.Length);

                            if (bytesRead >= minimumResponseLength)
                            {
                                if (bytesRead != input.Length)
                                {
                                    Array.Resize(ref input, bytesRead);
                                }

                                if (validator == null || validator(input))
                                {
                                    response = input;

                                    return true;
                                }
                            }
                        }
                        catch (IOException)
                        {
                            // The PSU interface disappeared during this exchange; a later retry may reopen it.
                        }
                        catch (TimeoutException)
                        {
                            // A timed-out report is retried rather than accepted as an empty PSU response.
                        }
                        catch (UnauthorizedAccessException)
                        {
                            // Another process currently owns the PSU stream, so this exchange attempt cannot proceed.
                        }
                    }
                }

                if (delayMilliseconds > 0)
                {
                    Thread.Sleep(delayMilliseconds);
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to exchange with preamble.
        /// </summary>
        /// <param name="preambleRequest">The preamble request used by the operation.</param>
        /// <param name="minimumPreambleResponseLength">
        /// The minimum preamble response length used by the operation.
        /// </param>
        /// <param name="preambleValidator">The preamble validator used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="minimumResponseLength">The minimum response length used by the operation.</param>
        /// <param name="validator">The validator used by the operation.</param>
        /// <param name="retries">The retries used by the operation.</param>
        /// <param name="delayMilliseconds">The delay milliseconds used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryExchangeWithPreamble(
            byte[] preambleRequest,
            int minimumPreambleResponseLength,
            Func<byte[], bool> preambleValidator,
            byte[] request,
            int minimumResponseLength,
            Func<byte[], bool> validator,
            int retries,
            int delayMilliseconds,
            out byte[] response)
        {
            response = null;

            // Retry the preamble exchange until the device returns a complete matching response.
            for (int attempt = 0; attempt < retries; ++attempt)
            {
                if (Connection.TryOpenStream(out var stream))
                {
                    using (stream)
                    {
                        try
                        {
                            if (TryWriteAndRead(
                                stream,
                                preambleRequest,
                                minimumPreambleResponseLength,
                                preambleValidator,
                                out _)
                             && TryWriteAndRead(stream, request, minimumResponseLength, validator, out response))
                            {
                                return true;
                            }
                        }
                        catch (IOException)
                        {
                            // The PSU disconnected between the preamble and data command; restart the full exchange on retry.
                        }
                        catch (TimeoutException)
                        {
                            // A missing preamble or data response invalidates this two-step exchange attempt.
                        }
                        catch (UnauthorizedAccessException)
                        {
                            // The two-step exchange cannot borrow a PSU stream held exclusively by another process.
                        }
                    }
                }

                if (delayMilliseconds > 0)
                {
                    Thread.Sleep(delayMilliseconds);
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to exchange with preamble on an already opened stream.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="preambleRequest">The preamble request used by the operation.</param>
        /// <param name="minimumPreambleResponseLength">The minimum preamble response length used by the operation.</param>
        /// <param name="preambleValidator">The preamble validator used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="minimumResponseLength">The minimum response length used by the operation.</param>
        /// <param name="validator">The validator used by the operation.</param>
        /// <param name="retries">The retries used by the operation.</param>
        /// <param name="delayMilliseconds">The delay milliseconds used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryExchangeWithPreamble(
            Stream stream,
            byte[] preambleRequest,
            int minimumPreambleResponseLength,
            Func<byte[], bool> preambleValidator,
            byte[] request,
            int minimumResponseLength,
            Func<byte[], bool> validator,
            int retries,
            int delayMilliseconds,
            out byte[] response)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            response = null;

            // Keep the caller-owned stream alive across the complete command batch. A failed report is retried on
            // that stream; ownership and disposal remain with the caller so a refresh can close it exactly once.
            for (int attempt = 0; attempt < retries; ++attempt)
            {
                try
                {
                    if (TryWriteAndRead(
                        stream,
                        preambleRequest,
                        minimumPreambleResponseLength,
                        preambleValidator,
                        out _)
                     && TryWriteAndRead(stream, request, minimumResponseLength, validator, out response))
                    {
                        return true;
                    }
                }
                catch (IOException)
                {
                    // The device may recover while the refresh still owns its stream; retry the complete pair.
                }
                catch (TimeoutException)
                {
                    // A missing preamble or data response invalidates this two-step exchange attempt.
                }
                catch (UnauthorizedAccessException)
                {
                    // Access can fail transiently when the device is being reconfigured by the operating system.
                }

                if (delayMilliseconds > 0)
                {
                    Thread.Sleep(delayMilliseconds);
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to open one stream whose lifetime is controlled by the caller.
        /// </summary>
        /// <param name="stream">When this method returns, contains the opened stream.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryOpenStream(out Stream stream)
        {
            return Connection.TryOpenStream(out stream);
        }

        /// <summary>
        /// Attempts to read.
        /// </summary>
        /// <param name="minimumLength">The minimum length used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryRead(int minimumLength, out byte[] response)
        {
            response = null;

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                try
                {
                    // Allocate for the physical report size while honoring protocol parsers that
                    // require a larger minimum payload.
                    var input = new byte[Math.Max(InputReportLength, minimumLength)];

                    var bytesRead = stream.Read(input, 0, input.Length);

                    if (bytesRead < minimumLength)
                    {
                        return false;
                    }

                    if (bytesRead != input.Length)
                    {
                        // Do not expose zero-filled bytes beyond the transport's actual response.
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
            }
        }

        /// <summary>
        /// Reads available reports from the underlying device or platform.
        /// </summary>
        /// <param name="maximumReportCount">The maximum report count used by the operation.</param>
        /// <param name="minimumBufferLength">The minimum buffer length used by the operation.</param>
        /// <param name="minimumReadLength">The minimum read length used by the operation.</param>
        /// <param name="parser">The parser used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="maximumReportCount"/> is outside the supported range.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="parser"/> is <see langword="null"/>.
        /// </exception>
        protected bool ReadAvailableReports(
            int maximumReportCount,
            int minimumBufferLength,
            int minimumReadLength,
            Func<byte[], int, bool> parser)
        {
            if (maximumReportCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumReportCount));
            }

            if (minimumBufferLength < minimumReadLength || minimumReadLength < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumBufferLength));
            }

            if (parser == null)
            {
                throw new ArgumentNullException(nameof(parser));
            }

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            bool received = false;

            using (stream)
            {
                // Some PSUs queue several status reports. Read at most maximumReportCount frames
                // and stop if the device times out or returns a short report.
                for (int index = 0; index < maximumReportCount; ++index)
                {
                    var report = new byte[Math.Max(InputReportLength, minimumBufferLength)];
                    int bytesRead;
                    try
                    {
                        bytesRead = stream.Read(report, 0, report.Length);
                    }
                    catch (IOException)
                    {
                        break;
                    }
                    catch (TimeoutException)
                    {
                        break;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        break;
                    }

                    if (bytesRead < minimumReadLength)
                    {
                        break;
                    }

                    received |= parser(report, bytesRead);
                }
            }

            return received;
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
                try
                {
                    // Device-specific framing supplies report IDs and padding before transport I/O.
                    var output = CreateOutputReport(request);

                    if (output == null)
                    {
                        return false;
                    }

                    stream.Write(output, 0, output.Length);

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
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to write and read.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="minimumResponseLength">The minimum response length used by the operation.</param>
        /// <param name="validator">The validator used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWriteAndRead(
            Stream stream,
            byte[] request,
            int minimumResponseLength,
            Func<byte[], bool> validator,
            out byte[] response)
        {
            response = null;

            var output = CreateOutputReport(request);

            if (output == null)
            {
                return false;
            }

            stream.Write(output, 0, output.Length);

            // Read a complete HID report even when the protocol payload is shorter; some platforms reject buffers
            // smaller than the descriptor's declared input-report length.
            var input = new byte[Math.Max(InputReportLength, minimumResponseLength)];

            var bytesRead = stream.Read(input, 0, input.Length);

            if (bytesRead < minimumResponseLength)
            {
                return false;
            }

            if (bytesRead != input.Length)
            {
                // Validators and payload extraction must see only bytes actually supplied by the device.
                Array.Resize(ref input, bytesRead);
            }

            if (validator != null && !validator(input))
            {
                return false;
            }

            response = input;

            return true;
        }

        /// <summary>
        /// Creates output report.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <returns>The newly created output report entries.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="request"/> is <see langword="null"/>.
        /// </exception>
        private byte[] CreateOutputReport(byte[] request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (OutputReportLength <= 0 || request.Length > OutputReportLength)
            {
                return null;
            }

            var output = new byte[OutputReportLength];

            Buffer.BlockCopy(request, 0, output, 0, request.Length);

            return output;
        }

        #endregion
    }
}
