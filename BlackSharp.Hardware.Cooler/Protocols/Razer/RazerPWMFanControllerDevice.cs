// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Razer
{
    /// <summary>
    /// Provides the razer PWM fan controller device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class RazerPWMFanControllerDevice : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="RazerPWMFanControllerDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="connection">The optional HID report connection.</param>
        public RazerPWMFanControllerDevice(
            HIDDevice device,
            CoolerHardwareProviderOptions options,
            IHIDReportConnection connection = null)
            : base(device, options, "Razer", "PWM PC Fan Controller", CoolerProtocol.RazerPWMFanController, connection)
        {
            Name = "Razer PWM PC Fan Controller";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of channel count.
        /// </summary>
        private const int  ChannelCount                  = 8;

        /// <summary>
        /// Defines the expected size of feature report length.
        /// </summary>
        private const int  FeatureReportLength           = 91;

        /// <summary>
        /// Defines the fixed device read delay milliseconds value used by this component.
        /// </summary>
        private const int  DeviceReadDelayMilliseconds   = 5;

        /// <summary>
        /// Defines the maximum duration allowed for device busy timeout milliseconds.
        /// </summary>
        private const int  DeviceBusyTimeoutMilliseconds = 500;

        /// <summary>
        /// Defines the fixed command class info value used by this component.
        /// </summary>
        private const byte CommandClassInfo              = 0x00;

        /// <summary>
        /// Defines the fixed command class PWM value used by this component.
        /// </summary>
        private const byte CommandClassPwm               = 0x0D;

        /// <summary>
        /// Defines the fixed command get firmware value used by this component.
        /// </summary>
        private const byte CommandGetFirmware            = 0x87;

        /// <summary>
        /// Defines the fixed command get channel speed value used by this component.
        /// </summary>
        private const byte CommandGetChannelSpeed        = 0x81;

        /// <summary>
        /// Defines the fixed command set channel mode value used by this component.
        /// </summary>
        private const byte CommandSetChannelMode         = 0x02;

        /// <summary>
        /// Defines the fixed command set channel percent value used by this component.
        /// </summary>
        private const byte CommandSetChannelPercent      = 0x0D;

        /// <summary>
        /// Defines the fixed channel base value used by this component.
        /// </summary>
        private const byte ChannelBase                   = 0x05;

        /// <summary>
        /// Stores the known fan controls entries used by this component.
        /// </summary>
        private readonly CoolerFanControlChannel[] _fanControls     = new CoolerFanControlChannel[ChannelCount];

        /// <summary>
        /// Stores the known last duty percent entries used by this component.
        /// </summary>
        private readonly double?[]                 _lastDutyPercent = new double?[ChannelCount];

        /// <summary>
        /// Stores the sequence ID state associated with this instance.
        /// </summary>
        private byte                               _sequenceID;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!ReadFirmware())
            {
                return false;
            }

            InitializeSensorModel();

            Refresh();

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            bool success = false;

            // Treat channel reads independently so one stalled fan does not hide valid readings from the others.
            for (int i = 0; i < ChannelCount; ++i)
            {
                if (TryReadFanSpeed(i, out var rpm))
                {
                    UpdateChannel(i, rpm, _lastDutyPercent[i]);

                    success = true;
                }
                else
                {
                    UpdateChannel(i, null, _lastDutyPercent[i]);
                }
            }

            if (!success)
            {
                // A completely failed transaction invalidates duty values as well as the individual RPM samples.
                ClearSensorValues();
            }

            return success;
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            return TrySetManualFanDutyPercentCore(
                control,
                dutyPercent,
                (channel, duty) => TrySetChannelModeToManual(channel)
                                && TrySetChannelDuty(channel, duty));
        }

        /// <summary>
        /// Determines whether supported.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSupported(HIDDevice device)
        {
            if (device == null
             || device.VendorID  != 0x1532
             || device.ProductID != 0x0F3C)
            {
                return false;
            }

            return !device.InterfaceNumber.HasValue
                || device.InterfaceNumber.Value == 0;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Applies a manual duty request through a caller-provided protocol write boundary.
        /// </summary>
        internal bool TrySetManualFanDutyPercentCore(
            CoolerFanControlChannel control,
            int dutyPercent,
            Func<int, byte, bool> writeDuty)
        {
            var channel = _fanControls.IndexOfReference(control);

            if (channel < 0 || !control.CanSetManualDuty || writeDuty == null)
            {
                return false;
            }

            var duty = (byte)ClampDuty(dutyPercent, control.MinimumDutyPercent);

            if (!writeDuty(channel, duty))
            {
                return false;
            }

            _lastDutyPercent[channel]  = duty;
            control.CurrentDutyPercent = duty;
            control.CurrentMode        = FanControlMode.ManualDuty;

            SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + (channel + 1), duty);

            return true;
        }

        /// <summary>
        /// Creates the fixed sensor and control topology after the device identity has been confirmed.
        /// </summary>
        internal void InitializeSensorModel()
        {
            for (int i = 1; i <= ChannelCount; ++i)
            {
                var fanSensor = AddSensor(HardwareSensorID.FanPrefix + "Fan" + i, new LocalizedSensorName(SensorNameKey.FanNumber, i), SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                AddSensor(HardwareSensorID.DutyPrefix + "Fan" + i, new LocalizedSensorName(SensorNameKey.FanControlNumber, i), SensorType.Level, HardwareUnits.Percent);

                _fanControls[i - 1] =
                    AddFanControl(
                        HardwareControlID.ControlPrefix + "Fan" + i,
                        new LocalizedSensorName(SensorNameKey.FanControlNumber, i),
                        fanSensor.ID,
                        ControlType.Fan,
                        true,
                        false,
                        Options.EnableFanControlWrites,
                        0,
                        "Razer PWM writes set a channel to manual mode and then send a direct duty-percent command.");
            }
        }

        /// <summary>
        /// Applies one fan-channel sample to the registered sensor and control model.
        /// </summary>
        /// <param name="channel">The zero-based channel index.</param>
        /// <param name="rpm">The optional fan speed.</param>
        /// <param name="dutyPercent">The optional last commanded duty percentage.</param>
        internal void UpdateChannel(int channel, int? rpm, double? dutyPercent)
        {
            if (channel < 0 || channel >= ChannelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(channel));
            }

            _lastDutyPercent[channel] = dutyPercent;

            SetSensorValue(HardwareSensorID.FanPrefix  + "Fan" + (channel + 1), rpm        );
            SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + (channel + 1), dutyPercent);

            if (dutyPercent.HasValue)
            {
                _fanControls[channel].CurrentDutyPercent = dutyPercent;
                _fanControls[channel].CurrentMode        = FanControlMode.ManualDuty;
            }
        }

        /// <summary>
        /// Performs the Razer feature-report exchange independently from the HID transport implementation.
        /// </summary>
        /// <param name="packet">The command packet to send.</param>
        /// <param name="setFeature">Writes a feature report.</param>
        /// <param name="getFeature">Reads the next feature report.</param>
        /// <param name="delay">Waits between device operations.</param>
        /// <param name="response">Receives the final response packet.</param>
        /// <returns><see langword="true"/> when the device returned a valid success response.</returns>
        internal static bool TryWriteAndReadCore(
            Packet packet,
            Action<byte[]> setFeature,
            Func<byte[]> getFeature,
            Action<int> delay,
            out Packet response)
        {
            response = null;

            try
            {
                setFeature(packet.ToBuffer());
                delay(DeviceReadDelayMilliseconds);

                response = Packet.FromBuffer(getFeature());

                int waited = 0;

                // Poll busy responses until the accumulated retry delay reaches the device timeout.
                while (response.Status == DeviceStatus.Busy
                    && waited < DeviceBusyTimeoutMilliseconds)
                {
                    delay(DeviceReadDelayMilliseconds);

                    waited += DeviceReadDelayMilliseconds;
                    response = Packet.FromBuffer(getFeature());
                }

                return response.Status == DeviceStatus.Success
                    && response.IsChecksumValid;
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
        /// Processes next sequence ID for the razer PWM fan controller device component.
        /// </summary>
        /// <returns>The value produced by next sequence ID.</returns>
        internal byte NextSequenceID()
        {
            _sequenceID += 0x02;

            if (_sequenceID == 0)
            {
                _sequenceID = 0x02;
            }

            return _sequenceID;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads firmware from the underlying device or platform.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadFirmware()
        {
            var packet = new Packet(NextSequenceID(), CommandClassInfo, CommandGetFirmware, 0);

            if (!TryWriteAndRead(packet, out var response))
            {
                return false;
            }

            FirmwareVersion = response.Data[0] + "." +
                response.Data[1].ToString("D2") + "." +
                response.Data[2].ToString("D2");

            return true;
        }

        /// <summary>
        /// Attempts to read fan speed.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="rpm">When this method returns, contains the RPM result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadFanSpeed(int channel, out int rpm)
        {
            rpm = 0;

            var packet = new Packet(NextSequenceID(), CommandClassPwm, CommandGetChannelSpeed, 6);

            packet.Data[0] = 0x01;
            packet.Data[1] = (byte)(ChannelBase + channel);

            if (!TryWriteAndRead(packet, out var response))
            {
                return false;
            }

            rpm = response.Data.ToUInt16BigEndian(4);

            return true;
        }

        /// <summary>
        /// Attempts to set channel mode to manual.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetChannelModeToManual(int channel)
        {
            var packet = new Packet(NextSequenceID(), CommandClassPwm, CommandSetChannelMode, 3);

            packet.Data[0] = 0x01;
            packet.Data[1] = (byte)(ChannelBase + channel);
            packet.Data[2] = 0x04;

            return TryWriteAndRead(packet, out _);
        }

        /// <summary>
        /// Attempts to set channel duty.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetChannelDuty(int channel, byte duty)
        {
            var packet = new Packet(NextSequenceID(), CommandClassPwm, CommandSetChannelPercent, 3);

            packet.Data[0] = 0x01;
            packet.Data[1] = (byte)(ChannelBase + channel);
            packet.Data[2] = duty;

            return TryWriteAndRead(packet, out _);
        }

        /// <summary>
        /// Attempts to write and read.
        /// </summary>
        /// <param name="packet">The packet used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWriteAndRead(Packet packet, out Packet response)
        {
            response = null;

            // Razer's protocol performs a feature-report write followed by a delayed feature read;
            // reading immediately can return the response to the previous command.
            if (!TryOpenFeatureStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                return TryWriteAndReadCore(
                    packet,
                    request => SetFeatureReport(stream, request),
                    () =>
                    {
                        var buffer = new byte[FeatureReportLength];

                        GetFeatureReport(stream, buffer);

                        return buffer;
                    },
                    Thread.Sleep,
                    out response);
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defines the supported device status values.
        /// </summary>
        internal enum DeviceStatus : byte
        {
            /// <summary>
            /// Uses the default device status behavior.
            /// </summary>
            Default = 0x00,

            /// <summary>
            /// Identifies the busy device status option.
            /// </summary>
            Busy    = 0x01,

            /// <summary>
            /// Identifies the success device status option.
            /// </summary>
            Success = 0x02,

            /// <summary>
            /// Identifies the error device status option.
            /// </summary>
            Error   = 0x03,

            /// <summary>
            /// Identifies the timeout device status option.
            /// </summary>
            Timeout = 0x04,

            /// <summary>
            /// Identifies the invalid device status option.
            /// </summary>
            Invalid = 0x05,
        }

        /// <summary>
        /// Provides the packet implementation used by the hardware monitoring system.
        /// </summary>
        internal sealed class Packet
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="Packet"/> class.
            /// </summary>
            /// <param name="sequenceID">The sequence identifier.</param>
            /// <param name="commandClass">The command class used by the operation.</param>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="dataLength">The data length used by the operation.</param>
            public Packet(byte sequenceID, byte commandClass, byte command, byte dataLength)
            {
                ReportID     = 0x01;
                SequenceID   = sequenceID;
                CommandClass = commandClass;
                Command      = command;
                DataLength   = dataLength;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the command.
            /// </summary>
            public byte Command { get; private set; }

            /// <summary>
            /// Gets or sets the command class.
            /// </summary>
            public byte CommandClass { get; private set; }

            /// <summary>
            /// Gets the data associated with this instance.
            /// </summary>
            public byte[] Data { get; } = new byte[80];

            /// <summary>
            /// Gets or sets the data length.
            /// </summary>
            public byte DataLength { get; private set; }

            /// <summary>
            /// Gets or sets a value indicating whether the checksum valid condition is present.
            /// </summary>
            public bool IsChecksumValid { get; private set; } = true;

            /// <summary>
            /// Gets or sets the report identifier.
            /// </summary>
            public byte ReportID { get; private set; }

            /// <summary>
            /// Gets or sets the sequence identifier.
            /// </summary>
            public byte SequenceID { get; private set; }

            /// <summary>
            /// Gets or sets the status.
            /// </summary>
            public DeviceStatus Status { get; internal set; }

            #endregion

            #region Public

            /// <summary>
            /// Processes to buffer for the packet component.
            /// </summary>
            /// <returns>The to buffer entries.</returns>
            public byte[] ToBuffer()
            {
                var buffer = new byte[FeatureReportLength];

                buffer[0] = ReportID;
                buffer[1] = (byte)Status;
                buffer[2] = SequenceID;
                buffer[5] = 0x00;
                buffer[6] = DataLength;
                buffer[7] = CommandClass;
                buffer[8] = Command;

                Buffer.BlockCopy(Data, 0, buffer, 9, Data.Length);

                buffer[89] = GenerateChecksum(buffer);

                return buffer;
            }

            /// <summary>
            /// Processes from buffer for the packet component.
            /// </summary>
            /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
            /// <returns>The value produced by from buffer.</returns>
            public static Packet FromBuffer(byte[] buffer)
            {
                var packet = new Packet(buffer[2], buffer[7], buffer[8], buffer[6])
                {
                    ReportID        = buffer[0],
                    Status          = (DeviceStatus)buffer[1],
                    IsChecksumValid = GenerateChecksum(buffer) == buffer[89],
                };

                Buffer.BlockCopy(buffer, 9, packet.Data, 0, packet.Data.Length);

                return packet;
            }

            #endregion

            #region Private

            /// <summary>
            /// Processes generate checksum for the packet component.
            /// </summary>
            /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
            /// <returns>The value produced by generate checksum.</returns>
            private static byte GenerateChecksum(byte[] buffer)
            {
                byte result = 0;

                for (int i = 3; i < 89; ++i)
                {
                    result ^= buffer[i];
                }

                return result;
            }

            #endregion
        }

        #endregion
    }
}
