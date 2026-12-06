// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.Ports;
using System.Text;
using WindowsDeviceStream = BlackSharp.IO.Ports.Interop.Windows.WindowsDeviceStream;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the Corsair link USB xpress controller implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CorsairLinkUSBXpressController : IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CorsairLinkUSBXpressController"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="deviceInfo"/> is <see langword="null"/>.
        /// </exception>
        public CorsairLinkUSBXpressController(USBXpressDeviceInfo deviceInfo, PSUHardwareProviderOptions options)
            : this(deviceInfo, options, null, Thread.Sleep)
        {
        }

        /// <summary>
        /// Initializes a controller with an explicit protocol transport.
        /// </summary>
        internal CorsairLinkUSBXpressController(
            USBXpressDeviceInfo deviceInfo,
            PSUHardwareProviderOptions options,
            ICorsairLinkUSBXpressTransport transport)
            : this(deviceInfo, options, transport, Thread.Sleep)
        {
        }

        /// <summary>
        /// Initializes a controller with an explicit protocol transport and retry-delay boundary.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="transport">The transport used by the operation.</param>
        /// <param name="delay">Waits between protocol operations.</param>
        internal CorsairLinkUSBXpressController(
            USBXpressDeviceInfo deviceInfo,
            PSUHardwareProviderOptions options,
            ICorsairLinkUSBXpressTransport transport,
            Action<int> delay)
        {
            _deviceInfo = deviceInfo ?? throw new ArgumentNullException(nameof(deviceInfo));
            _options    = options    ?? throw new ArgumentNullException(nameof(options   ));
            _delay      = delay      ?? throw new ArgumentNullException(nameof(delay     ));

            _injectedTransport = transport;

            _isModernProtocol = deviceInfo.ProductID >= PSUUSBProductIDs.CorsairAX850i
                             && deviceInfo.ProductID <= PSUUSBProductIDs.CorsairAX1600i;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed configure I/O control value used by this component.
        /// </summary>
        private const uint ConfigureIOControl  = 0x222024;

        /// <summary>
        /// Defines the fixed receive I/O control value used by this component.
        /// </summary>
        private const uint ReceiveIOControl    = 0x222080;

        /// <summary>
        /// Defines the fixed flush I/O control value used by this component.
        /// </summary>
        private const uint FlushIOControl      = 0x222088;

        /// <summary>
        /// Defines the fixed read SMBus command value used by this component.
        /// </summary>
        private const byte ReadSMBusCommand    = 0x12;

        /// <summary>
        /// Defines the fixed acknowledgement OK value used by this component.
        /// </summary>
        private const byte AcknowledgementOK   = 0x00;

        /// <summary>
        /// Defines the fixed acknowledgement busy value used by this component.
        /// </summary>
        private const byte AcknowledgementBusy = 0x80;

        /// <summary>
        /// Stores the known encode table entries used by this component.
        /// </summary>
        private static readonly byte[] s_encodeTable =
        {
            0x55, 0x56, 0x59, 0x5A, 0x65, 0x66, 0x69, 0x6A,
            0x95, 0x96, 0x99, 0x9A, 0xA5, 0xA6, 0xA9, 0xAA,
        };

        /// <summary>
        /// Stores the known initialization command entries used by this component.
        /// </summary>
        private static readonly byte[] s_initializationCommand = { 0x11, 0x02, 0x64, 0x00, 0x00, 0x00, 0x00 };

        /// <summary>
        /// Stores the device info state associated with this instance.
        /// </summary>
        private readonly USBXpressDeviceInfo        _deviceInfo;

        /// <summary>
        /// Waits between protocol operations.
        /// </summary>
        private readonly Action<int>                _delay;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly PSUHardwareProviderOptions _options;

        /// <summary>
        /// Stores the is modern protocol state associated with this instance.
        /// </summary>
        private readonly bool                       _isModernProtocol;

        /// <summary>
        /// Stores the injected transport state associated with this instance.
        /// </summary>
        private readonly ICorsairLinkUSBXpressTransport _injectedTransport;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                     _syncRoot = new();

        /// <summary>
        /// Stores the stream state associated with this instance.
        /// </summary>
        private WindowsDeviceStream  _stream;

        /// <summary>
        /// Stores the serial stream state associated with this instance.
        /// </summary>
        private SerialDeviceStream   _serialStream;

        /// <summary>
        /// Stores the Linux USB device state associated with this instance.
        /// </summary>
        private LinuxUSBXpressDevice _linuxUSBDevice;

        /// <summary>
        /// Stores the initialized state associated with this instance.
        /// </summary>
        private bool                 _initialized;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            lock (_syncRoot)
            {
                DisposeStreamCore();
            }
        }

        /// <summary>
        /// Processes initialize for the Corsair link USB xpress controller component.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool Initialize()
        {
            if (!PSUAccessMutexes.TryAcquireCorsairLinkAccess(_options.CorsairLinkAccessMutex, out var guard))
            {
                return false;
            }

            using (guard)
            {
                lock (_syncRoot)
                {
                    return InitializeCore();
                }
            }
        }

        /// <summary>
        /// Reads model from the underlying device or platform.
        /// </summary>
        /// <param name="model">When this method returns, contains the model result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool ReadModel(out string model)
        {
            model = string.Empty;

            // Corsair Link devices share a bus-level mutex; the instance lock additionally protects protocol state.
            if (!PSUAccessMutexes.TryAcquireCorsairLinkAccess(_options.CorsairLinkAccessMutex, out var guard))
            {
                return false;
            }

            using (guard)
            {
                lock (_syncRoot)
                {
                    if (!InitializeCore()
                     || !WriteRegisterCore(0, 0)
                     || !ReadBytesCore(0x9A, 7, out var data))
                    {
                        return false;
                    }

                    int length = 0;

                    // Firmware pads the fixed-width ASCII field with either NUL or 0xFF bytes.
                    while (length < data.Length && data[length] != 0 && data[length] != byte.MaxValue)
                    {
                        ++length;
                    }

                    if (length <= 0)
                    {
                        return false;
                    }

                    model = Encoding.ASCII.GetString(data, 0, length).Trim();

                    return !string.IsNullOrWhiteSpace(model);
                }
            }
        }

        /// <summary>
        /// Reads word from the underlying device or platform.
        /// </summary>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool ReadWord(byte page, byte register, out ushort value)
        {
            value = 0;

            if (!PSUAccessMutexes.TryAcquireCorsairLinkAccess(_options.CorsairLinkAccessMutex, out var guard))
            {
                return false;
            }

            using (guard)
            {
                lock (_syncRoot)
                {
                    if (!InitializeCore()
                     || !WriteRegisterCore(0, page)
                     || !ReadBytesCore(register, 2, out var data))
                    {
                        return false;
                    }

                    value = data.ToUInt16LittleEndian(0);

                    return value != ushort.MaxValue;
                }
            }
        }

        /// <summary>
        /// Reads byte from the underlying device or platform.
        /// </summary>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool ReadByte(byte page, byte register, out byte value)
        {
            value = 0;

            if (!PSUAccessMutexes.TryAcquireCorsairLinkAccess(_options.CorsairLinkAccessMutex, out var guard))
            {
                return false;
            }

            using (guard)
            {
                lock (_syncRoot)
                {
                    if (!InitializeCore()
                     || !WriteRegisterCore(0, page)
                     || !ReadBytesCore(register, 1, out var data))
                    {
                        return false;
                    }

                    value = data[0];

                    return value != byte.MaxValue;
                }
            }
        }

        /// <summary>
        /// Writes byte to the underlying device or platform.
        /// </summary>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool WriteByte(byte register, byte value)
        {
            if (!PSUAccessMutexes.TryAcquireCorsairLinkAccess(_options.CorsairLinkAccessMutex, out var guard))
            {
                return false;
            }

            using (guard)
            {
                lock (_syncRoot)
                {
                    return InitializeCore() && WriteByteCore(register, value, 6);
                }
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Determines whether response header.
        /// </summary>
        /// <param name="value">The value to use for is response header.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsResponseHeader(byte value)
        {
            return value == 0xA8
                || value == 0xA9
                || value == 0xAA;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes dispose stream core for the Corsair link USB xpress controller component.
        /// </summary>
        private void DisposeStreamCore()
        {
            _initialized = false;

            _stream           ?.Dispose();
            _serialStream     ?.Dispose();
            _linuxUSBDevice   ?.Dispose();
            _injectedTransport?.Dispose();

            _stream         = null;
            _serialStream   = null;
            _linuxUSBDevice = null;
        }

        /// <summary>
        /// Processes encode for the Corsair link USB xpress controller component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>The encode entries.</returns>
        private static byte[] Encode(byte[] data)
        {
            var result = new byte[data.Length * 2 + 2];

            result[0] = (byte)(s_encodeTable[0] & 0xFC);

            int offset = 1;

            for (int i = 0; i < data.Length; ++i)
            {
                result[offset++] = s_encodeTable[data[i] & 0x0F];
                result[offset++] = s_encodeTable[data[i] >> 4];
            }

            result[result.Length - 1] = 0;

            return result;
        }

        /// <summary>
        /// Initializes core.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool InitializeCore()
        {
            if (_initialized && IsTransportOpen())
            {
                return true;
            }

            DisposeStreamCore();

            if (!OpenTransportCore()
             || !FlushTransportCore()
             || !ConfigureTransportCore()
             || !SendPacketCore(s_initializationCommand)
             || !ReceiveInitializationAcknowledgementCore())
            {
                DisposeStreamCore();

                return false;
            }

            _initialized = true;

            return true;
        }

        /// <summary>
        /// Processes flush transport core for the Corsair link USB xpress controller component.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool FlushTransportCore()
        {
            if (_injectedTransport != null)
            {
                return _injectedTransport.Flush();
            }

            if (_stream != null)
            {
                var flushCommand = new byte[] { 0x08 };

                return _stream.DeviceControl(FlushIOControl, flushCommand, null, _options.IOTimeoutMilliseconds, out _);
            }

            if (_serialStream != null)
            {
                return _serialStream.Purge();
            }

            return _linuxUSBDevice?.Flush(_options.IOTimeoutMilliseconds) == true;
        }

        /// <summary>
        /// Processes configure transport core for the Corsair link USB xpress controller component.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ConfigureTransportCore()
        {
            if (_injectedTransport != null)
            {
                return _injectedTransport.Configure();
            }

            if (_stream == null)
            {
                return true;
            }

            var configuration = new byte[12];

            configuration[1]  = 30;
            configuration[6]  = 4;
            configuration[8]  = 0x00;
            configuration[9]  = 0xC2;
            configuration[10] = 0x01;
            configuration[11] = 0x00;

            var configurationResult = new byte[configuration.Length];

            return _stream.DeviceControl(
                ConfigureIOControl,
                configuration,
                configurationResult,
                _options.IOTimeoutMilliseconds,
                out _);
        }

        /// <summary>
        /// Determines whether transport open.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool IsTransportOpen()
        {
            return _injectedTransport?.IsOpen == true
                || (_stream != null && !_stream.IsInvalid)
                || _serialStream?.IsOpen == true
                || _linuxUSBDevice?.IsOpen == true;
        }

        /// <summary>
        /// Opens transport core.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool OpenTransportCore()
        {
            if (_injectedTransport != null)
            {
                return _injectedTransport.Open();
            }

            // The same bridge protocol is reachable through three OS-specific transports. Once opened, all higher
            // layers operate on the common encoded byte stream.
            switch (_deviceInfo.TransportKind)
            {
                case USBXpressTransportKind.WindowsDevice:
                {
                    _stream = WindowsDeviceStream.Open(_deviceInfo.DevicePath);

                    return _stream != null;
                }
                case USBXpressTransportKind.SerialPort:
                {
                    _serialStream = SerialDeviceStream.Open(
                        _deviceInfo.DevicePath,
                        115200,
                        _options.IOTimeoutMilliseconds,
                        enableRTS: false,
                        purgeAfterConfigure: true);

                    return _serialStream != null;
                }
                case USBXpressTransportKind.LibUsb:
                {
                    _linuxUSBDevice = LinuxUSBXpressDevice.Open(_deviceInfo, _options.IOTimeoutMilliseconds);

                    return _linuxUSBDevice != null;
                }
                default:
                    return false;
            }
        }

        /// <summary>
        /// Reads transport core from the underlying device or platform.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="minimumLength">The minimum length used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadTransportCore(byte[] buffer, int minimumLength, out int bytesReturned)
        {
            bytesReturned = 0;

            if (buffer == null
             || minimumLength <= 0
             || minimumLength > buffer.Length)
            {
                return false;
            }

            if (_injectedTransport != null)
            {
                return _injectedTransport.Read(buffer, minimumLength, out bytesReturned);
            }

            // The protocol is shared by the Windows device-control, serial and Linux USB transports.
            // Keep their minimum-length guarantees aligned before the response is decoded by the caller.
            if (_stream != null)
            {
                return _stream.DeviceControl(
                    ReceiveIOControl,
                    null,
                    buffer,
                    _options.IOTimeoutMilliseconds,
                    out bytesReturned);
            }

            if (_serialStream != null)
            {
                if (!_serialStream.ReadAtLeast(minimumLength, buffer.Length, _options.IOTimeoutMilliseconds, out var data))
                {
                    return false;
                }

                bytesReturned = data.Length;
                Buffer.BlockCopy(data, 0, buffer, 0, data.Length);

                return true;
            }

            return _linuxUSBDevice?.ReadAtLeast(buffer, minimumLength, _options.IOTimeoutMilliseconds, out bytesReturned) == true;
        }

        /// <summary>
        /// Writes transport core to the underlying device or platform.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="bytesWritten">When this method returns, contains the bytes written result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteTransportCore(byte[] data, out int bytesWritten)
        {
            bytesWritten = 0;

            if (_injectedTransport != null)
            {
                return _injectedTransport.Write(data, out bytesWritten);
            }

            if (_stream != null)
            {
                return _stream.Write(data, _options.IOTimeoutMilliseconds, out bytesWritten);
            }

            if (_serialStream != null)
            {
                return _serialStream.Write(data, _options.IOTimeoutMilliseconds, out bytesWritten);
            }

            return _linuxUSBDevice?.Write(data, _options.IOTimeoutMilliseconds, out bytesWritten) == true;
        }

        /// <summary>
        /// Reads bytes core from the underlying device or platform.
        /// </summary>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadBytesCore(byte register, int length, out byte[] data)
        {
            data = null;

            if (length <= 0 || length > byte.MaxValue)
            {
                return false;
            }

            var request = new byte[]
            {
                0x13,
                0x03,
                0x06,
                0x01,
                0x07,
                checked((byte)length),
                register,
            };

            var readCommand = new byte[]
            {
                0x08,
                0x07,
                checked((byte)length),
            };

            // First ask the embedded SMBus bridge to stage the register data.
            if (!SendPacketCore(request) || !ReceiveAcknowledgementCore())
            {
                return false;
            }

            // Modern controllers expose an explicit completion handshake before the USB read command is legal.
            if (_isModernProtocol && !CompleteModernSMBusCommandCore())
            {
                return false;
            }

            return SendPacketCore(readCommand)
                && ReceiveDataCore(length, out data);
        }

        /// <summary>
        /// Receives acknowledgement core.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReceiveAcknowledgementCore()
        {
            var response = new byte[4];

            return ReadTransportCore(response, 1, out var bytesReturned)
                && bytesReturned > 0
                && IsResponseHeader(response[0]);
        }

        /// <summary>
        /// Receives initialization acknowledgement core.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReceiveInitializationAcknowledgementCore()
        {
            return ReceiveDataCore(2, out var data)
                && data[0] == AcknowledgementOK;
        }

        /// <summary>
        /// Receives data core.
        /// </summary>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReceiveDataCore(int length, out byte[] data)
        {
            data = null;

            // The bridge encodes every binary byte as two transport-safe nibbles and prefixes a response marker.
            var response = new byte[length * 2 + 2];

            if (!ReadTransportCore(response, length * 2 + 1, out var bytesReturned)
             || bytesReturned < length * 2 + 1
             || !IsResponseHeader(response[0]))
            {
                return false;
            }

            var decoded = new byte[length];

            // Reassemble every response byte from the controller's two encoded nibbles.
            for (int i = 0; i < length; ++i)
            {
                if (!TryDecodeNibble(response[1 + i * 2], out var low)
                 || !TryDecodeNibble(response[2 + i * 2], out var high))
                {
                    return false;
                }

                decoded[i] = (byte)(low | high << 4);
            }

            data = decoded;

            return true;
        }

        /// <summary>
        /// Sends packet core.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool SendPacketCore(byte[] data)
        {
            var encoded = Encode(data);

            return WriteTransportCore(encoded, out var bytesWritten)
                && bytesWritten == encoded.Length;
        }

        /// <summary>
        /// Attempts to decode nibble.
        /// </summary>
        /// <param name="encoded">The encoded used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryDecodeNibble(byte encoded, out byte value)
        {
            for (byte i = 0; i < s_encodeTable.Length; ++i)
            {
                if (s_encodeTable[i] == encoded)
                {
                    value = i;

                    return true;
                }
            }

            value = 0;

            return false;
        }

        /// <summary>
        /// Writes byte core to the underlying device or platform.
        /// </summary>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <param name="attempts">The attempts used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteByteCore(byte register, byte value, int attempts)
        {
            for (int attempt = 0; attempt < attempts; ++attempt)
            {
                if (WriteBytesCore(register, new[] { value }))
                {
                    return true;
                }

                _delay(50);
            }

            return false;
        }

        /// <summary>
        /// Writes bytes core to the underlying device or platform.
        /// </summary>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteBytesCore(byte register, byte[] data)
        {
            if (data == null || data.Length <= 0 || data.Length >= byte.MaxValue)
            {
                return false;
            }

            var request = new byte[data.Length + 5];

            request[0] = 0x13;
            request[1] = 0x01;
            request[2] = 0x04;
            request[3] = checked((byte)(data.Length + 1));
            request[4] = register;

            Buffer.BlockCopy(data, 0, request, 5, data.Length);

            if (!SendPacketCore(request) || !ReceiveAcknowledgementCore())
            {
                return false;
            }

            return !_isModernProtocol || CompleteModernSMBusCommandCore();
        }

        /// <summary>
        /// Processes complete modern SMBus command core for the Corsair link USB xpress controller component.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool CompleteModernSMBusCommandCore()
        {
            _delay(1);

            // Poll the bridge status up to 100 times while the asynchronous SMBus transaction reports BUSY.
            for (int attempt = 0; attempt < 100; ++attempt)
            {
                if (!SendPacketCore(new[] { ReadSMBusCommand })
                 || !ReceiveSMBusCommandStatusCore(out var acknowledgement))
                {
                    return false;
                }

                if (acknowledgement == AcknowledgementOK)
                {
                    _delay(1);

                    return true;
                }

                // Only BUSY is retryable; every other acknowledgement is a terminal protocol failure.
                if (acknowledgement != AcknowledgementBusy)
                {
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Receives SMBus command status core.
        /// </summary>
        /// <param name="acknowledgement">When this method returns, contains the acknowledgement result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReceiveSMBusCommandStatusCore(out byte acknowledgement)
        {
            acknowledgement = AcknowledgementOK;

            var response = new byte[4];

            if (!ReadTransportCore(response, 1, out var bytesReturned)
             || bytesReturned <= 0
             || !IsResponseHeader(response[0]))
            {
                return false;
            }

            if (bytesReturned == 1)
            {
                // Older bridge firmware returns only the response header for success; explicit status bytes were
                // introduced later and remain optional.
                return true;
            }

            if (bytesReturned < 3
             || !TryDecodeNibble(response[1], out var low)
             || !TryDecodeNibble(response[2], out var high))
            {
                return false;
            }

            acknowledgement = (byte)(low | high << 4);

            return true;
        }

        /// <summary>
        /// Writes register core to the underlying device or platform.
        /// </summary>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteRegisterCore(byte register, byte value)
        {
            return WriteRegisterCore(register, value, 2);
        }

        /// <summary>
        /// Writes register core to the underlying device or platform.
        /// </summary>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <param name="attempts">The attempts used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteRegisterCore(byte register, byte value, int attempts)
        {
            // Retry the register write and readback until the controller confirms the requested value.
            for (int attempt = 0; attempt < attempts; ++attempt)
            {
                if (WriteBytesCore(register, new[] { value })
                 && ReadBytesCore(register, 1, out var response)
                 && response[0] == value)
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
