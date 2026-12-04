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
    /// Provides the aqua computer aquastream XT device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerAquastreamXTDevice : AquaComputerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerAquastreamXTDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerAquastreamXTDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "Aquastream XT", CoolerProtocol.AquaComputerAquastreamXT)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int   ProductID    = 0xF0B6;

        /// <summary>
        /// Defines the fixed report ID value used by this component.
        /// </summary>
        private const byte ReportID     = 0x04;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int  ReportLength = 64;

        /// <summary>
        /// Stores the external fan control state associated with this instance.
        /// </summary>
        private CoolerFanControlChannel _externalFanControl;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!TryReadFeatureReport(ReportID, ReportLength, out var data))
            {
                return false;
            }

            InitializeSensorModel(data);

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            return RefreshFeatureReport(ReportID, ReportLength, Update);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates and initializes the Aquastream XT sensor model from a validated feature report.
        /// </summary>
        internal void InitializeSensorModel(byte[] data)
        {
            FirmwareVersion = ReadUInt16LittleEndian(data, 50).ToString();

            // The mode byte describes licensed firmware features and forms part of the user-visible model name.
            var variant = GetVariant(data[33]);

            Name = "Aqua Computer Aquastream XT " + variant;

            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "ExternalFanVRM", SensorNameKey.ExternalFanVrm);
            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "External"      , SensorNameKey.External      );
            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "InternalWater" , SensorNameKey.InternalWater );

            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "ExternalFan", SensorNameKey.ExternalFan);
            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "Pump"       , SensorNameKey.Pump       );

            AddPowerSensor(HardwareSensorID.PowerPrefix + "Pump", SensorNameKey.Pump);

            AddFlowSensor(HardwareSensorID.FlowPrefix + "Pump", SensorNameKey.Pump);

            var externalFanSensor = AddFanSensor(HardwareSensorID.FanPrefix + "ExternalFan", SensorNameKey.ExternalFan);

            AddFanSensor(HardwareSensorID.FanPrefix + "Pump", SensorNameKey.Pump);

            AddDutySensor(HardwareSensorID.DutyPrefix + "ExternalFan", SensorNameKey.ExternalFanControl);

            AddSensor(HardwareSensorID.ClockPrefix + "PumpFrequency"   , SensorNameKey.PumpFrequency   , SensorType.Clock, HardwareUnits.Hertz);
            AddSensor(HardwareSensorID.ClockPrefix + "PumpMaxFrequency", SensorNameKey.PumpMaxFrequency, SensorType.Clock, HardwareUnits.Hertz);

            _externalFanControl = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + "ExternalFan", SensorNameKey.ExternalFanControl, externalFanSensor.ID, ControlType.Fan);

            Update(data);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes update for the aqua computer aquastream XT device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void Update(byte[] data)
        {
            // Aqua Computer stores voltage in ADC ticks and current in a separate signed field. Apply the device
            // scales before deriving pump power.
            SetSensorValue(HardwareSensorID.VoltagePrefix + "ExternalFan", ReadUInt16LittleEndian(data, 7) / 61.0);
            SetSensorValue(HardwareSensorID.VoltagePrefix + "Pump"       , ReadUInt16LittleEndian(data, 9) / 61.0);

            double pumpVoltage    = ReadUInt16LittleEndian(data, 9) / 61.0;
            var    pumpCurrentRaw = ReadInt16LittleEndian(data, 11);

            SetSensorValue(HardwareSensorID.PowerPrefix + "Pump", pumpVoltage * pumpCurrentRaw / 625.0);

            SetSensorValue(HardwareSensorID.TemperaturePrefix + "ExternalFanVRM", ReadUInt16LittleEndian(data, 13) / 100.0);
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "External"      , ReadUInt16LittleEndian(data, 15) / 100.0);
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "InternalWater" , ReadUInt16LittleEndian(data, 17) / 100.0);

            var pumpFrequencyRaw    = ReadInt16LittleEndian(data, 19);

            // These fields contain the period against a 750 kHz reference clock, not the frequency itself.
            var pumpFrequency       = pumpFrequencyRaw == 0 ? null : (double?)750000.0 / pumpFrequencyRaw;
            var pumpMaxFrequencyRaw = ReadUInt16LittleEndian(data, 21);
            var pumpMaxFrequency    = pumpMaxFrequencyRaw == 0 ? null : (double?)750000.0 / pumpMaxFrequencyRaw;

            SetSensorValue(HardwareSensorID.ClockPrefix + "PumpFrequency"   , pumpFrequency                                                      );
            SetSensorValue(HardwareSensorID.FanPrefix + "Pump"              , pumpFrequency.HasValue ? pumpFrequency.Value * 60.0 : (double?)null);
            SetSensorValue(HardwareSensorID.ClockPrefix + "PumpMaxFrequency", pumpMaxFrequency                                                   );

            SetSensorValue(HardwareSensorID.FlowPrefix + "Pump"      , ReadUInt32LittleEndian(data, 23));
            SetSensorValue(HardwareSensorID.FanPrefix + "ExternalFan", ReadUInt32LittleEndian(data, 27));

            double duty = 100.0 / byte.MaxValue * data[31];

            SetSensorValue(HardwareSensorID.DutyPrefix + "ExternalFan", duty);

            _externalFanControl.CurrentDutyPercent = duty;
        }

        /// <summary>
        /// Retrieves variant.
        /// </summary>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns>The requested variant.</returns>
        private static string GetVariant(byte mode)
        {
            // Check the most capable variant first because its mode byte also carries the lower feature bits.
            if ((mode & 0x01) != 0)
            {
                return "Ultra + Internal Flow Sensor";
            }

            if ((mode & 0x04) != 0)
            {
                return "Ultra";
            }

            if ((mode & 0x02) != 0)
            {
                return "Advanced";
            }

            return "Standard";
        }

        #endregion
    }
}
