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
    /// Provides the aqua computer high flow next device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerHighFlowNextDevice : AquaComputerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerHighFlowNextDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerHighFlowNextDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "High Flow Next", CoolerProtocol.AquaComputerHighFlowNext)
        {
            Name = "Aqua Computer High Flow Next";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int  ProductID    = 0xF012;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength = 1025;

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

            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "Water"   , SensorNameKey.WaterTemperature   );
            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "External", SensorNameKey.ExternalTemperature);

            AddFlowSensor(HardwareSensorID.FlowPrefix + "Flow", SensorNameKey.Flow);

            AddSensor(HardwareSensorID.LevelPrefix + "WaterQuality", SensorNameKey.WaterQuality, SensorType.Level, HardwareUnits.Percent);

            AddPowerSensor(HardwareSensorID.PowerPrefix + "Dissipated", SensorNameKey.DissipatedPower);

            AddSensor(HardwareSensorID.OtherPrefix + "Conductivity", SensorNameKey.Conductivity, SensorType.Other, HardwareUnits.MicrosiemensPerCentimeter);

            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "VCC"   , SensorNameKey.Vcc   );
            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "VCCUSB", SensorNameKey.VccUsb);

            AddSensor(HardwareSensorID.AlarmPrefix + "Flow"               , SensorNameKey.FlowAlarm               , SensorType.Level, HardwareUnits.None);
            AddSensor(HardwareSensorID.AlarmPrefix + "WaterTemperature"   , SensorNameKey.WaterTemperatureAlarm   , SensorType.Level, HardwareUnits.None);
            AddSensor(HardwareSensorID.AlarmPrefix + "ExternalTemperature", SensorNameKey.ExternalTemperatureAlarm, SensorType.Level, HardwareUnits.None);
            AddSensor(HardwareSensorID.AlarmPrefix + "WaterQuality"       , SensorNameKey.WaterQualityAlarm       , SensorType.Level, HardwareUnits.None);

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
        /// Processes update for the aqua computer high flow next device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void Update(byte[] data)
        {
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Water", ReadUInt16BigEndian(data, 85) / 100.0);

            var  externalRaw = ReadUInt16BigEndian(data, 87);
            bool hasExternal = externalRaw != short.MaxValue;

            SetSensorValue(HardwareSensorID.TemperaturePrefix + "External"           , hasExternal ? externalRaw / 100.0 : (double?)null          );
            SetSensorValue(HardwareSensorID.FlowPrefix        + "Flow"               , ReadUInt16BigEndian(data, 81) / 10.0                       );
            SetSensorValue(HardwareSensorID.LevelPrefix       + "WaterQuality"       , ReadUInt16BigEndian(data, 89) / 100.0                      );
            SetSensorValue(HardwareSensorID.PowerPrefix       + "Dissipated"         , hasExternal ? ReadUInt16BigEndian(data, 91) : (double?)null);
            SetSensorValue(HardwareSensorID.OtherPrefix       + "Conductivity"       , ReadUInt16BigEndian(data, 95) / 10.0                       );
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "VCC"                , ReadUInt16BigEndian(data, 97) / 100.0                      );
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "VCCUSB"             , ReadUInt16BigEndian(data, 99) / 100.0                      );
            SetSensorValue(HardwareSensorID.AlarmPrefix       + "Flow"               , (data[116] & 0x02) >> 1                                    );
            SetSensorValue(HardwareSensorID.AlarmPrefix       + "WaterTemperature"   , (data[116] & 0x04) >> 2                                    );
            SetSensorValue(HardwareSensorID.AlarmPrefix       + "ExternalTemperature", (data[116] & 0x08) >> 3                                    );
            SetSensorValue(HardwareSensorID.AlarmPrefix       + "WaterQuality"       , (data[116] & 0x10) >> 4                                    );
        }

        #endregion
    }
}
