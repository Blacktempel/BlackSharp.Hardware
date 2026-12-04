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
    /// Provides the Corsair commander core device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CorsairCommanderCoreDevice : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CorsairCommanderCoreDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public CorsairCommanderCoreDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "Corsair", GetModelName(device), CoolerProtocol.CorsairCommanderCore)
        {
            ProductID      = device.ProductID;
            Name           = "Corsair " + Model;
            HasPumpChannel = device.ProductID == CommanderCoreProductID || device.ProductID == CommanderCoreSlimProductID;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies Corsair USB devices.
        /// </summary>
        private const int VendorID = 0x1B1C;

        /// <summary>
        /// Identifies the Commander Core.
        /// </summary>
        private const int CommanderCoreProductID = 0x0C1C;

        /// <summary>
        /// Identifies the Commander Core XT.
        /// </summary>
        private const int CommanderCoreXTProductID = 0x0C2A;

        /// <summary>
        /// Identifies the Commander Core Slim.
        /// </summary>
        private const int CommanderCoreSlimProductID = 0x0C32;

        /// <summary>
        /// Defines the expected size of maximum transfer length.
        /// </summary>
        private const int MaximumTransferLength   = 1024;

        /// <summary>
        /// Defines the fixed fan block command value used by this component.
        /// </summary>
        private const int FanBlockCommand         = 23;

        /// <summary>
        /// Defines the fixed mode block command value used by this component.
        /// </summary>
        private const int ModeBlockCommand        = 26;

        /// <summary>
        /// Defines the fixed temperature block command value used by this component.
        /// </summary>
        private const int TemperatureBlockCommand = 33;

        /// <summary>
        /// Defines the fixed fan block type value used by this component.
        /// </summary>
        private const int FanBlockType            = 6;

        /// <summary>
        /// Defines the fixed mode block type value used by this component.
        /// </summary>
        private const int ModeBlockType           = 9;

        /// <summary>
        /// Defines the fixed temperature block type value used by this component.
        /// </summary>
        private const int TemperatureBlockType    = 16;

        /// <summary>
        /// Defines the expected size of maximum fan count.
        /// </summary>
        private const int MaximumFanCount         = 7;

        /// <summary>
        /// Stores the known fan controls entries used by this component.
        /// </summary>
        private readonly CoolerFanControlChannel[] _fanControls = new CoolerFanControlChannel[MaximumFanCount];

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether this instance has pump channel.
        /// </summary>
        public bool HasPumpChannel { get; }

        /// <summary>
        /// Gets the product identifier.
        /// </summary>
        public int ProductID { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            // Read the complete device blocks first; they determine channel topology as well as initial values.
            if (!TryReadBlocks(out var modes, out var fans, out var temperatures))
            {
                return false;
            }

            InitializeSensorModel(modes, fans, temperatures);

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (!TryReadBlocks(out var modes, out var fans, out var temperatures))
            {
                ClearSensorValues();

                return false;
            }

            Update(modes, fans, temperatures);

            return true;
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
                case CommanderCoreProductID:
                case CommanderCoreXTProductID:
                case CommanderCoreSlimProductID:
                {
                    // Composite Commander devices expose multiple interfaces; only interface zero carries the
                    // cooling protocol used here.
                    return !device.InterfaceNumber.HasValue
                        || device.InterfaceNumber.Value == 0;
                }
                default:
                    return false;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates the channel topology and applies the initialization blocks after transport validation.
        /// </summary>
        internal void InitializeSensorModel(byte[] modes, byte[] fans, byte[] temperatures)
        {
            // Pump-capable models reserve the first temperature input for coolant and shift probe numbering.
            var firstTemperatureName = HasPumpChannel
                ? new LocalizedSensorName(SensorNameKey.CoolantTemperature)
                : new LocalizedSensorName(SensorNameKey.TemperatureNumber, 1);

            var secondTemperatureName = new LocalizedSensorName(SensorNameKey.TemperatureNumber, HasPumpChannel ? 1 : 2);

            AddSensor(HardwareSensorID.TemperaturePrefix + "1", firstTemperatureName , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor(HardwareSensorID.TemperaturePrefix + "2", secondTemperatureName, SensorType.Temperature, HardwareUnits.Celsius);

            var fanCount = GetFanCount();

            for (int i = 0; i < fanCount; ++i)
            {
                var name      = GetFanName(i);
                var fanSensor = AddSensor(HardwareSensorID.FanPrefix + (i + 1), name, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                _fanControls[i] = AddReadOnlyFanControl(
                    HardwareControlID.ControlPrefix + (i + 1),
                    new LocalizedSensorName(SensorNameKey.ControlName, name),
                    fanSensor.ID,
                    i == 0 && HasPumpChannel ? ControlType.Pump : ControlType.Fan);
            }

            Update(modes, fans, temperatures);
        }

        /// <summary>
        /// Determines whether block valid.
        /// </summary>
        /// <param name="block">The block used by the operation.</param>
        /// <param name="expectedType">The expected type used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsBlockValid(byte[] block, byte expectedType)
        {
            return block != null
                && block.Length > 5
                && block[4] == expectedType
                && block[5] == 0;
        }

        /// <summary>
        /// Applies the three validated Commander Core status blocks to the registered sensor model.
        /// </summary>
        /// <param name="modes">The modes used by the operation.</param>
        /// <param name="fans">The fans used by the operation.</param>
        /// <param name="temperatures">The temperatures used by the operation.</param>
        internal void Update(byte[] modes, byte[] fans, byte[] temperatures)
        {
            // Read all status pages for one cycle before updating sensors so channels from different reports remain temporally consistent.
            var temperatureBlockValid = IsBlockValid(temperatures, TemperatureBlockType);

            SetSensorValue(
                HardwareSensorID.TemperaturePrefix + "1",
                temperatureBlockValid && temperatures[7] == 0
                    ? ReadUInt16LittleEndian(temperatures, 8) / 100.0
                    : (double?)null);

            SetSensorValue(
                HardwareSensorID.TemperaturePrefix + "2",
                temperatureBlockValid && temperatures[10] == 0
                    ? ReadUInt16LittleEndian(temperatures, 11) / 100.0
                    : (double?)null);

            var fanBlockValid  = IsBlockValid(fans , FanBlockType );
            var modeBlockValid = IsBlockValid(modes, ModeBlockType);
            var fanCount       = GetFanCount();

            // Decode fan speeds only for channels whose paired fan and mode blocks are valid.
            for (int i = 0; i < fanCount; ++i)
            {
                double? value = null;

                if (fanBlockValid
                 && modeBlockValid
                 && modes.Length > 7 + i
                 && modes[7 + i] == 7)
                {
                    value = ReadUInt16LittleEndian(fans, 7 + i * 2);
                }

                SetSensorValue(HardwareSensorID.FanPrefix + (i + 1), value);

                if (_fanControls[i] != null)
                {
                    _fanControls[i].CurrentMode = FanControlMode.Unknown;
                }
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
            if (device == null)
            {
                return "Commander Core";
            }

            switch (device.ProductID)
            {
                case CommanderCoreXTProductID:
                    return "Commander Core XT";
                case CommanderCoreSlimProductID:
                    return "Commander Core Slim";
                default:
                    return "Commander Core";
            }
        }

        /// <summary>
        /// Retrieves fan name.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested fan name.</returns>
        private LocalizedSensorName GetFanName(int index)
        {
            if (!HasPumpChannel)
            {
                return new LocalizedSensorName(SensorNameKey.FanSpaceNumber, index + 1);
            }

            return index == 0
                 ? new LocalizedSensorName(SensorNameKey.Pump)
                 : new LocalizedSensorName(SensorNameKey.FanSpaceNumber, index);
        }

        /// <summary>
        /// Retrieves fan count.
        /// </summary>
        /// <returns>The requested fan count.</returns>
        private int GetFanCount()
        {
            return HasPumpChannel ? 7 : 6;
        }

        /// <summary>
        /// Attempts to read blocks.
        /// </summary>
        /// <param name="modes">When this method returns, contains the modes result.</param>
        /// <param name="fans">When this method returns, contains the fans result.</param>
        /// <param name="temperatures">When this method returns, contains the temperatures result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadBlocks(out byte[] modes, out byte[] fans, out byte[] temperatures)
        {
            modes        = null;
            fans         = null;
            temperatures = null;

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                // Put the device into software-control mode before requesting the three independently typed blocks.
                if (!TrySendCpx(stream, 1, 3, 0, 2, out _))
                {
                    return false;
                }

                return TryReadBlock(stream, ModeBlockCommand       , ModeBlockType       , out modes       )
                    && TryReadBlock(stream, FanBlockCommand        , FanBlockType        , out fans        )
                    && TryReadBlock(stream, TemperatureBlockCommand, TemperatureBlockType, out temperatures);
            }
        }

        /// <summary>
        /// Attempts to read block.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="expectedType">The expected type used by the operation.</param>
        /// <param name="block">When this method returns, contains the block result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadBlock(Stream stream, byte command, byte expectedType, out byte[] block)
        {
            block = null;

            if (!TrySendCpx(stream, 13, 1, command, 0, out _))
            {
                return false;
            }

            if (!TrySendCpx(stream, 8, 1, 0, 0, out block)
             || !IsBlockValid(block, expectedType))
            {
                return false;
            }

            TrySendCpx(stream, 5, 1, 1, 0, out _);

            return true;
        }

        /// <summary>
        /// Attempts to send cpx.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="group">The processor group containing the target processor.</param>
        /// <param name="subcommand">The subcommand used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySendCpx(Stream stream, byte command, byte group, byte subcommand, byte flags, out byte[] response)
        {
            response = null;

            try
            {
                // CPX uses a fixed five-byte command header inside the HID output report.
                var outputLength = Math.Max(OutputReportLength, 6);
                var request      = new byte[outputLength];

                request[1] = 0x08;
                request[2] = command;
                request[3] = group;
                request[4] = subcommand;
                request[5] = flags;

                stream.Write(request, 0, request.Length);

                int inputLength = InputReportLength > 0
                    ? Math.Min(InputReportLength, MaximumTransferLength)
                    : MaximumTransferLength;

                var data = new byte[inputLength];

                var bytesRead = stream.Read(data, 0, data.Length);

                if (bytesRead < 6
                 || data[1] != 0
                 || data[2] != command)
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

        #endregion
    }
}
