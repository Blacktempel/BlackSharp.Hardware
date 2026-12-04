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
    /// Provides the aqua computer leak shield device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerLeakShieldDevice : AquaComputerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerLeakShieldDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerLeakShieldDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "LeakShield", CoolerProtocol.AquaComputerLeakShield)
        {
            Name = "Aqua Computer LeakShield";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int  ProductID    = 0xF014;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength = 805;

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

            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "1", new LocalizedSensorName(SensorNameKey.TemperatureNumber, 1));
            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "2", new LocalizedSensorName(SensorNameKey.TemperatureNumber, 2));

            AddSensor(HardwareSensorID.PressurePrefix + "Pump"            , SensorNameKey.PumpPressure     , SensorType.Pressure, HardwareUnits.Millibars         );
            AddSensor(HardwareSensorID.PressurePrefix + "System"          , SensorNameKey.Pressure         , SensorType.Pressure, HardwareUnits.Millibars         );
            AddSensor(HardwareSensorID.PressurePrefix + "LeakRate1"       , SensorNameKey.PressureLeakRate1, SensorType.Pressure, HardwareUnits.MillibarsPerMinute);
            AddSensor(HardwareSensorID.PressurePrefix + "LeakRate2"       , SensorNameKey.PressureLeakRate2, SensorType.Pressure, HardwareUnits.MillibarsPerMinute);
            AddSensor(HardwareSensorID.VolumePrefix   + "Air"             , SensorNameKey.AirVolume        , SensorType.Capacity, HardwareUnits.Milliliters       );
            AddSensor(HardwareSensorID.VolumePrefix   + "Water"           , SensorNameKey.WaterVolume      , SensorType.Capacity, HardwareUnits.Milliliters       );
            AddSensor(HardwareSensorID.VolumePrefix   + "Total"           , SensorNameKey.TotalVolume      , SensorType.Capacity, HardwareUnits.Milliliters       );
            AddSensor(HardwareSensorID.FlowPrefix     + "VolumeChange"    , SensorNameKey.VolumeChange     , SensorType.Flow    , HardwareUnits.MillilitersPerHour);
            AddSensor(HardwareSensorID.FlowPrefix     + "LeakageIndicator", SensorNameKey.LeakageIndicator , SensorType.Flow    , HardwareUnits.MillilitersPerHour);

            AddDutySensor(HardwareSensorID.LevelPrefix + "Fill", SensorNameKey.FillLevel);

            Update(data);

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            return RefreshInputReport(ReportLength, Update);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Reads valid value from the underlying device or platform.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="allowZero">The allow zero used by the operation.</param>
        /// <returns>The valid value value read from the underlying device or platform.</returns>
        internal static double? ReadValidValue(byte[] data, int offset, bool allowZero)
        {
            var raw = ReadUInt16BigEndian(data, offset);

            if (raw == 0x7FFF || (!allowZero && raw == 0))
            {
                return null;
            }

            return raw;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes update for the aqua computer leak shield device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void Update(byte[] data)
        {
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "1"               , Scale(ReadValidValue(data, 265, false), 100));
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "2"               , Scale(ReadValidValue(data, 287, false), 100));
            SetSensorValue(HardwareSensorID.PressurePrefix    + "Pump"            , ReadValidValue(data, 289, true)             );
            SetSensorValue(HardwareSensorID.PressurePrefix    + "System"          , ReadValidValue(data, 285, true)             );
            SetSensorValue(HardwareSensorID.PressurePrefix    + "LeakRate1"       , ReadValidValue(data, 305, true)             );
            SetSensorValue(HardwareSensorID.PressurePrefix    + "LeakRate2"       , ReadValidValue(data, 301, true)             );
            SetSensorValue(HardwareSensorID.VolumePrefix      + "Air"             , ReadValidValue(data, 309, true)             );
            SetSensorValue(HardwareSensorID.VolumePrefix      + "Water"           , ReadValidValue(data, 311, true)             );
            SetSensorValue(HardwareSensorID.VolumePrefix      + "Total"           , ReadValidValue(data, 313, true)             );
            SetSensorValue(HardwareSensorID.FlowPrefix        + "VolumeChange"    , ReadValidValue(data, 307, true)             );
            SetSensorValue(HardwareSensorID.FlowPrefix        + "LeakageIndicator", ReadValidValue(data, 303, true)             );
            SetSensorValue(HardwareSensorID.LevelPrefix       + "Fill"            , Scale(ReadValidValue(data,  39, false), 100));
        }

        #endregion
    }
}
