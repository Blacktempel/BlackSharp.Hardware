// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the aqua computer octo device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerOctoDevice : AquaComputerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerOctoDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerOctoDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "Octo", CoolerProtocol.AquaComputerOcto)
        {
            Name = "Aqua Computer OCTO";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int  ProductID    = 0xF011;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength = 1025;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            // A complete initial report confirms the protocol and supplies firmware plus all channel values.
            if (!TryReadInputReport(ReportLength, out var data))
            {
                return false;
            }

            FirmwareVersion = ConvertBigEndian(data, 13).GetValueOrDefault().ToString();

            for (int i = 1; i <= 4; ++i)
            {
                AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + i, new LocalizedSensorName(SensorNameKey.TemperatureNumber, i));
            }

            AddVoltageSensor(HardwareSensorID.VoltagePrefix + "Input", SensorNameKey.Input);

            // Register the complete telemetry set for each of the eight OCTO fan outputs.
            for (int i = 1; i <= 8; ++i)
            {
                var name = new LocalizedSensorName(SensorNameKey.FanNumber, i);

                AddFanSensor(HardwareSensorID.FanPrefix + "Fan" + i, name);

                AddVoltageSensor(HardwareSensorID.VoltagePrefix + "Fan" + i, name);

                AddCurrentSensor(HardwareSensorID.CurrentPrefix + "Fan" + i, name);

                AddPowerSensor(HardwareSensorID.PowerPrefix + "Fan" + i, name);
            }

            // Seed the registered topology from the same report instead of performing a second device read.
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
        /// Processes update for the aqua computer octo device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void Update(byte[] data)
        {
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "1"    , Scale(ConvertBigEndian(data,  61), 100));
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "2"    , Scale(ConvertBigEndian(data,  63), 100));
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "3"    , Scale(ConvertBigEndian(data,  65), 100));
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "4"    , Scale(ConvertBigEndian(data,  67), 100));
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "Input", Scale(ConvertBigEndian(data, 117), 100));

            SetFanSensorValues(data, 1, 127, 129, 131, 133);
            SetFanSensorValues(data, 2, 140, 142, 144, 146);
            SetFanSensorValues(data, 3, 153, 155, 157, 159);
            SetFanSensorValues(data, 4, 166, 168, 170, 172);
            SetFanSensorValues(data, 5, 179, 181, 183, 185);
            SetFanSensorValues(data, 6, 192, 194, 196, 198);
            SetFanSensorValues(data, 7, 205, 207, 209, 211);
            SetFanSensorValues(data, 8, 218, 220, 222, 224);
        }

        #endregion
    }
}
