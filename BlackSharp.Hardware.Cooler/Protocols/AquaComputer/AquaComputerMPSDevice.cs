// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the aqua computer MPS device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerMPSDevice : AquaComputerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerMPSDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerMPSDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "MPS", CoolerProtocol.AquaComputerMPS)
        {
            Name = "Aqua Computer MPS";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int   ProductID    = 0xF003;

        /// <summary>
        /// Defines the fixed report ID value used by this component.
        /// </summary>
        private const byte ReportID     = 0x02;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int  ReportLength = 64;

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
        /// Creates and initializes the MPS sensor model from a validated feature report.
        /// </summary>
        internal void InitializeSensorModel(byte[] data)
        {
            FirmwareVersion = ReadUInt16LittleEndian(data, 3).ToString();

            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "External"     , SensorNameKey.External     );
            AddTemperatureSensor(HardwareSensorID.TemperaturePrefix + "InternalWater", SensorNameKey.InternalWater);

            AddFlowSensor(HardwareSensorID.FlowPrefix + "Pump", SensorNameKey.Pump);

            Update(data);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes update for the aqua computer MPS device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void Update(byte[] data)
        {
            SetSensorValue(HardwareSensorID.FlowPrefix + "Pump", ReadUInt16LittleEndian(data, 35) / 10.0);

            var external = ReadUInt16LittleEndian(data, 43);

            SetSensorValue(HardwareSensorID.TemperaturePrefix + "External"     , external != short.MaxValue ? external / 100.0 : (double?)null);
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "InternalWater", ReadUInt16LittleEndian(data, 45) / 100.0                     );
        }

        #endregion
    }
}
