// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;
using System.Text;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the Corsair link controller implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CorsairLinkController
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CorsairLinkController"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="includePayloadLength">The include payload length used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public CorsairLinkController(HIDDevice device, PSUHardwareProviderOptions options, bool includePayloadLength)
            : this(device, options, includePayloadLength, Thread.Sleep)
        {
        }

        /// <summary>
        /// Initializes a controller with an explicit retry-delay boundary.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="includePayloadLength">The include payload length used by the operation.</param>
        /// <param name="delay">Waits between retry attempts.</param>
        internal CorsairLinkController(
            HIDDevice device,
            PSUHardwareProviderOptions options,
            bool includePayloadLength,
            Action<int> delay)
        {
            _device  = device  ?? throw new ArgumentNullException(nameof(device ));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _delay   = delay   ?? throw new ArgumentNullException(nameof(delay  ));

            _connection = options.CreateHIDConnection(device);

            _includePayloadLength = includePayloadLength;
            _inputReportLength    = _connection.InputReportLength;
            _outputReportLength   = _connection.OutputReportLength;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength = 65;

        /// <summary>
        /// Defines the expected size of channel count.
        /// </summary>
        private const int ChannelCount = 8;

        /// <summary>
        /// Identifies the HID device represented by this controller.
        /// </summary>
        private readonly HIDDevice                  _device;

        /// <summary>
        /// Waits between retry attempts.
        /// </summary>
        private readonly Action<int>                _delay;

        /// <summary>
        /// Stores the connection state associated with this instance.
        /// </summary>
        private readonly IHIDReportConnection       _connection;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly PSUHardwareProviderOptions _options;

        /// <summary>
        /// Defines the expected size of include payload length.
        /// </summary>
        private readonly bool                       _includePayloadLength;

        /// <summary>
        /// Defines the expected size of input report length.
        /// </summary>
        private readonly int                        _inputReportLength;

        /// <summary>
        /// Defines the expected size of output report length.
        /// </summary>
        private readonly int                        _outputReportLength;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                     _syncRoot = new();

        /// <summary>
        /// Stores the sequence state associated with this instance.
        /// </summary>
        private byte                                _sequence = 1;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the device.
        /// </summary>
        public HIDDevice Device => _device;

        #endregion

        #region Public

        /// <summary>
        /// Reads channel types from the underlying device or platform.
        /// </summary>
        /// <param name="channelTypes">When this method returns, contains the channel types result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool ReadChannelTypes(out byte[] channelTypes)
        {
            channelTypes = null;

            byte[] response = null;

            // The first exchange primes controllers that return the previous command's response.
            Exchange(0, 0x4F, Array.Empty<byte>(), out response);

            if (!Exchange(0, 0x4F, Array.Empty<byte>(), out var refreshedResponse))
            {
                if (response == null)
                {
                    return false;
                }
            }
            else
            {
                response = refreshedResponse;
            }

            if (response.Length < 3 + ChannelCount)
            {
                return false;
            }

            channelTypes = new byte[ChannelCount];

            // Protocol metadata occupies the first three bytes; one type byte follows for every channel.
            Buffer.BlockCopy(response, 3, channelTypes, 0, ChannelCount);

            return true;
        }

        /// <summary>
        /// Reads model from the underlying device or platform.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="model">When this method returns, contains the model result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool ReadModel(byte channel, out string model)
        {
            model = string.Empty;

            if (!Exchange(channel, 0x0B, new byte[] { 0x9A, 0x07 }, out var response) || response.Length < 5)
            {
                return false;
            }

            // Bound the firmware-declared field by both the protocol maximum and bytes actually returned.
            var maximumLength = Math.Min(Math.Min(response[3], (byte)7), response.Length - 4);
            int length        = 0;

            // Fixed-width ASCII model fields are padded with NUL or 0xFF depending on firmware.
            while (length < maximumLength && response[4 + length] != 0 && response[4 + length] != byte.MaxValue)
            {
                ++length;
            }

            if (length <= 0)
            {
                return false;
            }

            model = Encoding.ASCII.GetString(response, 4, length).Trim();

            return !string.IsNullOrWhiteSpace(model);
        }

        /// <summary>
        /// Reads word from the underlying device or platform.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool ReadWord(byte channel, byte page, byte register, out ushort value)
        {
            value = 0;

            lock (_syncRoot)
            {
                if (!WriteRegisterCore(channel, 0, page))
                {
                    return false;
                }

                if (!ExchangeCore(channel, 0x09, new[] { register }, out var response) || response.Length < 5)
                {
                    return false;
                }

                value = response.ToUInt16LittleEndian(3);

                return value != ushort.MaxValue;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes exchange for the Corsair link controller component.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="payload">The payload used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool Exchange(byte channel, byte command, byte[] payload, out byte[] response)
        {
            lock (_syncRoot)
            {
                return ExchangeCore(channel, command, payload, out response);
            }
        }

        /// <summary>
        /// Processes exchange core for the Corsair link controller component.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="payload">The payload used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ExchangeCore(byte channel, byte command, byte[] payload, out byte[] response)
        {
            response = null;

            if (channel >= ChannelCount || payload == null || payload.Length > 61 || _inputReportLength < ReportLength || _outputReportLength < ReportLength)
            {
                return false;
            }

            try
            {
                if (!_connection.TryOpenStream(out var stream))
                {
                    return false;
                }

                using (stream)
                {
                    if (stream.CanTimeout)
                    {
                        stream.ReadTimeout  = _options.IOTimeoutMilliseconds;
                        stream.WriteTimeout = _options.IOTimeoutMilliseconds;
                    }

                    var report         = new byte[ReportLength];
                    int sequenceOffset = _includePayloadLength ? 2 : 1;
                    int commandOffset  = sequenceOffset + 1;
                    int payloadOffset  = commandOffset + 1;

                    report[0] = 0;

                    if (_includePayloadLength)
                    {
                        report[1] = checked((byte)(payload.Length + 2));
                    }

                    report[sequenceOffset] = _sequence;
                    report[commandOffset]  = (byte)(command | channel << 4);

                    if (payload.Length > 0)
                    {
                        Buffer.BlockCopy(payload, 0, report, payloadOffset, payload.Length);
                    }

                    stream.Write(report, 0, report.Length);

                    // Ignore unrelated input reports until the response with the current sequence number arrives.
                    for (int attempt = 0; attempt < 16; ++attempt)
                    {
                        var input = new byte[ReportLength];

                        var bytesRead = stream.Read(input, 0, input.Length);

                        if (bytesRead < 2 || input[1] != _sequence)
                        {
                            continue;
                        }

                        if (bytesRead != input.Length)
                        {
                            Array.Resize(ref input, bytesRead);
                        }

                        response = input;

                        AdvanceSequence();

                        return true;
                    }
                }
            }
            catch (IOException)
            {
                // The controller interface disappeared while its capabilities were being queried.
            }
            catch (TimeoutException)
            {
                // A Corsair Link interface that does not answer the probe is ignored.
            }
            catch (UnauthorizedAccessException)
            {
                // Leave a Corsair Link interface owned by another process untouched.
            }

            return false;
        }

        /// <summary>
        /// Processes advance sequence for the Corsair link controller component.
        /// </summary>
        private void AdvanceSequence()
        {
            if (_sequence == byte.MaxValue)
            {
                _sequence = 1;
            }
            else
            {
                ++_sequence;
            }
        }

        /// <summary>
        /// Writes register core to the underlying device or platform.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteRegisterCore(byte channel, byte register, byte value)
        {
            // Retry the write/readback pair once when the first transaction is not confirmed.
            for (int attempt = 0; attempt < 2; ++attempt)
            {
                if (ExchangeCore(channel, 0x06, new[] { register, value }, out _)
                 && ExchangeCore(channel, 0x07, new[] { register }, out var response)
                 && response.Length >= 4
                 && response[3] == value)
                {
                    return true;
                }

                _delay(50);
            }

            return false;
        }

        #endregion
    }
}
