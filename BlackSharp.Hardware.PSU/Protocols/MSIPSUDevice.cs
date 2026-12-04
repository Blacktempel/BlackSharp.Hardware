// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Decoding;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the MSIPSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class MSIPSUDevice : HIDPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MSIPSUDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public MSIPSUDevice(HIDDevice deviceInfo, PSUHardwareProviderOptions options)
            : base(deviceInfo, options, "MSI", deviceInfo.GetProductNameOrDefault("Power Supply"), PSUProtocol.MSIHID)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the variant state associated with this instance.
        /// </summary>
        private MSIPSUVariant _variant;

        /// <summary>
        /// Stores the sensors created state associated with this instance.
        /// </summary>
        private bool          _sensorsCreated;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (Exchange(0xFA, 0x51, out var modelData))
            {
                var model = modelData.ReadNullTerminatedASCIIString(0, Math.Min(64, modelData.Length));

                if (!string.IsNullOrWhiteSpace(model))
                {
                    Model = model;
                    Name  = model;
                }
            }

            _variant = ResolveVariant(Device.ProductID, Model);

            CreateSensors();

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (!_sensorsCreated)
            {
                // Variant selection changes scaling and available channels, so sensor construction is deferred until the model is known.
                _variant = ResolveVariant(Device.ProductID, Model);

                CreateSensors();
            }

            ClearSensorValues();

            bool succeeded = false;

            if (Exchange(0x51, 0x20, out var inputVoltageData) && inputVoltageData.Length >= 2)
            {
                SetSensorValue("InputVoltage", Decode(ReadUInt16LittleEndian(inputVoltageData, 0)));

                succeeded = true;
            }

            if (Exchange(0x51, 0xD1, out var runtimeData) && runtimeData.Length >= 4)
            {
                SetSensorValue("Runtime", ReadUInt32LittleEndian(runtimeData, 0) / 3600.0);

                succeeded = true;
            }

            succeeded |= RefreshTelemetry();

            if (_variant == MSIPSUVariant.AI1600TS)
            {
                succeeded |= RefreshTSAdditionalSensors();
            }

            return succeeded;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Selects the telemetry layout by product identifier or model name.
        /// </summary>
        /// <param name="productID">The USB product identifier.</param>
        /// <param name="model">The reported model name, if available.</param>
        /// <returns>The telemetry variant for the device.</returns>
        internal static MSIPSUVariant ResolveVariant(int productID, string model)
        {
            if (productID is PSUUSBProductIDs.MSIMEGVariant2 or PSUUSBProductIDs.MSIMEGVariant3)
            {
                return MSIPSUVariant.AI1600TS;
            }

            if (!string.IsNullOrWhiteSpace(model))
            {
                if (model.IndexOf("AI1600TS", StringComparison.OrdinalIgnoreCase) >= 0
                 || model.IndexOf("AI1300TS", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return MSIPSUVariant.AI1600TS;
                }

                if (model.IndexOf("AI1600T", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return MSIPSUVariant.AI1600T;
                }
            }

            return MSIPSUVariant.Standard;
        }

        /// <summary>
        /// Retrieves AI1600TS pin current name.
        /// </summary>
        /// <param name="connector">The connector used by the operation.</param>
        /// <param name="pin">The pin used by the operation.</param>
        /// <returns>The requested AI1600TS pin current name.</returns>
        internal static LocalizedSensorName GetAI1600TSPinCurrentName(int connector, int pin)
        {
            return new LocalizedSensorName(
                SensorNameKey.CombinedName,
                "+12V-2x6_" + connector,
                new LocalizedSensorName(SensorNameKey.PinCurrentNumber, pin));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates common sensors.
        /// </summary>
        private void CreateCommonSensors()
        {
            AddSensor("InputVoltage"       , SensorNameKey.InputVoltage       , SensorType.Voltage    , HardwareUnits.Volts               );
            AddSensor("OutputPower"        , SensorNameKey.OutputPower        , SensorType.Power      , HardwareUnits.Watts               );
            AddSensor("EstimatedInputPower", SensorNameKey.EstimatedInputPower, SensorType.Power      , HardwareUnits.Watts               );
            AddSensor("Efficiency"         , SensorNameKey.Efficiency         , SensorType.Level      , HardwareUnits.Percent             );
            AddSensor("Temperature"        , SensorNameKey.Temperature        , SensorType.Temperature, HardwareUnits.Celsius             );
            AddSensor("Fan"                , SensorNameKey.Fan                , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute);
            AddSensor("Runtime"            , SensorNameKey.Runtime            , SensorType.Time       , HardwareUnits.Hours               );
        }

        /// <summary>
        /// Creates sensors.
        /// </summary>
        private void CreateSensors()
        {
            // Sensor topology is immutable after discovery. Variant-specific rails and connector
            // pins are added once on top of the shared PSU measurements.
            if (_sensorsCreated)
            {
                return;
            }

            CreateCommonSensors();

            if (_variant == MSIPSUVariant.AI1600TS)
            {
                AddRailSensors("12V", "12V" );
                AddRailSensors("5V" , "5V"  );
                AddRailSensors("3V3", "3.3V");

                // Register the live current sensors for both 12V-2x6 connectors.
                for (int connector = 1; connector <= 2; ++connector)
                {
                    // Register a current sensor for each pin on this connector.
                    for (int pin = 1; pin <= 6; ++pin)
                    {
                        AddSensor("Connector" + connector + "Pin" + pin + "Current", GetAI1600TSPinCurrentName(connector, pin), SensorType.Current, HardwareUnits.Amperes);
                    }
                }

                CreateTSAdditionalSensors();
            }
            else if (_variant == MSIPSUVariant.AI1600T)
            {
                AddRailSensors("12V", "12V" );
                AddRailSensors("5V" , "5V"  );
                AddRailSensors("3V3", "3.3V");
            }
            else
            {
                for (int rail = 1; rail <= 5; ++rail)
                {
                    AddRailSensors("12V" + rail, "12V" + rail);
                }

                AddRailSensors("12V", "12V" );
                AddRailSensors("5V" , "5V"  );
                AddRailSensors("3V3", "3.3V");
            }

            _sensorsCreated = true;
        }

        /// <summary>
        /// Registers the TS session timer, fan telemetry and protection sensors.
        /// </summary>
        private void CreateTSAdditionalSensors()
        {
            var booleanUnit = HardwareTextTranslation.GetText(HardwareTextKey.BooleanUnit);

            AddSensor("SessionRuntime"   , SensorNameKey.SessionRuntime   , SensorType.Time , HardwareUnits.Hours  );
            AddSensor("FanDuty"          , SensorNameKey.FanActualDuty    , SensorType.Level, HardwareUnits.Percent);
            AddSensor("FanCalculatedDuty", SensorNameKey.FanCalculatedDuty, SensorType.Level, HardwareUnits.Percent);
            AddSensor("FanRequestedDuty" , SensorNameKey.FanRequestedDuty , SensorType.Level, HardwareUnits.Percent);
            AddSensor("FanModeCode"      , SensorNameKey.FanModeCode      , SensorType.Level, HardwareUnits.None   );
            AddSensor("ZeroFanMode"      , SensorNameKey.ZeroFanMode      , SensorType.Level, booleanUnit          );

            AddSensor("12VOvercurrent", new LocalizedSensorName(SensorNameKey.OvercurrentFaultName, "+12V" ), SensorType.Level, booleanUnit);
            AddSensor("5VOvercurrent" , new LocalizedSensorName(SensorNameKey.OvercurrentFaultName, "+5V"  ), SensorType.Level, booleanUnit);
            AddSensor("3V3Overcurrent", new LocalizedSensorName(SensorNameKey.OvercurrentFaultName, "+3.3V"), SensorType.Level, booleanUnit);

            // Register the status code for each connector and the protection flag for each pin.
            for (int connector = 1; connector <= 2; ++connector)
            {
                AddSensor("Connector" + connector + "SafeguardStatus",
                    new LocalizedSensorName(SensorNameKey.SafeguardConnectorStatusCode, connector),
                    SensorType.Level, HardwareUnits.None);

                // Add the overcurrent flag for each power pin on this connector.
                for (int pin = 1; pin <= 6; ++pin)
                {
                    AddSensor("Connector" + connector + "Pin" + pin + "Overcurrent",
                        new LocalizedSensorName(SensorNameKey.ConnectorPinOvercurrent, connector, pin),
                        SensorType.Level, booleanUnit);
                }
            }

            AddSensor("OverPower"      , SensorNameKey.PowerLimitExceeded      , SensorType.Level, booleanUnit);
            AddSensor("OverTemperature", SensorNameKey.TemperatureLimitExceeded, SensorType.Level, booleanUnit);
            AddSensor("FanFailure"     , SensorNameKey.FanFailure              , SensorType.Level, booleanUnit);
        }

        /// <summary>
        /// Processes decode for the MSIPSU device component.
        /// </summary>
        /// <param name="value">The value to use for decode.</param>
        /// <returns>The value produced by decode.</returns>
        private double Decode(ushort value)
        {
            return PSUValueDecoder.DecodeUnsignedMantissaLinear11(value);
        }

        /// <summary>
        /// Exchanges an MSI command pair. Rejects a busy reply.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="subcommand">The subcommand used by the operation.</param>
        /// <param name="payload">When this method returns, contains the payload result.</param>
        /// <param name="attempts">The maximum number of exchange attempts.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool Exchange(byte command, byte subcommand, out byte[] payload, int attempts = 10)
        {
            // A padded 0xFE reply signals that the device could not answer. Valid telemetry can also start with 0xFE.
            return TryExchangeCommandPair(command, subcommand, 0, out payload, attempts)
                && (payload.Length == 0 || payload[0] != 0xFE || payload.Skip(1).Any(value => value != 0));
        }

        /// <summary>
        /// Reads the main telemetry packet using the selected layout.
        /// </summary>
        /// <returns><see langword="true"/> if the telemetry packet was decoded.</returns>
        private bool RefreshTelemetry()
        {
            if (!Exchange(0x51, 0xE0, out var data))
            {
                return false;
            }

            switch (_variant)
            {
                case MSIPSUVariant.AI1600TS when data.Length >= 44:
                    ParseAI1600TS(data);
                    return true;

                case MSIPSUVariant.AI1600T when data.Length >= 20:
                    ParseAI1600T(data);
                    return true;

                case MSIPSUVariant.Standard when data.Length >= 40:
                    ParseStandard(data);
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Reads the optional TS session timer, fan telemetry and protection status.
        /// </summary>
        /// <returns><see langword="true"/> if at least one sensor received a value.</returns>
        private bool RefreshTSAdditionalSensors()
        {
            bool succeeded = false;

            if (TryReadTSRegister(0xD0, 4, out var sessionRuntime))
            {
                SetSensorValue("SessionRuntime", ReadUInt32LittleEndian(sessionRuntime, 0) / 3600.0);
                succeeded = true;
            }

            if (TryReadTSRegister(0x42, 4, out var fan))
            {
                succeeded |= SetFanDutyReading("FanDuty"          , fan[0]);
                succeeded |= SetFanDutyReading("FanCalculatedDuty", fan[1]);
                succeeded |= SetFanDutyReading("FanRequestedDuty" , fan[2]);

                if (fan[3] <= 1)
                {
                    SetSensorValue("ZeroFanMode", fan[3]);
                    succeeded = true;
                }
            }

            if (TryReadTSRegister(0x41, 1, out var fanMode))
            {
                SetSensorValue("FanModeCode", fanMode[0]);
                succeeded = true;
            }

            if (TryReadTSRegister(0xC1, 42, out var safeguard))
            {
                // The first byte in each 21-byte connector block is its status code.
                SetSensorValue("Connector1SafeguardStatus", safeguard[0 ]);
                SetSensorValue("Connector2SafeguardStatus", safeguard[21]);
                succeeded = true;
            }

            if (TryReadTSRegister(0xE1, 18, out var flags))
            {
                SetTSProtectionFlags(flags);
                succeeded = true;
            }

            return succeeded;
        }

        /// <summary>
        /// Reads an optional TS register in one exchange attempt.
        /// </summary>
        /// <param name="register">The MSI telemetry register.</param>
        /// <param name="minimumLength">The required payload length in bytes.</param>
        /// <param name="payload">The payload returned by the device.</param>
        /// <returns><see langword="true"/> if a reply contains the required payload.</returns>
        private bool TryReadTSRegister(byte register, int minimumLength, out byte[] payload)
        {
            return Exchange(0x51, register, out payload, 1) && payload.Length >= minimumLength;
        }

        /// <summary>
        /// Sets a duty sensor when the reported percentage is valid.
        /// </summary>
        /// <param name="sensorID">The local identifier of the fan duty sensor.</param>
        /// <param name="dutyPercent">The reported duty percentage.</param>
        /// <returns><see langword="true"/> if the duty reading was applied.</returns>
        private bool SetFanDutyReading(string sensorID, byte dutyPercent)
        {
            if (dutyPercent > 100)
            {
                return false;
            }

            SetSensorValue(sensorID, dutyPercent);

            return true;
        }

        /// <summary>
        /// Sets the rail, pin and PSU protection flags from a TS reply.
        /// </summary>
        /// <param name="flags">The protection payload with one byte per flag.</param>
        private void SetTSProtectionFlags(byte[] flags)
        {
            SetSensorValue("12VOvercurrent", flags[0] != 0 ? 1 : 0);
            SetSensorValue("5VOvercurrent" , flags[1] != 0 ? 1 : 0);
            SetSensorValue("3V3Overcurrent", flags[2] != 0 ? 1 : 0);

            // Read the six overcurrent flags for each connector.
            for (int pin = 0; pin < 6; ++pin)
            {
                SetSensorValue("Connector1Pin" + (pin + 1) + "Overcurrent", flags[3 + pin] != 0 ? 1 : 0);
                SetSensorValue("Connector2Pin" + (pin + 1) + "Overcurrent", flags[9 + pin] != 0 ? 1 : 0);
            }

            SetSensorValue("OverPower"      , flags[15] != 0 ? 1 : 0);
            SetSensorValue("OverTemperature", flags[16] != 0 ? 1 : 0);
            SetSensorValue("FanFailure"     , flags[17] != 0 ? 1 : 0);
        }

        /// <summary>
        /// Parses standard.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void ParseStandard(byte[] data)
        {
            for (int rail = 0; rail < 5; ++rail)
            {
                SetRail("12V" + (rail + 1), data, rail * 4);
            }

            SetRail("12V", data, 20);
            SetRail("5V" , data, 24);
            SetRail("3V3", data, 28);

            SetPower(Decode(ReadUInt16LittleEndian(data, 32)), Decode(ReadUInt16LittleEndian(data, 34)));

            SetSensorValue("Temperature", Decode(ReadUInt16LittleEndian(data, 36)));
            SetSensorValue("Fan"        , Decode(ReadUInt16LittleEndian(data, 38)));
        }

        /// <summary>
        /// Parses AI1600T.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void ParseAI1600T(byte[] data)
        {
            SetRail("12V", data, 0);
            SetRail("5V" , data, 4);
            SetRail("3V3", data, 8);

            SetPower(Decode(ReadUInt16LittleEndian(data, 12)), Decode(ReadUInt16LittleEndian(data, 14)));

            SetSensorValue("Temperature", Decode(ReadUInt16LittleEndian(data, 16)));
            SetSensorValue("Fan"        , Decode(ReadUInt16LittleEndian(data, 18)));
        }

        /// <summary>
        /// Parses AI1600TS.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void ParseAI1600TS(byte[] data)
        {
            var current12  = Decode(ReadUInt16LittleEndian(data, 0));
            var current5   = Decode(ReadUInt16LittleEndian(data, 2));
            var current3V3 = Decode(ReadUInt16LittleEndian(data, 4));

            for (int pin = 0; pin < 6; ++pin)
            {
                SetSensorValue("Connector1Pin" + (pin + 1) + "Current", Decode(ReadUInt16LittleEndian(data,  6 + pin * 2)));
                SetSensorValue("Connector2Pin" + (pin + 1) + "Current", Decode(ReadUInt16LittleEndian(data, 18 + pin * 2)));
            }

            SetPower(Decode(ReadUInt16LittleEndian(data, 30)), Decode(ReadUInt16LittleEndian(data, 32)));

            SetSensorValue("Temperature", Decode(ReadUInt16LittleEndian(data, 34)));
            SetSensorValue("Fan"        , Decode(ReadUInt16LittleEndian(data, 36)));

            var voltage12  = Decode(ReadUInt16LittleEndian(data, 38));
            var voltage5   = Decode(ReadUInt16LittleEndian(data, 40));
            var voltage3V3 = Decode(ReadUInt16LittleEndian(data, 42));

            SetRail("12V", voltage12 , current12 );
            SetRail("5V" , voltage5  , current5  );
            SetRail("3V3", voltage3V3, current3V3);
        }

        /// <summary>
        /// Updates power.
        /// </summary>
        /// <param name="outputPower">The output power used by the operation.</param>
        /// <param name="efficiencyPercent">The efficiency percent used by the operation.</param>
        private void SetPower(double outputPower, double efficiencyPercent)
        {
            SetSensorValue("OutputPower", outputPower      );
            SetSensorValue("Efficiency" , efficiencyPercent);

            if (PSUPowerEstimator.TryCalculateInputPowerFromEfficiency(
                outputPower,
                efficiencyPercent,
                out var estimatedInputPower))
            {
                SetSensorValue("EstimatedInputPower", estimatedInputPower);
            }
        }

        /// <summary>
        /// Updates rail.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        private void SetRail(string localID, byte[] data, int offset)
        {
            SetRail(
                localID,
                Decode(ReadUInt16LittleEndian(data, offset)),
                Decode(ReadUInt16LittleEndian(data, offset + 2)));
        }

        /// <summary>
        /// Updates rail.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="voltage">The voltage used by the operation.</param>
        /// <param name="current">The current used by the operation.</param>
        private void SetRail(string localID, double voltage, double current)
        {
            SetSensorValue(localID + "Voltage", voltage          );
            SetSensorValue(localID + "Current", current          );
            SetSensorValue(localID + "Power"  , voltage * current);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defines the supported MSIPSU variant values.
        /// </summary>
        internal enum MSIPSUVariant
        {
            /// <summary>
            /// Identifies the standard MSIPSU variant option.
            /// </summary>
            Standard,

            /// <summary>
            /// Identifies the AI1600T MSIPSU variant option.
            /// </summary>
            AI1600T,

            /// <summary>
            /// Identifies the AI1600TS MSIPSU variant option.
            /// </summary>
            AI1600TS,
        }

        #endregion
    }
}
