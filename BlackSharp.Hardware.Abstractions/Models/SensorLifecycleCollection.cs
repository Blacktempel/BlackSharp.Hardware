// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions.Models
{
    /// <summary>
    /// Provides the sensor lifecycle collection implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SensorLifecycleCollection
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SensorLifecycleCollection"/> class.
        /// </summary>
        public SensorLifecycleCollection()
            : this(null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SensorLifecycleCollection"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public SensorLifecycleCollection(SensorLifecycleOptions options)
        {
            options ??= new SensorLifecycleOptions();

            _missingValueRemovalThreshold = SensorLifecycleOptions.NormalizeMissingValueRemovalThreshold(options.MissingValueRemovalThreshold);
            _missingValueStaleThreshold   = SensorLifecycleOptions.NormalizeMissingValueStaleThreshold  (options.MissingValueStaleThreshold);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known entries entries used by this component.
        /// </summary>
        private readonly Dictionary<string, SensorEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Compares entries in their stable display order using a reusable comparer.
        /// </summary>
        private static readonly Comparison<SensorEntry>  s_entryDisplayOrderComparison = CompareEntryDisplayOrder;

        /// <summary>
        /// Stores sensor identifiers seen during the current synchronization pass.
        /// </summary>
        private readonly HashSet<string>                 _seenSensorIDs = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Stores hidden sensor identifiers pending removal during synchronization.
        /// </summary>
        private readonly List<string>                    _hiddenSensorIDs = new();

        /// <summary>
        /// Stores visible entries while their stable display order is rebuilt.
        /// </summary>
        private readonly List<SensorEntry>               _orderedEntries = new();

        /// <summary>
        /// Stores the missing value removal threshold state associated with this instance.
        /// </summary>
        private readonly int                             _missingValueRemovalThreshold;

        /// <summary>
        /// Stores the configured number of missing readings before stale marking.
        /// </summary>
        private readonly int                             _missingValueStaleThreshold;

        private readonly List<ISensor>                   _sensors = new();

        /// <summary>
        /// Stores the next sequence state associated with this instance.
        /// </summary>
        private long _nextSequence;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the sensors associated with this instance.
        /// </summary>
        public IReadOnlyList<ISensor> Sensors => _sensors;

        #endregion

        #region Public

        /// <summary>
        /// Processes clear for the sensor lifecycle collection component.
        /// </summary>
        public void Clear()
        {
            _entries        .Clear();
            _sensors        .Clear();
            _seenSensorIDs  .Clear();
            _hiddenSensorIDs.Clear();
            _orderedEntries .Clear();
        }

        /// <summary>
        /// Processes mark all missing for the sensor lifecycle collection component.
        /// </summary>
        public void MarkAllMissing()
        {
            Synchronize(Array.Empty<ISensor>());
        }

        /// <summary>
        /// Processes synchronize for the sensor lifecycle collection component.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        public void Synchronize(IEnumerable<ISensor> sensors)
        {
            Synchronize(sensors, null);
        }

        /// <summary>
        /// Processes synchronize for the sensor lifecycle collection component.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        /// <param name="getSensorID">The get sensor identifier.</param>
        public void Synchronize(IEnumerable<ISensor> sensors, Func<ISensor, string> getSensorID)
        {
            Synchronize(sensors, getSensorID, null);
        }

        /// <summary>
        /// Synchronizes sensor readings and preserves the lifecycle state of skipped readings.
        /// </summary>
        /// <param name="sensors">The sensor candidates for the current refresh.</param>
        /// <param name="getSensorID">An optional selector for the sensor ID.</param>
        /// <param name="skippedSensorIDs">The sensor IDs whose missing readings should not count toward removal.</param>
        public void Synchronize(IEnumerable<ISensor> sensors, Func<ISensor, string> getSensorID, ISet<string> skippedSensorIDs)
        {
            sensors ??= Array.Empty<ISensor>();

            _seenSensorIDs.Clear();

            int displayOrder = 0;

            // Reuse lifecycle entries by sensor ID and update their display order to match the latest discovery snapshot.
            foreach (var sensor in sensors)
            {
                if (sensor == null)
                {
                    continue;
                }

                var sensorID = getSensorID?.Invoke(sensor) ?? sensor.ID;

                if (string.IsNullOrWhiteSpace(sensorID)
                 || !_seenSensorIDs.Add(sensorID))
                {
                    continue;
                }

                if (!_entries.TryGetValue(sensorID, out var entry))
                {
                    entry = new SensorEntry(sensorID, _nextSequence++, _missingValueStaleThreshold);

                    _entries.Add(sensorID, entry);
                }

                entry.UpdateMetadata(sensor);

                entry.DisplayOrder = displayOrder++;

                if (SensorValue.IsValid(sensor.Value))
                {
                    entry.MarkAvailable(sensor.Value);
                }
                else if (skippedSensorIDs?.Contains(sensorID) != true)
                {
                    entry.MarkMissing(_missingValueRemovalThreshold, _missingValueStaleThreshold);
                }
            }

            foreach (var entry in _entries.Values)
            {
                if (!_seenSensorIDs.Contains(entry.Sensor.ID) && skippedSensorIDs?.Contains(entry.Sensor.ID) != true)
                {
                    entry.MarkMissing(_missingValueRemovalThreshold, _missingValueStaleThreshold);
                }
            }

            RemoveHiddenEntries();

            RebuildVisibleSensors();
        }

        #endregion

        #region Private

        /// <summary>
        /// Compares lifecycle entries by display order and then creation sequence.
        /// </summary>
        private static int CompareEntryDisplayOrder(SensorEntry left, SensorEntry right)
        {
            var result = left.DisplayOrder.CompareTo(right.DisplayOrder);

            return result != 0
                 ? result
                 : left.Sequence.CompareTo(right.Sequence);
        }

        /// <summary>
        /// Processes rebuild visible sensors for the sensor lifecycle collection component.
        /// </summary>
        private void RebuildVisibleSensors()
        {
            _sensors.Clear();
            _orderedEntries.Clear();

            foreach (var entry in _entries.Values)
            {
                if (entry.IsVisible)
                {
                    _orderedEntries.Add(entry);
                }
            }

            _orderedEntries.Sort(s_entryDisplayOrderComparison);

            foreach (var entry in _orderedEntries)
            {
                _sensors.Add(entry.Sensor);
            }
        }

        /// <summary>
        /// Removes hidden entries.
        /// </summary>
        private void RemoveHiddenEntries()
        {
            _hiddenSensorIDs.Clear();

            foreach (var item in _entries)
            {
                if (!item.Value.IsVisible)
                {
                    _hiddenSensorIDs.Add(item.Key);
                }
            }

            foreach (var sensorID in _hiddenSensorIDs)
            {
                _entries.Remove(sensorID);
            }

            _hiddenSensorIDs.Clear();
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the lifecycle sensor implementation used by the hardware monitoring system.
        /// </summary>
        sealed class LifecycleSensor : ISensor, ISensorLifecycleState
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="LifecycleSensor"/> class.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="staleAfterMissingValues">The number of missed readings before stale marking.</param>
            public LifecycleSensor(string id, int staleAfterMissingValues)
            {
                ID                      = id;
                StaleAfterMissingValues = staleAfterMissingValues;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the metadata source state associated with this instance.
            /// </summary>
            private ISensor _metadataSource;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public string Name => _metadataSource?.Name ?? string.Empty;

            /// <inheritdoc/>
            public SensorType SensorType { get; set; }

            /// <inheritdoc/>
            public double? Value { get; set; }

            /// <inheritdoc/>
            public bool IsStale { get; set; }

            /// <inheritdoc/>
            public double? LastValidValue { get; set; }

            /// <inheritdoc/>
            public int StaleAfterMissingValues { get; }

            /// <inheritdoc/>
            public string Unit { get; set; } = string.Empty;

            #endregion

            #region Public

            /// <summary>
            /// Updates metadata.
            /// </summary>
            /// <param name="sensor">The sensor used by the operation.</param>
            public void UpdateMetadata(ISensor sensor)
            {
                _metadataSource = sensor;
                SensorType      = sensor.SensorType;
                Unit            = sensor.Unit ?? string.Empty;
            }

            #endregion
        }

        /// <summary>
        /// Provides the sensor entry implementation used by the hardware monitoring system.
        /// </summary>
        sealed class SensorEntry
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="SensorEntry"/> class.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="sequence">The sequence used by the operation.</param>
            /// <param name="staleAfterMissingValues">The number of missed readings before stale marking.</param>
            public SensorEntry(string id, long sequence, int staleAfterMissingValues)
            {
                Sensor       = new LifecycleSensor(id, staleAfterMissingValues);
                Sequence     = sequence;
                DisplayOrder = int.MaxValue;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the display order.
            /// </summary>
            public int DisplayOrder { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether this instance has published value.
            /// </summary>
            public bool HasPublishedValue { get; private set; }

            /// <summary>
            /// Gets or sets a value indicating whether the visible condition is present.
            /// </summary>
            public bool IsVisible { get; private set; }

            /// <summary>
            /// Gets or sets the missing value count.
            /// </summary>
            public int MissingValueCount { get; private set; }

            /// <summary>
            /// Gets the sensor.
            /// </summary>
            public LifecycleSensor Sensor { get; }

            /// <summary>
            /// Gets the sequence.
            /// </summary>
            public long Sequence { get; }

            #endregion

            #region Public

            /// <summary>
            /// Processes mark available for the sensor entry component.
            /// </summary>
            /// <param name="value">The value to use for mark available.</param>
            public void MarkAvailable(double? value)
            {
                HasPublishedValue     = true;
                IsVisible             = true;
                MissingValueCount     = 0;
                Sensor.Value          = value;
                Sensor.LastValidValue = value;
                Sensor.IsStale        = false;
            }

            /// <summary>
            /// Processes mark missing for the sensor entry component.
            /// </summary>
            /// <param name="missingValueRemovalThreshold">
            /// The missing value removal threshold used by the operation.
            /// </param>
            /// <param name="missingValueStaleThreshold">The missing value stale threshold used by the operation.</param>
            public void MarkMissing(int missingValueRemovalThreshold, int missingValueStaleThreshold)
            {
                Sensor.Value = null;

                if (!HasPublishedValue)
                {
                    IsVisible = false;

                    return;
                }

                if (MissingValueCount < int.MaxValue)
                {
                    ++MissingValueCount;
                }

                Sensor.IsStale = missingValueStaleThreshold > 0
                              && MissingValueCount >= missingValueStaleThreshold;

                IsVisible = missingValueRemovalThreshold == 0
                         || MissingValueCount < missingValueRemovalThreshold;
            }

            /// <summary>
            /// Updates metadata.
            /// </summary>
            /// <param name="sensor">The sensor used by the operation.</param>
            public void UpdateMetadata(ISensor sensor)
            {
                Sensor.UpdateMetadata(sensor);
            }

            #endregion
        }

        #endregion
    }
}
