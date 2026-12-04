// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Memory.Hardware
{
    /// <summary>
    /// Provides the shared sensor lifecycle and refresh behavior for memory hardware.
    /// </summary>
    /// <typeparam name="TSnapshot">The snapshot type produced by the hardware reader.</typeparam>
    public abstract class MemoryHardwareBase<TSnapshot> : IHardware, IHardwareRefreshStatus
        where TSnapshot : class
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryHardwareBase{TSnapshot}"/> class.
        /// </summary>
        /// <param name="sensorLifecycleOptions">The options controlling sensor lifecycle behavior.</param>
        protected MemoryHardwareBase(SensorLifecycleOptions sensorLifecycleOptions)
        {
            _sensors = new SensorLifecycleCollection(sensorLifecycleOptions);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection _sensors;

        /// <summary>
        /// Stores sensor candidates and is reused between refreshes.
        /// </summary>
        private readonly List<ISensor>              _sensorCandidates = new();

        /// <summary>
        /// Stores the finite sensor set by stable suffix so only values change between refreshes.
        /// </summary>
        private readonly Dictionary<string, MemorySensor> _sensorCache = new(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Properties

        /// <inheritdoc />
        public abstract string ID { get; }

        /// <inheritdoc />
        public abstract string Name { get; }

        /// <inheritdoc />
        public HardwareType HardwareType => HardwareType.Memory;

        /// <inheritdoc />
        public string Manufacturer => string.Empty;

        /// <inheritdoc />
        public string Model => string.Empty;

        /// <inheritdoc />
        public string SerialNumber => string.Empty;

        /// <inheritdoc />
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc />
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc />
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc />
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <inheritdoc />
        public bool LastRefreshSucceeded { get; private set; }

        /// <inheritdoc />
        public DateTime? LastRefreshUtc { get; private set; }

        /// <summary>
        /// Gets the most recent snapshot returned by the hardware reader.
        /// </summary>
        protected TSnapshot CurrentSnapshot { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc />
        public void Refresh()
        {
            try
            {
                CurrentSnapshot      = ReadSnapshot();
                LastRefreshSucceeded = CurrentSnapshot != null && HasAnyData(CurrentSnapshot);
                LastRefreshUtc       = DateTime.UtcNow;

                if (CurrentSnapshot == null)
                {
                    _sensors.MarkAllMissing();

                    return;
                }

                _sensorCandidates.Clear();

                AddSensors(CurrentSnapshot, _sensorCandidates);

                _sensors.Synchronize(_sensorCandidates);
            }
            catch
            {
                LastRefreshSucceeded = false;

                _sensors.MarkAllMissing();
            }
        }

        #endregion

        #region Protected

        /// <summary>
        /// Adds a memory sensor candidate for the current refresh operation.
        /// </summary>
        /// <param name="sensors">The collection receiving the sensor.</param>
        /// <param name="suffix">The suffix appended to the hardware identifier.</param>
        /// <param name="name">The display name of the sensor.</param>
        /// <param name="sensorType">The sensor type.</param>
        /// <param name="value">The current sensor value.</param>
        /// <param name="unit">The sensor value unit.</param>
        protected void AddSensor(
            ICollection<ISensor> sensors,
            string suffix,
            LocalizedSensorName name,
            SensorType sensorType,
            double? value,
            string unit)
        {
            if (!_sensorCache.TryGetValue(suffix, out var sensor))
            {
                sensor = new MemorySensor(HardwareIDUtilities.CombineSegments(ID, suffix), name, sensorType, value, unit);

                _sensorCache.Add(suffix, sensor);
            }
            else
            {
                sensor.Update(name, sensorType, value, unit);
            }

            sensors.Add(sensor);
        }

        /// <summary>
        /// Adds sensors represented by the supplied snapshot.
        /// </summary>
        /// <param name="snapshot">The snapshot to convert.</param>
        /// <param name="sensors">The collection receiving the sensors.</param>
        protected abstract void AddSensors(TSnapshot snapshot, ICollection<ISensor> sensors);

        /// <summary>
        /// Determines whether a snapshot contains usable memory data.
        /// </summary>
        /// <param name="snapshot">The snapshot to inspect.</param>
        /// <returns><see langword="true"/> when the snapshot contains usable data; otherwise, <see langword="false"/>.</returns>
        protected abstract bool HasAnyData(TSnapshot snapshot);

        /// <summary>
        /// Reads the current memory hardware snapshot.
        /// </summary>
        /// <returns>The current snapshot, or <see langword="null"/> when it cannot be read.</returns>
        protected abstract TSnapshot ReadSnapshot();

        #endregion
    }
}
