// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the aqua computer quadro device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerQuadroDevice : AquaComputerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerQuadroDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerQuadroDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "Quadro", CoolerProtocol.AquaComputerQuadro)
        {
            Name = "Aqua Computer QUADRO";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int  ProductID    = 0xF00D;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength = 210;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            // The first complete report supplies firmware identity and safe initial values for every channel.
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

            AddFlowSensor(HardwareSensorID.FlowPrefix + "Flow", SensorNameKey.Flow);

            // Register voltage, current, power and speed telemetry for each QUADRO fan output.
            for (int i = 1; i <= 4; ++i)
            {
                var name = new LocalizedSensorName(SensorNameKey.FanNumber, i);

                AddVoltageSensor(HardwareSensorID.VoltagePrefix + "Fan" + i, name);

                AddCurrentSensor(HardwareSensorID.CurrentPrefix + "Fan" + i, name);

                AddPowerSensor(HardwareSensorID.PowerPrefix + "Fan" + i, name);

                AddFanSensor(HardwareSensorID.FanPrefix + "Fan" + i, name);
            }

            // Populate the newly registered sensors from the same report used during discovery.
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
        /// Processes update for the aqua computer quadro device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void Update(byte[] data)
        {
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "1"    , Scale(ConvertBigEndian(data,  52), 100));
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "2"    , Scale(ConvertBigEndian(data,  54), 100));
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "3"    , Scale(ConvertBigEndian(data,  56), 100));
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "4"    , Scale(ConvertBigEndian(data,  58), 100));
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "Input", Scale(ConvertBigEndian(data, 108), 100));
            SetSensorValue(HardwareSensorID.FlowPrefix        + "Flow" , Scale(ConvertBigEndian(data, 110),  10));

            SetFanSensorValues(data, 1, 114, 116, 118, 120);
            SetFanSensorValues(data, 2, 127, 129, 131, 133);
            SetFanSensorValues(data, 3, 140, 142, 144, 146);
            SetFanSensorValues(data, 4, 153, 155, 157, 159);
        }

        #endregion
    }
}
