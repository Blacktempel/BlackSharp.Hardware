// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;
using System.Globalization;

namespace BlackSharp.Hardware.Cooler.Protocols.AquaComputer
{
    /// <summary>
    /// Provides a base implementation for aqua computer farbwerk device.
    /// </summary>
    internal abstract class AquaComputerFarbwerkDeviceBase : AquaComputerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerFarbwerkDeviceBase"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        /// <param name="headerSize">The header size used by the operation.</param>
        /// <param name="colorDataOffset">The color data offset used by the operation.</param>
        protected AquaComputerFarbwerkDeviceBase(
            HIDDevice device,
            CoolerHardwareProviderOptions options,
            string model,
            string name,
            CoolerProtocol protocol,
            int headerSize,
            int colorDataOffset)
            : base(device, options, model, protocol)
        {
            Name             = name;
            _headerSize      = headerSize;
            _colorDataOffset = colorDataOffset;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength = 140;

        /// <summary>
        /// Defines the byte offset used to locate color data offset in the native payload.
        /// </summary>
        private readonly int _colorDataOffset;

        /// <summary>
        /// Defines the expected size of header size.
        /// </summary>
        private readonly int _headerSize;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!TryReadReport(out var data))
            {
                return false;
            }

            FirmwareVersion = ReadUInt16BigEndian(data, 21).ToString();

            InitializeSensorModel(data);

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            return RefreshReport(TryReadReport, Update);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates and initializes the Farbwerk sensor model from a validated input report.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        internal void InitializeSensorModel(byte[] data)
        {
            AddSensors();
            Update(data);
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds sensors.
        /// </summary>
        private void AddSensors()
        {
            for (int sensorIndex = 1; sensorIndex <= 4; ++sensorIndex)
            {
                AddTemperatureSensor(
                    HardwareSensorID.TemperaturePrefix + sensorIndex,
                    new LocalizedSensorName(SensorNameKey.TemperatureNumber, sensorIndex));
            }

            var channels = new[] { "Red", "Green", "Blue" };

            for (int controllerIndex = 1; controllerIndex <= 4; ++controllerIndex)
            {
                foreach (var channel in channels)
                {
                    AddSensor(HardwareSensorID.Level(HardwareIDUtilities.CombineSegments("Controller" + controllerIndex.ToString(CultureInfo.InvariantCulture), channel.ToString(CultureInfo.InvariantCulture))), new LocalizedSensorName(SensorNameKey.ControllerChannelName, controllerIndex, channel), SensorType.Level, HardwareUnits.Percent);
                }
            }
        }

        /// <summary>
        /// Updates colors.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        private void SetColors(byte[] data, int offset)
        {
            var channels = new[] { "Red", "Green", "Blue" };

            // Decode the RGB intensity triplet for each lighting controller in report order.
            for (int controllerIndex = 1; controllerIndex <= 4; ++controllerIndex)
            {
                // Advance through the three color components belonging to the current controller.
                foreach (var channel in channels)
                {
                    var rawValue = ReadUInt16BigEndian(data, offset);

                    SetSensorValue(
                        HardwareSensorID.Level(HardwareIDUtilities.CombineSegments("Controller" + controllerIndex.ToString(CultureInfo.InvariantCulture), channel.ToString(CultureInfo.InvariantCulture))),
                        rawValue / 81.9);

                    offset += 2;
                }
            }
        }

        /// <summary>
        /// Updates temperatures.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        private void SetTemperatures(byte[] data, int offset)
        {
            // Decode all four temperature probes and preserve the firmware's unavailable sentinel.
            for (int sensorIndex = 1; sensorIndex <= 4; ++sensorIndex)
            {
                var rawValue = ReadUInt16BigEndian(data, offset);

                SetSensorValue(
                    HardwareSensorID.TemperaturePrefix + sensorIndex,
                    rawValue == short.MaxValue
                        ? (double?)null
                        : rawValue / 100.0);

                offset += 2;
            }
        }

        /// <summary>
        /// Attempts to read report.
        /// </summary>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadReport(out byte[] data)
        {
            return TryReadInputReport(ReportLength, out data) && data[0] == 0x01;
        }

        /// <summary>
        /// Processes update for the aqua computer farbwerk device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        private void Update(byte[] data)
        {
            SetTemperatures(data, _headerSize + 20);

            SetColors(data, _headerSize + _colorDataOffset);
        }

        #endregion
    }
}
