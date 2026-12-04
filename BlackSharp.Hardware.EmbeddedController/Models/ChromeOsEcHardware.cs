// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using System.Globalization;

namespace BlackSharp.Hardware.EmbeddedController.Models
{
    /// <summary>
    /// Presents the ChromeOS EC memory-map temperatures and fan speeds as read-only hardware sensors.
    /// </summary>
    internal sealed class ChromeOsEcHardware : IHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes sensors from the first successful EC memory-map snapshot.
        /// </summary>
        /// <param name="access">The read-only EC sensor access implementation.</param>
        /// <param name="mainboard">The detected mainboard identity.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle settings.</param>
        /// <param name="initialData">The first 32-byte sensor memory map.</param>
        public ChromeOsEcHardware(
            IChromeOsEcAccess access,
            MainboardIdentity mainboard,
            SensorLifecycleOptions sensorLifecycleOptions,
            byte[] initialData)
        {
            _access    = access    ?? throw new ArgumentNullException(nameof(access));
            _mainboard = mainboard ?? throw new ArgumentNullException(nameof(mainboard));
            _sensors   = new SensorLifecycleCollection(sensorLifecycleOptions);

            Synchronize(initialData);
        }

        #endregion

        #region Fields

        /// <summary>
        /// The number of temperature sensors in the primary EC memory-map bank.
        /// </summary>
        private const int PrimaryTemperatureCount = 16;

        /// <summary>
        /// The total number of temperature sensors in both EC memory-map banks.
        /// </summary>
        private const int TemperatureCount        = ChromeOsEcConstants.TemperatureSensorCount;

        /// <summary>
        /// The first fan-speed byte in the EC memory map.
        /// </summary>
        private const int FanOffset               = 0x10;

        /// <summary>
        /// The maximum number of two-byte fan-speed values.
        /// </summary>
        private const int FanCount                = 4;

        /// <summary>
        /// Stores the EC transport used for sensor-memory and sensor-name queries.
        /// </summary>
        private readonly IChromeOsEcAccess _access;

        /// <summary>
        /// Stores firmware-provided names or localized fallback names by sensor index.
        /// </summary>
        private readonly Dictionary<int, string> _temperatureNames = new();

        /// <summary>
        /// Stores the detected mainboard identity.
        /// </summary>
        private readonly MainboardIdentity _mainboard;

        /// <summary>
        /// Maintains stable sensor instances across refresh cycles.
        /// </summary>
        private readonly SensorLifecycleCollection _sensors;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID => HardwareIDUtilities.CombineSegments(HardwareIDSegments.EmbeddedController, "chromeos-ec");

        /// <inheritdoc/>
        public string Name => string.IsNullOrWhiteSpace(_mainboard.ProductName) ? "ChromeOS EC" : _mainboard.ProductName;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.EmbeddedController;

        /// <inheritdoc/>
        public string Manufacturer => _mainboard.Manufacturer;

        /// <inheritdoc/>
        public string Model => "ChromeOS EC";

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            try
            {
                if (_access.TryReadSensorMemoryMap(out var data))
                {
                    Synchronize(data);
                }
            }
            catch
            {
                // A temporarily unavailable EC must not remove the previously published sensors.
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Decodes one complete memory-map snapshot and updates stable sensor instances.
        /// </summary>
        /// <param name="data">The 32-byte EC sensor memory map.</param>
        private void Synchronize(byte[] data)
        {
            if (data == null || data.Length != ChromeOsEcConstants.SensorMemoryMapLength)
            {
                throw new ArgumentException("The ChromeOS EC sensor memory map must contain 32 bytes.", nameof(data));
            }

            var readings = new List<ISensor>();

            for (int index = 0; index < TemperatureCount; ++index)
            {
                var offset = index < PrimaryTemperatureCount ? index : 0x18 + index - PrimaryTemperatureCount;
                var raw    = data[offset];

                // 0xFC through 0xFF are protocol status values, not temperatures.
                if (raw >= 0xFC)
                {
                    continue;
                }

                readings.Add(new MainboardSensorReading
                {
                    SensorID   = HardwareIDUtilities.CombineSegments(ID, "temperature", index.ToString(CultureInfo.InvariantCulture)),
                    SensorType = MainboardSensorType.Temperature,
                    Name       = GetTemperatureName(index),
                    Register   = (ushort)offset,
                    RawValue   = raw,
                    Value      = raw - 73,
                    Unit       = HardwareUnits.Celsius,
                });
            }

            for (int index = 0; index < FanCount; ++index)
            {
                var offset = FanOffset + index * 2;
                var raw    = (ushort)(data[offset] | (data[offset + 1] << 8));

                if (raw == 0xFFFF)
                {
                    continue;
                }

                readings.Add(new MainboardSensorReading
                {
                    SensorID   = HardwareIDUtilities.CombineSegments(ID, "fan", index.ToString(CultureInfo.InvariantCulture)),
                    SensorType = MainboardSensorType.Fan,
                    Name       = SensorNameTranslation.GetText(SensorNameKey.FanNumber, index + 1),
                    Register   = (ushort)offset,
                    RawValue   = raw,
                    Value      = raw == 0xFFFE ? 0 : raw,
                    Unit       = HardwareUnits.RevolutionsPerMinute,
                });
            }

            _sensors.Synchronize(readings);
        }

        /// <summary>
        /// Gets a stable firmware name, falling back to a translated numbered sensor name.
        /// </summary>
        /// <param name="index">The temperature-sensor index.</param>
        /// <returns>The sensor name.</returns>
        private string GetTemperatureName(int index)
        {
            if (_temperatureNames.TryGetValue(index, out var name))
            {
                return name;
            }

            try
            {
                if (_access.TryReadTemperatureSensorName((uint)index, out name)
                 && !string.IsNullOrWhiteSpace(name))
                {
                    _temperatureNames.Add(index, name);
                    return name;
                }
            }
            catch
            {
                // Name lookup is optional; the numeric slot remains usable for monitoring.
            }

            name = SensorNameTranslation.GetText(SensorNameKey.TemperatureNumber, index + 1);

            _temperatureNames.Add(index, name);

            return name;
        }

        #endregion
    }
}
