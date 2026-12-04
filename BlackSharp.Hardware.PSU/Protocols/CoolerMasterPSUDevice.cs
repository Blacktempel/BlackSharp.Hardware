// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Decoding;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the cooler master PSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CoolerMasterPSUDevice : HIDPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CoolerMasterPSUDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public CoolerMasterPSUDevice(HIDDevice deviceInfo, PSUHardwareProviderOptions options)
            : base(
                deviceInfo,
                options,
                "Cooler Master",
                deviceInfo.GetProductNameOrDefault("Power Supply"),
                PSUProtocol.CoolerMasterHID)
        {
            // Register voltage, current and applicable power sensors for every PSU rail.
            for (int i = 0; i < s_railIDs.Length; ++i)
            {
                AddSensor(s_railIDs[i] + "Voltage", s_railNames[i] + " Voltage", SensorType.Voltage, HardwareUnits.Volts  );
                AddSensor(s_railIDs[i] + "Current", s_railNames[i] + " Current", SensorType.Current, HardwareUnits.Amperes);

                if (i > 0)
                {
                    AddSensor(s_railIDs[i] + "Power", s_railNames[i] + " Power", SensorType.Power, HardwareUnits.Watts);
                }
            }

            for (int i = 0; i < s_temperatureIDs.Length; ++i)
            {
                AddSensor(s_temperatureIDs[i], s_temperatureNames[i], SensorType.Temperature, HardwareUnits.Celsius);
            }

            AddSensor("InputPower" , SensorNameKey.InputPower , SensorType.Power, HardwareUnits.Watts               );
            AddSensor("OutputPower", SensorNameKey.OutputPower, SensorType.Power, HardwareUnits.Watts               );
            AddSensor("Efficiency" , SensorNameKey.Efficiency , SensorType.Level, HardwareUnits.Percent             );
            AddSensor("Fan"        , SensorNameKey.Fan        , SensorType.Fan  , HardwareUnits.RevolutionsPerMinute);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known voltages entries used by this component.
        /// </summary>
        private readonly double?[] _voltages     = new double?[5];

        /// <summary>
        /// Stores the known currents entries used by this component.
        /// </summary>
        private readonly double?[] _currents     = new double?[5];

        /// <summary>
        /// Stores the known temperatures entries used by this component.
        /// </summary>
        private readonly double?[] _temperatures = new double?[2];

        /// <summary>
        /// Stores the input power state associated with this instance.
        /// </summary>
        private double?            _inputPower;

        /// <summary>
        /// Stores the output power state associated with this instance.
        /// </summary>
        private double?            _outputPower;

        /// <summary>
        /// Stores the fan state associated with this instance.
        /// </summary>
        private double?            _fan;

        /// <summary>
        /// Stores the known rail IDs entries used by this component.
        /// </summary>
        private static readonly string[] s_railIDs          = { "Input", "3V3" , "5V", "12V", "5VSB" };
        private static readonly string[] s_railNames        = { "AC"   , "3.3V", "5V", "12V", "5VSB" };

        /// <summary>
        /// Stores the known temperature IDs entries used by this component.
        /// </summary>
        private static readonly string[] s_temperatureIDs   = { "Temperature"    , "Temperature2"     };
        private static readonly string[] s_temperatureNames = { "PSU Temperature", "PSU Temperature2" };

        #endregion

        #region Properties

        /// <summary>
        /// Gets the rail names associated with this instance.
        /// </summary>
        internal static IReadOnlyList<string> RailNames => s_railNames;

        /// <summary>
        /// Gets the temperature names associated with this instance.
        /// </summary>
        internal static IReadOnlyList<string> TemperatureNames => s_temperatureNames;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Refresh()
        {
            var received = ReadAvailableReports(4, 17, 5, ParseFrame);

            ApplyCachedValues();

            return received;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Attempts to parse rail channel.
        /// </summary>
        /// <param name="value">The value to use for try parse rail channel.</param>
        /// <param name="channel">When this method returns, contains the channel result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryParseRailChannel(byte value, out int channel)
        {
            channel = value - (byte)'1';

            return channel >= 0 && channel < 5;
        }

        /// <summary>
        /// Attempts to parse temperature channel.
        /// </summary>
        /// <param name="value">The value to use for try parse temperature channel.</param>
        /// <param name="channel">When this method returns, contains the channel result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryParseTemperatureChannel(byte value, out int channel)
        {
            channel = value - (byte)'1';

            return channel >= 0 && channel < 2;
        }

        /// <summary>
        /// Determines whether fan channel.
        /// </summary>
        /// <param name="value">The value to use for is fan channel.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsFanChannel(byte value)
        {
            return value >= (byte)'0' && value < (byte)'2';
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies cached values.
        /// </summary>
        private void ApplyCachedValues()
        {
            // Convert the cached telemetry block with the model-specific scales before replacing the public PSU sensor values.
            for (int i = 0; i < s_railIDs.Length; ++i)
            {
                SetSensorValue(s_railIDs[i] + "Voltage", _voltages[i]);
                SetSensorValue(s_railIDs[i] + "Current", _currents[i]);

                if (i > 0)
                {
                    SetSensorValue(
                        s_railIDs[i] + "Power",
                        _voltages[i].HasValue && _currents[i].HasValue ? _voltages[i].Value * _currents[i].Value : (double?)null);
                }
            }

            for (int i = 0; i < s_temperatureIDs.Length; ++i)
            {
                SetSensorValue(s_temperatureIDs[i], _temperatures[i]);
            }

            SetSensorValue("InputPower" , _inputPower );
            SetSensorValue("OutputPower", _outputPower);

            double? efficiencyPercent = null;

            if (_inputPower.HasValue
             && _outputPower.HasValue
             && PSUPowerEstimator.TryCalculateEfficiency(
                    _outputPower.Value,
                    _inputPower.Value,
                    out var calculatedEfficiencyPercent))
            {
                efficiencyPercent = calculatedEfficiencyPercent;
            }

            SetSensorValue("Efficiency", efficiencyPercent);
            SetSensorValue("Fan"       , _fan             );
        }

        /// <summary>
        /// Parses frame.
        /// </summary>
        /// <param name="frame">The frame used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ParseFrame(byte[] frame, int length)
        {
            if (length < 5 || frame[1] != (byte)'[')
            {
                return false;
            }

            var category = (char)frame[2];
            int end      = 4;

            // Values are ASCII fields terminated by the bracket, NUL, or a line ending depending on firmware revision.
            while (end < length && frame[end] != 0 && frame[end] != (byte)']' && frame[end] != (byte)'\r' && frame[end] != (byte)'\n')
            {
                ++end;
            }

            var valueText = Encoding.ASCII.GetString(frame, 4, end - 4).Trim();

            if (category == 'V' || category == 'I')
            {
                if (!TryParseRailChannel(frame[3], out var railChannel)
                 || !double.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                {
                    return false;
                }

                if (category == 'V')
                {
                    _voltages[railChannel] = value;
                }
                else
                {
                    _currents[railChannel] = value;
                }

                return true;
            }

            if (category == 'T'
             && TryParseTemperatureChannel(frame[3], out var temperatureChannel)
             && double.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var temperatureValue))
            {
                _temperatures[temperatureChannel] = temperatureValue;

                return true;
            }

            if (category == 'P' && frame[3] == (byte)'2')
            {
                var values = valueText.Split('/');

                if (values.Length == 2
                 && double.TryParse(values[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var input)
                 && double.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var output))
                {
                    _inputPower  = input;
                    _outputPower = output;

                    return true;
                }
            }

            if (category == 'R'
             && IsFanChannel(frame[3])
             && double.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var fanValue))
            {
                _fan = fanValue;

                return true;
            }

            return false;
        }

        #endregion
    }
}
