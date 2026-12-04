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
using BlackSharp.IO.Ports;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Cooler.Protocols.Asetek
{
    /// <summary>
    /// Provides the asetek hydro device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AsetekHydroDevice : CoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsetekHydroDevice"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="definition">The definition used by the operation.</param>
        /// <param name="device">The enumerated USB endpoint.</param>
        /// <param name="serialNumber">The serial number reported by the device, when available.</param>
        /// <param name="transportFactory">An optional source of alternative USB transports.</param>
        private AsetekHydroDevice(
            CoolerHardwareProviderOptions options,
            AsetekHydroDefinition definition,
            USBDeviceInfo device,
            string serialNumber,
            IAsetekHydroTransportFactory transportFactory)
            : base(
                HardwareIDUtilities.CreatePathID(HardwareIDSegments.Cooler, CoolerProtocol.AsetekHydro.ToString(), device.DevicePath),
                definition.Manufacturer + " " + definition.Model,
                definition.Manufacturer,
                definition.Model,
                serialNumber,
                CoolerProtocol.AsetekHydro)
        {
            _options          = options          ?? throw new ArgumentNullException(nameof(options));
            _definition       = definition       ?? throw new ArgumentNullException(nameof(definition));
            _device           = device;
            _transportFactory = transportFactory;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies Asetek USB devices.
        /// </summary>
        private const int AsetekVendorID = 0x2433;

        /// <summary>
        /// Identifies Corsair USB devices using the Asetek protocol.
        /// </summary>
        private const int CorsairVendorID = 0x1B1C;

        /// <summary>
        /// Defines the fixed pro temperature command value used by this component.
        /// </summary>
        private const byte ProTemperatureCommand = 0xA9;

        /// <summary>
        /// Defines the fixed pro pump command value used by this component.
        /// </summary>
        private const byte ProPumpCommand        = 0x31;

        /// <summary>
        /// Defines the fixed pro fan command value used by this component.
        /// </summary>
        private const byte ProFanCommand         = 0x41;

        /// <summary>
        /// Defines the expected size of pro response length.
        /// </summary>
        private const int  ProResponseLength     = 32;

        /// <summary>
        /// Defines the bytes required to decode all legacy telemetry fields.
        /// </summary>
        private const int  LegacyMinimumResponseLength = 15;

        /// <summary>
        /// Defines the expected size of status length.
        /// </summary>
        private const int  StatusLength          = 65;

        /// <summary>
        /// Stores the known definitions entries used by this component.
        /// </summary>
        private static readonly AsetekHydroDefinition[] Definitions =
        {
            new AsetekHydroDefinition(AsetekVendorID , 0xB111, AsetekHydroKind.Generation5  , "Asetek" , "Asetek-5"              , 0, 0x10),
            new AsetekHydroDefinition(AsetekVendorID , 0xB200, AsetekHydroKind.Generation6  , "NZXT"   , "Kraken X31/X41/X51/X61", 0, 0x12),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C02, AsetekHydroKind.Generation6  , "Corsair", "H80i GT"               , 0, 0x12),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C03, AsetekHydroKind.Generation6  , "Corsair", "H100i GTX"             , 0, 0x12),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C07, AsetekHydroKind.Generation6  , "Corsair", "H110i GTX"             , 0, 0x12),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C08, AsetekHydroKind.Generation6V2, "Corsair", "H80i v2"               , 0, 0x20),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C09, AsetekHydroKind.Generation6V2, "Corsair", "H100i v2"              , 0, 0x20),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C0A, AsetekHydroKind.Generation6V2, "Corsair", "H115i"                 , 0, 0x20),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C12, AsetekHydroKind.Pro          , "Corsair", "H150i Pro"             , 3, 0   ),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C13, AsetekHydroKind.Pro          , "Corsair", "H115i Pro"             , 2, 0   ),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C15, AsetekHydroKind.Pro          , "Corsair", "H100i Pro"             , 2, 0   ),
            new AsetekHydroDefinition(CorsairVendorID, 0x0C16, AsetekHydroKind.Pro          , "Corsair", "H80i Pro"              , 2, 0   ),
        };

        /// <summary>
        /// Stores the definition state associated with this instance.
        /// </summary>
        private readonly AsetekHydroDefinition     _definition;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly CoolerHardwareProviderOptions _options;

        /// <summary>
        /// Identifies the USB endpoint opened for each Asetek transaction.
        /// </summary>
        private readonly USBDeviceInfo _device;

        /// <summary>
        /// Supplies an alternative transport when the caller does not use the platform USB backend.
        /// </summary>
        private readonly IAsetekHydroTransportFactory _transportFactory;

        /// <summary>
        /// Stores the known fan controls entries used by this component.
        /// </summary>
        private readonly CoolerFanControlChannel[] _fanControls = new CoolerFanControlChannel[3];

        /// <summary>
        /// Stores the legacy fan control state associated with this instance.
        /// </summary>
        private CoolerFanControlChannel            _legacyFanControl;

        /// <summary>
        /// Stores the pump control state associated with this instance.
        /// </summary>
        private CoolerFanControlChannel            _pumpControl;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            AddSensor(HardwareSensorID.TemperaturePrefix + "Liquid", SensorNameKey.LiquidTemperature, SensorType.Temperature, HardwareUnits.Celsius);

            if (_definition.Kind == AsetekHydroKind.Pro)
            {
                var pumpSensor = AddSensor(HardwareSensorID.FanPrefix + "Pump", SensorNameKey.Pump, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                _pumpControl = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + "Pump", SensorNameKey.PumpControl, pumpSensor.ID, ControlType.Pump);

                for (int i = 0; i < _definition.FanCount; ++i)
                {
                    var name = new LocalizedSensorName(SensorNameKey.FanNumber, i + 1);

                    var fanSensor = AddSensor(HardwareSensorID.FanPrefix + (i + 1), name, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                    _fanControls[i] = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + "Fan" + (i + 1), new LocalizedSensorName(SensorNameKey.ControlName, name), fanSensor.ID, ControlType.Fan);
                }
            }
            else
            {
                var fanSensor  = AddSensor(HardwareSensorID.FanPrefix + "Fan" , SensorNameKey.Fan , SensorType.Fan, HardwareUnits.RevolutionsPerMinute);
                var pumpSensor = AddSensor(HardwareSensorID.FanPrefix + "Pump", SensorNameKey.Pump, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                _legacyFanControl = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + "Fan" , SensorNameKey.FanControl , fanSensor.ID , ControlType.Fan );
                _pumpControl      = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + "Pump", SensorNameKey.PumpControl, pumpSensor.ID, ControlType.Pump);
            }

            return Refresh();
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (_definition.Kind == AsetekHydroKind.Pro)
            {
                return RefreshProDevice();
            }

            if (!TryReadStatus(out var data))
            {
                ClearSensorValues();

                return false;
            }

            UpdateLegacyStatus(DecodeLegacyStatus(data));

            return true;
        }

        /// <summary>
        /// Attempts to create.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="hydroDevice">When this method returns, contains the hydro device result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryCreate(
            HIDDevice device,
            CoolerHardwareProviderOptions options,
            out AsetekHydroDevice hydroDevice)
        {
            hydroDevice = null;

            if (device == null || !PlatformOperatingSystem.IsWindows())
            {
                return false;
            }

            foreach (var definition in Definitions)
            {
                if (device.VendorID  != definition.VendorID
                 || device.ProductID != definition.ProductID)
                {
                    continue;
                }

                var metadata = HIDDeviceMetadata.Create(
                    device,
                    definition.Manufacturer,
                    definition.Model,
                    "Cooler");

                hydroDevice = new AsetekHydroDevice(
                    options,
                    definition,
                    new USBDeviceInfo(metadata.DevicePath, device.VendorID, device.ProductID),
                    metadata.SerialNumber,
                    null);

                return true;
            }

            return false;
        }

        /// <summary>
        /// Attempts to create an Asetek cooler backed by the Linux libusb transport.
        /// </summary>
        /// <param name="device">The enumerated USB device.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="hydroDevice">When this method returns, contains the hydro device result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryCreate(
            USBDeviceInfo device,
            CoolerHardwareProviderOptions options,
            out AsetekHydroDevice hydroDevice)
        {
            hydroDevice = null;

            if (device == null || !PlatformOperatingSystem.IsLinux())
            {
                return false;
            }

            hydroDevice = Create(options, device, null);

            return hydroDevice != null;
        }

        /// <summary>
        /// Determines whether the USB identity belongs to a supported Asetek cooler.
        /// </summary>
        /// <param name="vendorID">The USB vendor identifier.</param>
        /// <param name="productID">The USB product identifier.</param>
        /// <returns><see langword="true"/> when the identity is supported; otherwise, <see langword="false"/>.</returns>
        internal static bool IsSupported(int vendorID, int productID)
        {
            return Definitions.Any(definition =>
                definition.VendorID  == vendorID
             && definition.ProductID == productID);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates an Asetek device with a caller-provided transport factory.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="device">The enumerated USB endpoint.</param>
        /// <param name="serialNumber">The optional device serial number.</param>
        /// <param name="transportFactory">An optional source of alternative USB transports.</param>
        /// <returns>The created device, or <see langword="null"/> when the USB identity is unsupported.</returns>
        internal static AsetekHydroDevice Create(
            CoolerHardwareProviderOptions options,
            USBDeviceInfo device,
            string serialNumber,
            IAsetekHydroTransportFactory transportFactory = null)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            var definition = Definitions.FirstOrDefault(candidate =>
                candidate.VendorID  == device.VendorID
             && candidate.ProductID == device.ProductID);

            return definition == null
                 ? null
                 : new AsetekHydroDevice(
                     options,
                     definition,
                     device,
                     serialNumber,
                     transportFactory);
        }

        /// <summary>
        /// Processes decode legacy status for the asetek hydro device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>The value produced by decode legacy status.</returns>
        internal static AsetekHydroStatus DecodeLegacyStatus(byte[] data)
        {
            // Legacy reports use fixed offsets, big-endian tachometers, and a split decimal liquid
            // temperature; validate the complete frame before decoding any field.
            if (data == null || data.Length < LegacyMinimumResponseLength)
            {
                return null;
            }

            var status = new AsetekHydroStatus();

            if (data[10] < 0x80)
            {
                status.LiquidTemperatureCelsius = data[10] + data[14] / 10.0;
            }

            var fan = ReadUInt16BigEndian(data, 0);

            if (fan != ushort.MaxValue)
            {
                status.FanRpm = fan;
            }

            var pump = ReadUInt16BigEndian(data, 8);

            if (pump != ushort.MaxValue)
            {
                status.PumpRpm = pump;
            }

            return status;
        }

        /// <summary>
        /// Processes decode pro value for the asetek hydro device component.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <returns>The value produced by decode pro value.</returns>
        internal static double? DecodeProValue(byte command, byte[] response)
        {
            if (response == null || response.Length < 6)
            {
                return null;
            }

            // Pro responses reuse the packet layout differently for temperature, pump and fan commands.
            switch (command)
            {
                case ProTemperatureCommand:
                    return response[3] + response[4] / 10.0;
                case ProPumpCommand:
                    // 0x8F is the controller's unavailable-value marker rather than a zero-speed sample.
                    return response[0] == 0x8F ? (double?)null : response.ToUInt16BigEndian(3);
                case ProFanCommand:
                    return response[0] == 0x8F ? (double?)null : response.ToUInt16BigEndian(4);
                default:
                    return null;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Opens the endpoints required by the detected Asetek protocol generation.
        /// </summary>
        /// <returns>The transport for one transaction, or <see langword="null"/> if it cannot be opened.</returns>
        private IAsetekHydroTransport OpenTransport()
        {
            var usesProProtocol = _definition.Kind == AsetekHydroKind.Pro;

            return _transportFactory == null
                 ? AsetekHydroTransport.Open(_device, usesProProtocol, _options.IOTimeoutMilliseconds)
                 : _transportFactory   .Open(_device, usesProProtocol, _options.IOTimeoutMilliseconds);
        }

        /// <summary>
        /// Refreshes pro device.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool RefreshProDevice()
        {
            // Decode the Pro protocol status frame as a unit, then publish pump, fan, and coolant readings together.
            bool anyValue = false;

            var liquidTemperature = TryReadProValue(ProTemperatureCommand, 0, out var value)
                ? value
                : (double?)null;

            anyValue |= liquidTemperature.HasValue;

            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Liquid", liquidTemperature);

            var pumpRpm = TryReadProValue(ProPumpCommand, 0, out value)
                ? value
                : (double?)null;

            anyValue |= pumpRpm.HasValue;

            SetSensorValue(HardwareSensorID.FanPrefix + "Pump", pumpRpm);

            _pumpControl.CurrentMode = FanControlMode.Unknown;

            // Read every configured fan channel and update its telemetry and control state together.
            for (int i = 0; i < _definition.FanCount; ++i)
            {
                var fanRpm = TryReadProValue(ProFanCommand, (byte)i, out value)
                    ? value
                    : (double?)null;

                anyValue |= fanRpm.HasValue;

                SetSensorValue(HardwareSensorID.FanPrefix + (i + 1), fanRpm);

                _fanControls[i].CurrentMode = FanControlMode.Unknown;
            }

            if (!anyValue)
            {
                ClearSensorValues();

                return false;
            }

            return true;
        }

        /// <summary>
        /// Attempts to read status.
        /// </summary>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadStatus(out byte[] data)
        {
            // Older controllers may omit this status command; only a complete report is accepted.
            data = null;

            using (var transport = OpenTransport())
            {
                if (transport == null)
                {
                    return false;
                }

                byte[] command = { _definition.StatusCommand };

                if (!transport.TryExchange(
                    command,
                    StatusLength,
                    _options.IOTimeoutMilliseconds,
                    out var response)
                 || response == null
                 || response.Length < LegacyMinimumResponseLength)
                {
                    return false;
                }

                data = response;

                return true;
            }
        }

        /// <summary>
        /// Attempts to read pro value.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadProValue(byte command, byte channel, out double value)
        {
            // Pro values are valid only when the response echoes the requested command and channel.
            value = 0;

            using (var transport = OpenTransport())
            {
                if (transport == null)
                {
                    return false;
                }

                var request = command == ProFanCommand
                    ? new[] { command, channel }
                    : new[] { command };

                if (!transport.TryExchange(
                    request,
                    ProResponseLength,
                    _options.IOTimeoutMilliseconds,
                    out var response))
                {
                    return false;
                }

                var decoded = DecodeProValue(command, response);

                if (!decoded.HasValue)
                {
                    return false;
                }

                value = decoded.Value;

                return true;
            }
        }

        /// <summary>
        /// Updates legacy status.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        private void UpdateLegacyStatus(AsetekHydroStatus status)
        {
            if (status == null)
            {
                ClearSensorValues();

                return;
            }

            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Liquid", status.LiquidTemperatureCelsius);
            SetSensorValue(HardwareSensorID.FanPrefix         + "Fan"   , status.FanRpm                  );
            SetSensorValue(HardwareSensorID.FanPrefix         + "Pump"  , status.PumpRpm                 );

            _legacyFanControl.CurrentMode = FanControlMode.Unknown;
            _pumpControl.CurrentMode      = FanControlMode.Unknown;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defines the supported asetek hydro kind values.
        /// </summary>
        enum AsetekHydroKind
        {
            /// <summary>
            /// Identifies the generation 5 asetek hydro kind option.
            /// </summary>
            Generation5,

            /// <summary>
            /// Identifies the generation 6 asetek hydro kind option.
            /// </summary>
            Generation6,

            /// <summary>
            /// Identifies the generation 6 V 2 asetek hydro kind option.
            /// </summary>
            Generation6V2,

            /// <summary>
            /// Identifies the pro asetek hydro kind option.
            /// </summary>
            Pro,
        }

        /// <summary>
        /// Provides the asetek hydro definition implementation used by the hardware monitoring system.
        /// </summary>
        sealed class AsetekHydroDefinition
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AsetekHydroDefinition"/> class.
            /// </summary>
            /// <param name="vendorID">The vendor identifier.</param>
            /// <param name="productID">The product identifier.</param>
            /// <param name="kind">The kind used by the operation.</param>
            /// <param name="manufacturer">The manufacturer used by the operation.</param>
            /// <param name="model">The model used by the operation.</param>
            /// <param name="fanCount">The fan count used by the operation.</param>
            /// <param name="statusCommand">The status command used by the operation.</param>
            public AsetekHydroDefinition(
                int vendorID,
                int productID,
                AsetekHydroKind kind,
                string manufacturer,
                string model,
                int fanCount,
                byte statusCommand)
            {
                VendorID      = vendorID;
                ProductID     = productID;
                Kind          = kind;
                Manufacturer  = manufacturer;
                Model         = model;
                FanCount      = fanCount;
                StatusCommand = statusCommand;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the vendor identifier.
            /// </summary>
            public int VendorID { get; }

            /// <summary>
            /// Gets the product identifier.
            /// </summary>
            public int ProductID { get; }

            /// <summary>
            /// Gets the kind.
            /// </summary>
            public AsetekHydroKind Kind { get; }

            /// <summary>
            /// Gets the manufacturer.
            /// </summary>
            public string Manufacturer { get; }

            /// <summary>
            /// Gets the model.
            /// </summary>
            public string Model { get; }

            /// <summary>
            /// Gets the fan count.
            /// </summary>
            public int FanCount { get; }

            /// <summary>
            /// Gets the status command.
            /// </summary>
            public byte StatusCommand { get; }

            #endregion
        }

        #endregion
    }
}
