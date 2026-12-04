// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the aqua computer D 5 next device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerD5NextDevice : AquaComputerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerD5NextDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerD5NextDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "D5 Next", CoolerProtocol.AquaComputerD5Next)
        {
            Name = "Aqua Computer D5 Next";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int  ProductID    = 0xF00E;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength = 1025;

        /// <summary>
        /// Stores the fan control state associated with this instance.
        /// </summary>
        private CoolerFanControlChannel _fanControl;

        /// <summary>
        /// Stores the pump control state associated with this instance.
        /// </summary>
        private CoolerFanControlChannel _pumpControl;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!TryReadInputReport(ReportLength, out var data))
            {
                return false;
            }

            FirmwareVersion = ReadUInt16BigEndian(data, 13).ToString();

            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "Water", SensorNameKey.WaterTemperature);

            var pumpSensor = AddFanSensor(HardwareSensorID.FanPrefix + "Pump", SensorNameKey.Pump);
            var fanSensor  = AddFanSensor(HardwareSensorID.FanPrefix + "Fan" , SensorNameKey.Fan );

            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "Fan" , SensorNameKey.FanVoltage              );
            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "Pump", SensorNameKey.PumpVoltage             );
            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "5V"  , SensorNameKey.PositiveVoltage5Voltage );
            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "12V" , SensorNameKey.PositiveVoltage12Voltage);

            AddPowerSensor(HardwareSensorID.PowerPrefix + "Fan" , SensorNameKey.FanPower );
            AddPowerSensor(HardwareSensorID.PowerPrefix + "Pump", SensorNameKey.PumpPower);

            AddFlowSensor(HardwareSensorID.FlowPrefix + "Virtual", SensorNameKey.VirtualFlow);

            AddDutySensor(HardwareSensorID.DutyPrefix + "Fan" , SensorNameKey.FanControl );
            AddDutySensor(HardwareSensorID.DutyPrefix + "Pump", SensorNameKey.PumpControl);

            _fanControl  = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + "Fan" , SensorNameKey.FanControl , fanSensor.ID , ControlType.Fan );
            _pumpControl = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + "Pump", SensorNameKey.PumpControl, pumpSensor.ID, ControlType.Pump);

            Update(data);

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            return RefreshInputReport(ReportLength, Update);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes update for the aqua computer D 5 next device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void Update(byte[] data)
        {
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Water"  , ReadUInt16BigEndian(data,  87) / 100.0);
            SetSensorValue(HardwareSensorID.FanPrefix         + "Pump"   , ReadUInt16BigEndian(data, 116)        );
            SetSensorValue(HardwareSensorID.FanPrefix         + "Fan"    , ReadUInt16BigEndian(data, 103)        );
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "Fan"    , ReadUInt16BigEndian(data,  97) / 100.0);
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "Pump"   , ReadUInt16BigEndian(data, 110) / 100.0);
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "5V"     , ReadUInt16BigEndian(data,  57) / 100.0);
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "12V"    , ReadUInt16BigEndian(data,  55) / 100.0);
            SetSensorValue(HardwareSensorID.PowerPrefix       + "Fan"    , ReadUInt16BigEndian(data, 101) / 100.0);
            SetSensorValue(HardwareSensorID.PowerPrefix       + "Pump"   , ReadUInt16BigEndian(data, 114) / 100.0);
            SetSensorValue(HardwareSensorID.FlowPrefix        + "Virtual", ReadUInt16BigEndian(data,  89) /  10.0);

            double fanDuty  = ReadUInt16BigEndian(data,  95) / 100.0;
            double pumpDuty = ReadUInt16BigEndian(data, 108) / 100.0;

            SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" , fanDuty );
            SetSensorValue(HardwareSensorID.DutyPrefix + "Pump", pumpDuty);

            _fanControl .CurrentDutyPercent = fanDuty;
            _pumpControl.CurrentDutyPercent = pumpDuty;
        }

        #endregion
    }
}
