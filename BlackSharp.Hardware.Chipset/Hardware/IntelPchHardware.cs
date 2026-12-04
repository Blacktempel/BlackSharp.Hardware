// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Chipset.Sensors;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Chipset.Hardware
{
    /// <summary>
    /// Exposes an independently identified Intel PCH thermal sensor.
    /// </summary>
    public sealed class IntelPchHardware : IHardware, IHardwareRefreshStatus
    {
        #region Constructor

        /// <summary>
        /// Initializes a PCH temperature source.
        /// </summary>
        /// <param name="id">The stable hardware identifier.</param>
        /// <param name="model">The PCI identity or Linux thermal-zone model.</param>
        /// <param name="temperatureSource">The source of PCH temperature readings.</param>
        internal IntelPchHardware(string id, string model, IIntelPchTemperatureSource temperatureSource)
        {
            ID    = id ?? throw new ArgumentNullException(nameof(id));
            Model = model ?? string.Empty;

            _temperatureSource = temperatureSource ?? throw new ArgumentNullException(nameof(temperatureSource));
            _sensors           = new SensorLifecycleCollection();
            _temperature       = new ChipsetSensor(
                HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Sensor, HardwareSensorID.Temperature(nameof(SensorNameKey.Pch))),
                SensorNameKey.Pch,
                SensorType.Temperature,
                HardwareUnits.Celsius);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Supplies samples for the PCH temperature sensor.
        /// </summary>
        private readonly IIntelPchTemperatureSource _temperatureSource;

        /// <summary>
        /// Maintains sensor visibility across transient failures.
        /// </summary>
        private readonly SensorLifecycleCollection _sensors;

        /// <summary>
        /// Stores the current PCH temperature measurement.
        /// </summary>
        private readonly ChipsetSensor _temperature;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name => "Intel PCH";

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Chipset;

        /// <inheritdoc/>
        public string Manufacturer => "Intel";

        /// <inheritdoc/>
        public string Model { get; }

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

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            _temperature.Value = _temperatureSource.ReadTemperature();

            LastRefreshSucceeded = _temperature.Value.HasValue;

            _sensors.Synchronize(new ISensor[] { _temperature });
        }

        #endregion
    }
}
