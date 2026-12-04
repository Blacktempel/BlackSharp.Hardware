// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the aqua computer aquastream ultimate device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerAquastreamUltimateDevice : AquaComputerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerAquastreamUltimateDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerAquastreamUltimateDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "Aquastream Ultimate", CoolerProtocol.AquaComputerAquastreamUltimate)
        {
            Name = "Aqua Computer Aquastream Ultimate";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int  ProductID    = 0xF00B;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength = 104;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!TryReadInputReport(ReportLength, out var data))
            {
                return false;
            }

            FirmwareVersion = ConvertBigEndian(data, 0x0D).GetValueOrDefault().ToString();

            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "Coolant"       , SensorNameKey.Coolant       );
            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "ExternalSensor", SensorNameKey.ExternalSensor);

            AddFanSensor(HardwareSensorID.FanPrefix + "Pump", SensorNameKey.Pump);
            AddFanSensor(HardwareSensorID.FanPrefix + "Fan" , SensorNameKey.Fan );

            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "Pump", SensorNameKey.Pump);
            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "Fan" , SensorNameKey.Fan );

            AddCurrentSensor(HardwareSensorID.CurrentPrefix + "Pump", SensorNameKey.Pump);
            AddCurrentSensor(HardwareSensorID.CurrentPrefix + "Fan" , SensorNameKey.Fan );

            AddPowerSensor(HardwareSensorID.PowerPrefix + "Pump", SensorNameKey.Pump);
            AddPowerSensor(HardwareSensorID.PowerPrefix + "Fan" , SensorNameKey.Fan );

            AddFlowSensor(HardwareSensorID.FlowPrefix + "Pump", SensorNameKey.Pump);

            AddSensor(HardwareSensorID.PressurePrefix + "Pump", SensorNameKey.PumpPressure, SensorType.Pressure, HardwareUnits.Millibars);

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
        /// Processes update for the aqua computer aquastream ultimate device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void Update(byte[] data)
        {
            SetSensorValue(HardwareSensorID.FanPrefix         + "Pump"          , ConvertBigEndian(data, 0x51)             );
            SetSensorValue(HardwareSensorID.FanPrefix         + "Fan"           , ConvertBigEndian(data, 0x47)             );
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Coolant"       , Scale(ConvertBigEndian(data, 0x2D),  100));
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "ExternalSensor", Scale(ConvertBigEndian(data, 0x2F),  100));
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "Pump"          , Scale(ConvertBigEndian(data, 0x3D),  100));
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "Fan"           , Scale(ConvertBigEndian(data, 0x43),  100));
            SetSensorValue(HardwareSensorID.CurrentPrefix     + "Pump"          , Scale(ConvertBigEndian(data, 0x53), 1000));
            SetSensorValue(HardwareSensorID.CurrentPrefix     + "Fan"           , Scale(ConvertBigEndian(data, 0x41), 1000));
            SetSensorValue(HardwareSensorID.PowerPrefix       + "Pump"          , Scale(ConvertBigEndian(data, 0x55),  100));
            SetSensorValue(HardwareSensorID.PowerPrefix       + "Fan"           , Scale(ConvertBigEndian(data, 0x45),  100));
            SetSensorValue(HardwareSensorID.FlowPrefix        + "Pump"          , ConvertBigEndian(data, 0x37)             );
            SetSensorValue(HardwareSensorID.PressurePrefix    + "Pump"          , Scale(ConvertBigEndian(data, 0x57), 1000));
        }

        #endregion
    }
}
