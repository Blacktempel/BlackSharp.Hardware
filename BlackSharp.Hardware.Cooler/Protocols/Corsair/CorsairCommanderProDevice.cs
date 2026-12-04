// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Corsair
{
    /// <summary>
    /// Provides the Corsair commander pro device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CorsairCommanderProDevice : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CorsairCommanderProDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="connection">The report connection, or null to open the enumerated device.</param>
        public CorsairCommanderProDevice(HIDDevice device, CoolerHardwareProviderOptions options, IHIDReportConnection connection = null)
            : base(device, options, "Corsair", GetModelName(device), CoolerProtocol.CorsairCommanderPro, connection)
        {
            Name = "Corsair " + Model;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies Corsair USB devices.
        /// </summary>
        private const int VendorID = 0x1B1C;

        /// <summary>
        /// Identifies the Lighting Node Core.
        /// </summary>
        private const int LightingNodeCoreProductID = 0x0C1A;

        /// <summary>
        /// Identifies the Obsidian 1000D controller.
        /// </summary>
        private const int Obsidian1000DProductID = 0x1D00;

        /// <summary>
        /// Identifies the Obsidian 500D controller.
        /// </summary>
        private const int Obsidian500DProductID = 0x1D02;

        /// <summary>
        /// Identifies the Spec Omega controller.
        /// </summary>
        private const int SpecOmegaProductID = 0x1D04;

        /// <summary>
        /// Identifies the Crystal 280X controller.
        /// </summary>
        private const int Crystal280XProductID = 0x1D06;

        /// <summary>
        /// Identifies the Crystal 680X controller.
        /// </summary>
        private const int Crystal680XProductID = 0x1D08;

        /// <summary>
        /// Identifies the Crystal 570X controller.
        /// </summary>
        private const int Crystal570XProductID = 0x1D0A;

        /// <summary>
        /// Defines the expected size of fan count.
        /// </summary>
        private const int FanCount             = 6;

        /// <summary>
        /// Defines the expected size of sensor count.
        /// </summary>
        private const int SensorCount          = 4;

        /// <summary>
        /// Defines the expected size of voltage count.
        /// </summary>
        private const int VoltageCount         = 3;

        /// <summary>
        /// Defines the expected size of command report length.
        /// </summary>
        private const int CommandReportLength  = 64;

        /// <summary>
        /// Defines the expected size of response report length.
        /// </summary>
        private const int ResponseReportLength = 17;

        /// <summary>
        /// Stores the known present fans entries used by this component.
        /// </summary>
        private readonly bool[]                    _presentFans         = new bool[FanCount];

        /// <summary>
        /// Stores the known present temperatures entries used by this component.
        /// </summary>
        private readonly bool[]                    _presentTemperatures = new bool[SensorCount];

        /// <summary>
        /// Stores the known fan controls entries used by this component.
        /// </summary>
        private readonly CoolerFanControlChannel[] _fanControls         = new CoolerFanControlChannel[FanCount];

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            // Establish the Commander Pro channel modes before polling so voltage and fan inputs are interpreted with the configured sensor types.
            if (!TryReadPresence(0x10, SensorCount, _presentTemperatures)
             || !TryReadPresence(0x20, FanCount, _presentFans))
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

            // Probe only temperature channels detected during initialization; absent probes otherwise time out on every refresh.
            for (int i = 0; i < SensorCount; ++i)
            {
                if (!_presentTemperatures[i])
                {
                    continue;
                }

                if (TrySendCommand(0x11, (byte)i, out var data))
                {
                    UpdateTemperature(i, data);

                    success = true;
                }
                else
                {
                    UpdateTemperature(i, null);
                }
            }

            // Refresh fan speed and control state independently for each detected channel.
            for (int i = 0; i < FanCount; ++i)
            {
                if (!_presentFans[i])
                {
                    continue;
                }

                if (TrySendCommand(0x21, (byte)i, out var data))
                {
                    UpdateFan(i, data);

                    success = true;
                }
                else
                {
                    UpdateFan(i, null);
                }
            }

            // Query every controller voltage rail and clear sensors whose command fails.
            for (int i = 0; i < VoltageCount; ++i)
            {
                if (TrySendCommand(0x12, (byte)i, out var data))
                {
                    UpdateVoltage(i, data);

                    success = true;
                }
                else
                {
                    UpdateVoltage(i, null);
                }
            }

            if (!success)
            {
                ClearSensorValues();
            }

            return success;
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
            if (device == null || device.VendorID != VendorID)
            {
                return false;
            }

            switch (device.ProductID)
            {
                case 0x0C10:
                case LightingNodeCoreProductID:
                case Obsidian1000DProductID:
                case Obsidian500DProductID:
                case SpecOmegaProductID:
                case Crystal280XProductID:
                case Crystal680XProductID:
                case Crystal570XProductID:
                    return true;
                default:
                    return false;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates sensors and controls from the channel-presence snapshot read during initialization.
        /// </summary>
        internal void InitializeSensorModel()
        {
            // Register temperature sensors only for probes that the Commander reported as connected.
            for (int i = 1; i <= SensorCount; ++i)
            {
                if (_presentTemperatures[i - 1])
                {
                    AddSensor(
                        HardwareSensorID.Temperature(i),
                        new LocalizedSensorName(SensorNameKey.TemperatureNumber, i),
                        SensorType.Temperature,
                        HardwareUnits.Celsius);
                }
            }

            // Create the sensor and control model for every physically present fan channel.
            for (int i = 1; i <= FanCount; ++i)
            {
                if (!_presentFans[i - 1])
                {
                    continue;
                }

                var fanSensor = AddSensor(
                    HardwareSensorID.FanChannel(i),
                    new LocalizedSensorName(SensorNameKey.FanNumber, i),
                    SensorType.Fan,
                    HardwareUnits.RevolutionsPerMinute);

                _fanControls[i - 1] = AddReadOnlyFanControl(
                    HardwareControlID.Fan(i),
                    new LocalizedSensorName(SensorNameKey.FanControlNumber, i),
                    fanSensor.ID,
                    ControlType.Fan);
            }

            AddSensor(HardwareSensorID.Voltage("12V"), SensorNameKey.PositiveVoltage12     , SensorType.Voltage, HardwareUnits.Volts);
            AddSensor(HardwareSensorID.Voltage("5V" ), SensorNameKey.PositiveVoltage5      , SensorType.Voltage, HardwareUnits.Volts);
            AddSensor(HardwareSensorID.Voltage("3V3"), SensorNameKey.PositiveVoltage3Point3, SensorType.Voltage, HardwareUnits.Volts);
        }

        /// <summary>
        /// Initializes the Commander Pro sensor model from explicit channel-presence snapshots.
        /// </summary>
        /// <param name="presentTemperatures">The connected temperature channels.</param>
        /// <param name="presentFans">The connected fan channels.</param>
        internal void InitializeSensorModel(bool[] presentTemperatures, bool[] presentFans)
        {
            if (presentTemperatures == null || presentTemperatures.Length != SensorCount)
            {
                throw new ArgumentException("Exactly four temperature-channel flags are required.", nameof(presentTemperatures));
            }

            if (presentFans == null || presentFans.Length != FanCount)
            {
                throw new ArgumentException("Exactly six fan-channel flags are required.", nameof(presentFans));
            }

            Array.Copy(presentTemperatures, _presentTemperatures, SensorCount);
            Array.Copy(presentFans        , _presentFans        , FanCount   );

            InitializeSensorModel();
        }

        /// <summary>
        /// Applies one temperature response to the registered sensor model.
        /// </summary>
        /// <param name="index">The zero-based channel index.</param>
        /// <param name="data">The command response, or <see langword="null"/> for a failed read.</param>
        internal void UpdateTemperature(int index, byte[] data)
        {
            SetSensorValue(
                HardwareSensorID.Temperature(index + 1),
                data == null ? null : (double?)(ReadUInt16BigEndian(data, 2) / 100.0));
        }

        /// <summary>
        /// Applies one fan response to the registered sensor and control model.
        /// </summary>
        /// <param name="index">The zero-based channel index.</param>
        /// <param name="data">The command response, or <see langword="null"/> for a failed read.</param>
        internal void UpdateFan(int index, byte[] data)
        {
            double? value = null;

            if (data != null)
            {
                var rpm = ReadUInt16BigEndian(data, 2);

                value = rpm == ushort.MaxValue ? (double?)null : rpm;
            }

            SetSensorValue(HardwareSensorID.FanChannel(index + 1), value);

            if (_fanControls[index] != null)
            {
                _fanControls[index].CurrentMode = FanControlMode.Unknown;
            }
        }

        /// <summary>
        /// Applies one voltage response to the registered sensor model.
        /// </summary>
        /// <param name="index">The zero-based voltage-rail index.</param>
        /// <param name="data">The command response, or <see langword="null"/> for a failed read.</param>
        internal void UpdateVoltage(int index, byte[] data)
        {
            SetSensorValue(
                GetVoltageID(index),
                data == null ? null : (double?)(ReadUInt16BigEndian(data, 2) / 1000.0));
        }

        /// <summary>
        /// Retrieves voltage ID.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested voltage ID.</returns>
        internal static string GetVoltageID(int index)
        {
            switch (index)
            {
                case 0:
                    return HardwareSensorID.VoltagePrefix + "12V";
                case 1:
                    return HardwareSensorID.VoltagePrefix + "5V";
                default:
                    return HardwareSensorID.VoltagePrefix + "3V3";
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves model name.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested model name.</returns>
        private static string GetModelName(HIDDevice device)
        {
            // Interpret the Commander product code and firmware hints, retaining a generic name for unrecognized variants.
            if (device == null)
            {
                return "Commander Pro";
            }

            switch (device.ProductID)
            {
                case LightingNodeCoreProductID:
                    return "Lighting Node Core";
                case Obsidian1000DProductID:
                    return "Obsidian 1000D";
                case Obsidian500DProductID:
                    return "Obsidian 500D";
                case SpecOmegaProductID:
                    return "Spec Omega";
                case Crystal280XProductID:
                    return "Crystal 280X";
                case Crystal680XProductID:
                    return "Crystal 680X";
                case Crystal570XProductID:
                    return "Crystal 570X";
                default:
                    return "Commander Pro";
            }
        }

        /// <summary>
        /// Attempts to read presence.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadPresence(byte command, int count, bool[] target)
        {
            if (!TrySendCommand(command, 0, out var data))
            {
                return false;
            }

            for (int i = 0; i < count; ++i)
            {
                target[i] = data.Length > i + 2 && data[i + 2] != 0;
            }

            return true;
        }

        /// <summary>
        /// Attempts to send command.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySendCommand(byte command, byte channel, out byte[] response)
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
                    // Commander Pro places the command and channel directly after the HID report ID.
                    var request = new byte[CommandReportLength];

                    request[1] = command;
                    request[2] = channel;

                    stream.Write(request, 0, request.Length);

                    var data = new byte[ResponseReportLength];

                    var bytesRead = stream.Read(data, 0, data.Length);

                    if (bytesRead < ResponseReportLength || data[1] != 0)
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
        }

        #endregion
    }
}
