// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PowerMonitor.Devices;
using BlackSharp.Hardware.PowerMonitor.Enums;
using BlackSharp.Hardware.PowerMonitor.Interop;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.Ports.Models;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly
{
    /// <summary>
    /// Provides common identity, transport, and telemetry handling for Thermal Grizzly WireView devices.
    /// </summary>
    internal abstract class ThermalGrizzlyWireViewDeviceBase : SerialPowerMonitorDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes the shared state and sensor model for a Thermal Grizzly WireView device.
        /// </summary>
        /// <param name="deviceInfo">The serial device information.</param>
        /// <param name="options">The provider options.</param>
        /// <param name="model">The model name exposed by the device.</param>
        /// <param name="product">The expected WireView product identifier.</param>
        /// <param name="protocol">The protocol used by the product variant.</param>
        /// <param name="portFactory">The serial port source, or null to open system ports.</param>
        protected ThermalGrizzlyWireViewDeviceBase(
            SerialDeviceInfo deviceInfo,
            PowerMonitorHardwareProviderOptions options,
            string model,
            WireViewProduct product,
            PowerMonitorProtocol protocol,
            IPowerMonitorSerialPortFactory portFactory = null)
            : base(deviceInfo, options, ManufacturerName, model, protocol, portFactory)
        {
            _modelName = model;
            _product   = product;

            AddSensor("InputTemperature"     , SensorNameKey.TemperatureIn        , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("OutputTemperature"    , SensorNameKey.TemperatureOut       , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("InternalSupplyVoltage", SensorNameKey.InternalSupplyVoltage, SensorType.Voltage    , HardwareUnits.Volts  );

            // Create the voltage, current, and power channels reported for each connector pin.
            for (int pin = 1; pin <= PowerReadingCount; ++pin)
            {
                AddSensor("Pin" + pin + "Voltage", new LocalizedSensorName(SensorNameKey.PinVoltageNumber, pin), SensorType.Voltage, HardwareUnits.Volts  );
                AddSensor("Pin" + pin + "Current", new LocalizedSensorName(SensorNameKey.PinCurrentNumber, pin), SensorType.Current, HardwareUnits.Amperes);
                AddSensor("Pin" + pin + "Power"  , new LocalizedSensorName(SensorNameKey.PinPowerNumber  , pin), SensorType.Power  , HardwareUnits.Watts  );
            }

            AddSensor("TotalCurrent"        , SensorNameKey.TotalCurrent        , SensorType.Current, HardwareUnits.Amperes);
            AddSensor("TotalPower"          , SensorNameKey.TotalPower          , SensorType.Power  , HardwareUnits.Watts  );
            AddSensor("AveragePinVoltage"   , SensorNameKey.AveragePinVoltage   , SensorType.Voltage, HardwareUnits.Volts  );
            AddSensor("PowerCapability"     , SensorNameKey.PowerCapability     , SensorType.Power  , HardwareUnits.Watts  );
            AddSensor("ConfigurationVersion", SensorNameKey.ConfigurationVersion, SensorType.Level  , HardwareUnits.None   );

            // Expose every protection condition as both its current state and its persistent fault-log state.
            var booleanUnit = HardwareTextTranslation.GetText(HardwareTextKey.BooleanUnit);

            for (int bit = 0; bit < s_statusNames.Length; ++bit)
            {
                AddSensor("Status" + bit, new LocalizedSensorName(SensorNameKey.FaultsStatusName, s_statusNames[bit]), SensorType.Level, booleanUnit);
                AddSensor("Fault"  + bit, new LocalizedSensorName(SensorNameKey.FaultsLogName   , s_statusNames[bit]), SensorType.Level, booleanUnit);
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// The maximum number of configuration bytes carried by one write frame.
        /// </summary>
        protected const int MaximumConfigurationPayloadPerFrame = 62;

        /// <summary>
        /// The number of per-pin power readings contained in a telemetry frame.
        /// </summary>
        protected const int PowerReadingCount                   = 6;

        /// <summary>
        /// The manufacturer name exposed by supported WireView devices.
        /// </summary>
        protected const string ManufacturerName                 = "Thermal Grizzly";

        /// <summary>
        /// Maps WireView status-bit positions to localized protection-condition names.
        /// </summary>
        private static readonly SensorNameKey[] s_statusNames =
        {
            SensorNameKey.TemperatureLimitExceededChip,
            SensorNameKey.TemperatureLimitExceededSensor,
            SensorNameKey.OvercurrentLimitExceededTotal,
            SensorNameKey.OvercurrentLimitExceededWire,
            SensorNameKey.PowerLimitExceeded,
            SensorNameKey.CurrentImbalance,
        };

        /// <summary>
        /// Synchronizes serial transactions and changes to the device state.
        /// </summary>
        protected readonly object SyncRoot = new();

        /// <summary>
        /// The model name assigned to the detected product variant.
        /// </summary>
        private readonly string          _modelName;

        /// <summary>
        /// The product identifier expected from the connected device.
        /// </summary>
        private readonly WireViewProduct _product;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            lock (SyncRoot)
            {
                if (!ThermalGrizzlyWireViewProbe.TryReadIdentity(
                        DeviceInfo.PortName,
                        Options.IOTimeoutMilliseconds,
                        PlatformOperatingSystem.IsWindows(),
                        out var vendorData,
                        PortFactory)
                 || vendorData.ProductID != _product)
                {
                    return false;
                }

                HardwareVersion = vendorData.VendorID.ToString("X2") + ((byte)vendorData.ProductID).ToString("X2");
                FirmwareVersion = vendorData.FirmwareVersion.ToString();

                if (!TryReadCommand(WireViewCommand.ReadConfiguration, 4, out var configurationHeader))
                {
                    return false;
                }

                // The version byte in the common header selects the packed configuration layout used by later writes.
                ConfigurationVersion = configurationHeader[2];

                // Older firmware can omit the unique identifier, so identity discovery remains optional.
                if (TryReadCommand(WireViewCommand.ReadUniqueID, 12, out var uniqueID))
                {
                    SerialNumber = StringUtilities.ToHexString(uniqueID);
                }

                Name  = _modelName;
                Model = _modelName;

                OnInitialized();

                return true;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Gets or sets the configuration layout version reported by the connected device.
        /// </summary>
        internal int ConfigurationVersion { get; set; }

        /// <summary>
        /// Converts a WireView power-capability code to its value in watts.
        /// </summary>
        /// <param name="capability">The encoded device capability.</param>
        /// <returns>The supported power in watts, or <see langword="null"/> for an unknown code.</returns>
        internal static double? DecodePowerCapability(WireViewPowerCapability capability)
        {
            // Map each protocol capability code to its wattage.
            switch (capability)
            {
                case WireViewPowerCapability.Watts600:
                    return 600;
                case WireViewPowerCapability.Watts450:
                    return 450;
                case WireViewPowerCapability.Watts300:
                    return 300;
                case WireViewPowerCapability.Watts150:
                    return 150;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Performs model-specific initialization after the shared device information has been read.
        /// </summary>
        /// <summary>
        /// Updates the sensors shared by all supported WireView product variants.
        /// </summary>
        /// <param name="powerReadings">The per-pin voltage, current, and power readings.</param>
        /// <param name="totalPower">The raw total power in milliwatts.</param>
        /// <param name="totalCurrent">The raw total current in milliamperes.</param>
        /// <param name="averageVoltage">The raw average pin voltage in millivolts.</param>
        /// <param name="powerCapability">The encoded power capability.</param>
        /// <param name="faultStatus">The bit mask containing active protection conditions.</param>
        /// <param name="faultLog">The bit mask containing logged protection conditions.</param>
        internal void SetCommonSensorValues(
            IReadOnlyList<WireViewPowerReading> powerReadings,
            uint totalPower,
            uint totalCurrent,
            ushort averageVoltage,
            WireViewPowerCapability powerCapability,
            ushort faultStatus,
            ushort faultLog)
        {
            if (powerReadings == null || powerReadings.Count != PowerReadingCount)
            {
                return;
            }

            // Convert each packed millivolt, milliampere, and milliwatt reading to the public hardware units.
            for (int pin = 0; pin < powerReadings.Count; ++pin)
            {
                var reading = powerReadings[pin];
                var number  = pin + 1;

                SetSensorValue("Pin" + number + "Voltage", reading.Voltage / 1000.0);
                SetSensorValue("Pin" + number + "Current", reading.Current / 1000.0);
                SetSensorValue("Pin" + number + "Power"  , reading.Power   / 1000.0);
            }

            SetSensorValue("TotalPower"          , totalPower     / 1000.0);
            SetSensorValue("TotalCurrent"        , totalCurrent   / 1000.0);
            SetSensorValue("AveragePinVoltage"   , averageVoltage / 1000.0);
            SetSensorValue("PowerCapability"     , DecodePowerCapability(powerCapability));
            SetSensorValue("ConfigurationVersion", ConfigurationVersion);

            // Project the active and logged fault masks onto their paired Boolean sensors.
            for (int bit = 0; bit < s_statusNames.Length; ++bit)
            {
                SetSensorValue("Status" + bit, (faultStatus & 1 << bit) != 0 ? 1 : 0);
                SetSensorValue("Fault"  + bit, (faultLog    & 1 << bit) != 0 ? 1 : 0);
            }
        }

        /// <summary>
        /// Sends a command and reads its fixed-length response from the serial device.
        /// </summary>
        /// <param name="command">The command to send.</param>
        /// <param name="responseLength">The expected response length in bytes.</param>
        /// <param name="response">Receives the response when the complete transaction succeeds.</param>
        /// <returns><see langword="true"/> when the complete response was read; otherwise, <see langword="false"/>.</returns>
        internal bool TryReadCommand(WireViewCommand command, int responseLength, out byte[] response)
        {
            response = null;

            using (var port = Open(ThermalGrizzlyWireViewProbe.BaudRate))
            {
                if (port == null)
                {
                    return false;
                }

                try
                {
                    // Read commands consist of a single opcode followed by a fixed-size binary response.
                    port.Write(new[] { (byte)command }, 0, 1);

                    return ReadExactly(port, responseLength, out response);
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// Writes a complete configuration to the device in protocol-sized frames.
        /// </summary>
        /// <param name="configuration">The packed configuration bytes to write.</param>
        /// <param name="expectedLength">The required length of the configuration layout.</param>
        /// <returns><see langword="true"/> when all configuration frames were written; otherwise, <see langword="false"/>.</returns>
        internal bool TryWriteConfiguration(byte[] configuration, int expectedLength)
        {
            if (configuration == null || configuration.Length != expectedLength)
            {
                return false;
            }

            using (var port = Open(ThermalGrizzlyWireViewProbe.BaudRate))
            {
                if (port == null)
                {
                    return false;
                }

                try
                {
                    var frame = new byte[MaximumConfigurationPayloadPerFrame + 2];

                    frame[0] = (byte)WireViewCommand.WriteConfiguration;

                    // Split the configuration into offset-addressed chunks that fit in the device's 64-byte frame.
                    for (int offset = 0; offset < configuration.Length; offset += MaximumConfigurationPayloadPerFrame)
                    {
                        int length = Math.Min(MaximumConfigurationPayloadPerFrame, configuration.Length - offset);

                        frame[1] = checked((byte)offset);

                        Buffer.BlockCopy(configuration, offset, frame, 2, length);
                        port.Write(frame, 0, length + 2);
                    }

                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        #endregion

        #region Protected

        /// <summary>
        /// Performs model-specific initialization after the shared device information has been read.
        /// </summary>
        protected virtual void OnInitialized()
        {
        }

        #endregion
    }
}
