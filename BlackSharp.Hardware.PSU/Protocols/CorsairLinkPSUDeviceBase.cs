// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Models;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides a base implementation for Corsair link PSU device.
    /// </summary>
    internal abstract class CorsairLinkPSUDeviceBase : PSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CorsairLinkPSUDeviceBase"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="serialNumber">The serial number used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        protected CorsairLinkPSUDeviceBase(
            string id,
            string name,
            string manufacturer,
            string model,
            string serialNumber,
            PSUProtocol protocol)
            : base(id, name, manufacturer, model, serialNumber, protocol)
        {
            AddSensor("InputVoltage", SensorNameKey.InputVoltage, SensorType.Voltage, HardwareUnits.Volts  );
            AddSensor("InputCurrent", SensorNameKey.InputCurrent, SensorType.Current, HardwareUnits.Amperes);
            AddSensor("InputPower"  , SensorNameKey.InputPower  , SensorType.Power  , HardwareUnits.Watts  );

            AddRailSensors("12V" , "12V"   );
            AddRailSensors("5V"  , "5V"    );
            AddRailSensors("3V3" , "3.3V"  );
            AddRailSensors("12V2", "12V #2");
            AddRailSensors("5VSB", "5VSB"  );

            AddSensor("OutputPower"        , SensorNameKey.OutputPower        , SensorType.Power      , HardwareUnits.Watts  );
            AddSensor("EstimatedInputPower", SensorNameKey.EstimatedInputPower, SensorType.Power      , HardwareUnits.Watts  );
            AddSensor("Efficiency"         , SensorNameKey.Efficiency         , SensorType.Level      , HardwareUnits.Percent);
            AddSensor("Temperature"        , SensorNameKey.Temperature        , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("AmbientTemperature" , SensorNameKey.AmbientTemperature , SensorType.Temperature, HardwareUnits.Celsius);

            FanSensor = AddSensor("Fan", SensorNameKey.Fan, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the fan sensor.
        /// </summary>
        protected PSUSensor FanSensor { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Refresh()
        {
            ClearSensorValues();

            // Individual PMBus commands can fail independently. Retain every successful rail and report the refresh
            // as useful when at least one command completed.
            bool succeeded = false;

            succeeded |= ReadAndSet(0, 0x88, "InputVoltage", out var inputVoltage);
            succeeded |= ReadAndSet(0, 0x89, "InputCurrent", out _               );
            succeeded |= ReadAndSet(0, 0x97, "InputPower"  , out _               );

            succeeded |= ReadRail(0, "12V" , out var power12  );
            succeeded |= ReadRail(1, "5V"  , out var power5   );
            succeeded |= ReadRail(2, "3V3" , out var power3V3 );
            succeeded |= ReadRail(3, "12V2", out var power12V2);
            succeeded |= ReadRail(4, "5VSB", out var power5VSB);

            succeeded |= ReadAndSet(0, 0xEE, "OutputPower"       , out var reportedOutputPower);
            succeeded |= ReadAndSet(0, 0x8D, "Temperature"       , out _                      );
            succeeded |= ReadAndSet(0, 0x8E, "AmbientTemperature", out _                      );
            succeeded |= ReadAndSet(0, 0x90, "Fan"               , out _                      );

            var outputPower = CorsairPSUPowerUtilities.CalculateOutputPower(
                reportedOutputPower,
                power12,
                power5,
                power3V3,
                power12V2,
                power5VSB);

            CorsairPSUPowerUtilities.UpdateEstimatedPowerSensors(
                Model,
                null,
                inputVoltage,
                outputPower,
                SetSensorValue);

            return succeeded;
        }

        #endregion

        #region Protected

        /// <summary>
        /// Attempts to read value.
        /// </summary>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected abstract bool TryReadValue(byte page, byte register, out double value);

        #endregion

        #region Private

        /// <summary>
        /// Reads and set from the underlying device or platform.
        /// </summary>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="localID">The local identifier.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadAndSet(byte page, byte register, string localID, out double? value)
        {
            value = null;

            if (!TryReadValue(page, register, out var readValue))
            {
                return false;
            }

            value = readValue;

            SetSensorValue(localID, value);

            return true;
        }

        /// <summary>
        /// Reads rail from the underlying device or platform.
        /// </summary>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="localID">The local identifier.</param>
        /// <param name="power">When this method returns, contains the power result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadRail(byte page, string localID, out double? power)
        {
            var voltageOK = TryReadValue(page, 0x8B, out var voltage      );
            var currentOK = TryReadValue(page, 0x8C, out var current      );
            var powerOK   = TryReadValue(page, 0x96, out var measuredPower);

            // Prefer the PSU's direct power register; derive watts only when voltage and current are both valid.
            if (powerOK)
            {
                power = measuredPower;
            }
            else if (voltageOK && currentOK)
            {
                power = voltage * current;
            }
            else
            {
                power = null;
            }

            SetSensorValue(localID + "Voltage", voltageOK ? voltage : (double?)null);
            SetSensorValue(localID + "Current", currentOK ? current : (double?)null);
            SetSensorValue(localID + "Power"  , power                              );

            // A rail refresh is useful even when the controller supplies only a subset of the measurements.
            return voltageOK || currentOK || powerOK;
        }

        #endregion
    }

}
