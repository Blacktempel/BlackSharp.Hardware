// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.UPS.Protocol;
using BlackSharp.Hardware.UPS.Sensors;
using System.Diagnostics;
using System.Globalization;

namespace BlackSharp.Hardware.UPS.Hardware
{
    /// <summary>
    /// Represents one read-only UPS exposed by a NUT server.
    /// </summary>
    public sealed class UPSHardware : IHardware, IHardwareRefreshStatus
    {
        #region Constructor

        /// <summary>
        /// Initializes a UPS using its stable server-side name.
        /// </summary>
        /// <param name="client">The NUT client used to refresh measurements.</param>
        /// <param name="host">The configured NUT server host.</param>
        /// <param name="port">The configured NUT server port.</param>
        /// <param name="upsName">The UPS name exposed by NUT.</param>
        /// <param name="description">The server-side UPS description.</param>
        internal UPSHardware(NUTClient client, string host, int port, string upsName, string description)
        {
            _client     = client ?? throw new ArgumentNullException(nameof(client));
            _upsName    = upsName ?? throw new ArgumentNullException(nameof(upsName));
            ID          = "nut:" + host + ":" + port.ToString(CultureInfo.InvariantCulture) + ":" + upsName;
            Name        = string.IsNullOrWhiteSpace(description) || description == "Unavailable" ? upsName : description;
            _sensors    = new SensorLifecycleCollection();

            _chargeLevel = CreateSensor(HardwareSensorID.Level  (nameof(SensorNameKey.ChargeLevel           )), SensorNameKey.ChargeLevel           , SensorType.Level  , HardwareUnits.Percent);
            _runtime     = CreateSensor(HardwareSensorID.Time   (nameof(SensorNameKey.RemainingTimeEstimated)), SensorNameKey.RemainingTimeEstimated, SensorType.Time   , HardwareUnits.Seconds);
            _load        = CreateSensor(HardwareSensorID.Load   (nameof(SensorNameKey.Load                  )), SensorNameKey.Load                  , SensorType.Load   , HardwareUnits.Percent);
            _input       = CreateSensor(HardwareSensorID.Voltage(nameof(SensorNameKey.InputVoltage          )), SensorNameKey.InputVoltage          , SensorType.Voltage, HardwareUnits.Volts  );
            _output      = CreateSensor(HardwareSensorID.Voltage(nameof(SensorNameKey.OutputVoltage         )), SensorNameKey.OutputVoltage         , SensorType.Voltage, HardwareUnits.Volts  );
            _onBattery   = CreateSensor(HardwareSensorID.Status (nameof(SensorNameKey.OnBattery             )), SensorNameKey.OnBattery             , SensorType.Other  , HardwareUnits.Boolean);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the NUT battery charge variable.
        /// </summary>
        private const string BatteryChargeVariable = "battery.charge";

        /// <summary>
        /// Identifies the NUT battery runtime variable.
        /// </summary>
        private const string BatteryRuntimeVariable = "battery.runtime";

        /// <summary>
        /// Identifies the NUT input voltage variable.
        /// </summary>
        private const string InputVoltageVariable = "input.voltage";

        /// <summary>
        /// Identifies the NUT output voltage variable.
        /// </summary>
        private const string OutputVoltageVariable = "output.voltage";

        /// <summary>
        /// Identifies the NUT load variable.
        /// </summary>
        private const string UPSLoadVariable = "ups.load";

        /// <summary>
        /// Identifies the NUT manufacturer variable.
        /// </summary>
        private const string UPSManufacturerVariable = "ups.mfr";

        /// <summary>
        /// Identifies the NUT model variable.
        /// </summary>
        private const string UPSModelVariable = "ups.model";

        /// <summary>
        /// Identifies the NUT serial number variable.
        /// </summary>
        private const string UPSSerialVariable = "ups.serial";

        /// <summary>
        /// Identifies the NUT power status variable.
        /// </summary>
        private const string UPSStatusVariable = "ups.status";

        /// <summary>
        /// Stores the read-only NUT connection.
        /// </summary>
        private readonly NUTClient _client;

        /// <summary>
        /// Stores the server-side UPS name.
        /// </summary>
        private readonly string _upsName;

        /// <summary>
        /// Maintains stable sensor identities across refreshes and transient failures.
        /// </summary>
        private readonly SensorLifecycleCollection _sensors;

        /// <summary>
        /// Stores the configured battery charge sensor.
        /// </summary>
        private readonly UPSSensor _chargeLevel;

        /// <summary>
        /// Stores the configured battery runtime sensor.
        /// </summary>
        private readonly UPSSensor _runtime;

        /// <summary>
        /// Stores the configured UPS load sensor.
        /// </summary>
        private readonly UPSSensor _load;

        /// <summary>
        /// Stores the configured input voltage sensor.
        /// </summary>
        private readonly UPSSensor _input;

        /// <summary>
        /// Stores the configured output voltage sensor.
        /// </summary>
        private readonly UPSSensor _output;

        /// <summary>
        /// Stores the configured mains/battery state sensor.
        /// </summary>
        private readonly UPSSensor _onBattery;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.UPS;

        /// <inheritdoc/>
        public string Manufacturer { get; private set; } = string.Empty;

        /// <inheritdoc/>
        public string Model { get; private set; } = string.Empty;

        /// <inheritdoc/>
        public string SerialNumber { get; private set; } = string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            Refresh(null);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Refreshes this device's measurements within the supplied NUT query budget.
        /// </summary>
        /// <param name="deadline">The shared elapsed-time budget, or null to start a new one.</param>
        internal void Refresh(Stopwatch deadline)
        {
            var variables = _client.ListVariables(_upsName, deadline);

            LastRefreshSucceeded = variables.Count > 0;

            if (!LastRefreshSucceeded)
            {
                _sensors.MarkAllMissing();
                return;
            }

            Manufacturer = GetValue(variables, UPSManufacturerVariable);
            Model        = GetValue(variables, UPSModelVariable       );
            SerialNumber = GetValue(variables, UPSSerialVariable      );

            _chargeLevel.Value = GetNumber(variables, BatteryChargeVariable );
            _runtime.Value     = GetNumber(variables, BatteryRuntimeVariable);
            _load.Value        = GetNumber(variables, UPSLoadVariable       );
            _input.Value       = GetNumber(variables, InputVoltageVariable  );
            _output.Value      = GetNumber(variables, OutputVoltageVariable );

            _onBattery.Value = GetOnBattery(variables);

            _sensors.Synchronize(new ISensor[] { _chargeLevel, _runtime, _load, _input, _output, _onBattery });
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates one localized sensor with a stable hardware sensor identifier.
        /// </summary>
        /// <param name="localID">The category-prefixed local sensor identifier.</param>
        /// <param name="name">The localized sensor name.</param>
        /// <param name="type">The sensor kind.</param>
        /// <param name="unit">The display unit.</param>
        /// <returns>The sensor.</returns>
        private UPSSensor CreateSensor(string localID, SensorNameKey name, SensorType type, string unit)
        {
            return new UPSSensor(HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Sensor, localID), name, type, unit);
        }

        /// <summary>
        /// Reads a string variable and reports whether it has a value.
        /// </summary>
        /// <param name="variables">The NUT variable snapshot.</param>
        /// <param name="name">The variable name.</param>
        /// <returns>The value or an empty string.</returns>
        private static string GetValue(IReadOnlyDictionary<string, string> variables, string name)
        {
            return variables.TryGetValue(name, out var value) ? value : string.Empty;
        }

        /// <summary>
        /// Parses NUT decimal values using the protocol's invariant decimal format.
        /// </summary>
        /// <param name="variables">The NUT variable snapshot.</param>
        /// <param name="name">The variable name.</param>
        /// <returns>The numeric value, or <see langword="null"/> when unavailable.</returns>
        private static double? GetNumber(IReadOnlyDictionary<string, string> variables, string name)
        {
            if (!variables.TryGetValue(name, out var text)
             || !double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
             || double.IsNaN(value)
             || double.IsInfinity(value))
            {
                return null;
            }

            return value;
        }

        /// <summary>
        /// Converts NUT's OL/OB status tokens into an explicit mains/battery state.
        /// </summary>
        /// <param name="variables">The NUT variable snapshot.</param>
        /// <returns>One for battery, zero for mains, or no value for another state.</returns>
        private static double? GetOnBattery(IReadOnlyDictionary<string, string> variables)
        {
            if (!variables.TryGetValue(UPSStatusVariable, out var status))
            {
                return null;
            }

            var tokens = status.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (tokens.Contains("OB", StringComparer.Ordinal))
            {
                return 1;
            }

            return tokens.Contains("OL", StringComparer.Ordinal) ? 0 : (double?)null;
        }

        #endregion
    }
}
