// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.AquaComputer
{
    /// <summary>
    /// Provides a base implementation for aqua computer device.
    /// </summary>
    internal abstract class AquaComputerDevice : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        protected AquaComputerDevice(
            HIDDevice device,
            CoolerHardwareProviderOptions options,
            string model,
            CoolerProtocol protocol)
            : base(device, options, "Aqua Computer", model, protocol)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed vendor ID value used by this component.
        /// </summary>
        public const int VendorID = 0x0C70;

        #endregion

        #region Protected

        /// <summary>
        /// Refreshes report.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="update">The update used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="reader"/> is <see langword="null"/>.
        /// </exception>
        protected bool RefreshReport(ReportReader reader, Action<byte[]> update)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            if (update == null)
            {
                throw new ArgumentNullException(nameof(update));
            }

            if (!reader(out var data))
            {
                ClearSensorValues();

                return false;
            }

            update(data);

            return true;
        }

        /// <summary>
        /// Refreshes input report.
        /// </summary>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="update">The update used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected bool RefreshInputReport(int length, Action<byte[]> update)
        {
            return RefreshReport((out byte[] data) => TryReadInputReport(length, out data), update);
        }

        /// <summary>
        /// Refreshes feature report.
        /// </summary>
        /// <param name="reportID">The report identifier.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="update">The update used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected bool RefreshFeatureReport(byte reportID, int length, Action<byte[]> update)
        {
            return RefreshReport((out byte[] data) => TryReadFeatureReport(reportID, length, out data), update);
        }

        /// <summary>
        /// Attempts to read input report.
        /// </summary>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryReadInputReport(int length, out byte[] data)
        {
            return TryReadInput(length, out data);
        }

        /// <summary>
        /// Attempts to read feature report.
        /// </summary>
        /// <param name="reportID">The report identifier.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected bool TryReadFeatureReport(byte reportID, int length, out byte[] data)
        {
            return TryReadFeature(reportID, length, out data);
        }

        /// <summary>
        /// Converts big endian.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The converted big endian value.</returns>
        protected static double? ConvertBigEndian(byte[] data, int index)
        {
            if (data == null || index < 0 || index + 1 >= data.Length)
            {
                return null;
            }

            if (data[index] == sbyte.MaxValue)
            {
                return null;
            }

            return ReadUInt16BigEndian(data, index);
        }

        /// <summary>
        /// Processes scale for the aqua computer device component.
        /// </summary>
        /// <param name="value">The value to use for scale.</param>
        /// <param name="divisor">The divisor used by the operation.</param>
        /// <returns>The value produced by scale.</returns>
        protected static double? Scale(double? value, double divisor)
        {
            if (!value.HasValue)
            {
                return null;
            }

            return value.Value / divisor;
        }

        /// <summary>
        /// Updates fan sensor values.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="voltageOffset">The voltage offset used by the operation.</param>
        /// <param name="currentOffset">The current offset used by the operation.</param>
        /// <param name="powerOffset">The power offset used by the operation.</param>
        /// <param name="speedOffset">The speed offset used by the operation.</param>
        protected void SetFanSensorValues(
            byte[] data,
            int fanIndex,
            int voltageOffset,
            int currentOffset,
            int powerOffset,
            int speedOffset)
        {
            SetSensorValue(HardwareSensorID.VoltagePrefix + "Fan" + fanIndex, Scale(ConvertBigEndian(data, voltageOffset),  100));
            SetSensorValue(HardwareSensorID.CurrentPrefix + "Fan" + fanIndex, Scale(ConvertBigEndian(data, currentOffset), 1000));
            SetSensorValue(HardwareSensorID.PowerPrefix   + "Fan" + fanIndex, Scale(ConvertBigEndian(data, powerOffset  ),  100));
            SetSensorValue(HardwareSensorID.FanPrefix     + "Fan" + fanIndex,       ConvertBigEndian(data, speedOffset  )       );
        }

        /// <summary>
        /// Adds flow sensor.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by add flow sensor.</returns>
        protected CoolerSensor AddFlowSensor(string localID, LocalizedSensorName name)
        {
            return AddSensor(localID, name, SensorType.Flow, HardwareUnits.LitersPerMinute);
        }

        /// <summary>
        /// Adds fan sensor.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by add fan sensor.</returns>
        protected CoolerSensor AddFanSensor(string localID, LocalizedSensorName name)
        {
            return AddSensor(localID, name, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);
        }

        /// <summary>
        /// Adds temperature sensor.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by add temperature sensor.</returns>
        protected CoolerSensor AddTemperatureSensor(string localID, LocalizedSensorName name)
        {
            return AddSensor(localID, name, SensorType.Temperature, HardwareUnits.Celsius);
        }

        /// <summary>
        /// Adds voltage sensor.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by add voltage sensor.</returns>
        protected CoolerSensor AddVoltageSensor(string localID, LocalizedSensorName name)
        {
            return AddSensor(localID, name, SensorType.Voltage, HardwareUnits.Volts);
        }

        /// <summary>
        /// Adds current sensor.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by add current sensor.</returns>
        protected CoolerSensor AddCurrentSensor(string localID, LocalizedSensorName name)
        {
            return AddSensor(localID, name, SensorType.Current, HardwareUnits.Amperes);
        }

        /// <summary>
        /// Adds power sensor.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by add power sensor.</returns>
        protected CoolerSensor AddPowerSensor(string localID, LocalizedSensorName name)
        {
            return AddSensor(localID, name, SensorType.Power, HardwareUnits.Watts);
        }

        /// <summary>
        /// Adds duty sensor.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by add duty sensor.</returns>
        protected CoolerSensor AddDutySensor(string localID, LocalizedSensorName name)
        {
            return AddSensor(localID, name, SensorType.Level, HardwareUnits.Percent);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents the callback used to process report reader.
        /// </summary>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected delegate bool ReportReader(out byte[] data);

        #endregion
    }
}
