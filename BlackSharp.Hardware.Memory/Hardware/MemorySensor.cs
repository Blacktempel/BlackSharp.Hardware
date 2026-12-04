// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Memory.Hardware
{
    /// <summary>
    /// Provides the memory sensor implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class MemorySensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemorySensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="value">The value to use for memory sensor.</param>
        /// <param name="unit">The unit used by the operation.</param>
        public MemorySensor(string id, string name, SensorType sensorType, double? value, string unit)
            : this(id, LocalizedSensorName.FromDefaultText(name), sensorType, value, unit)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemorySensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="value">The value to use for memory sensor.</param>
        /// <param name="unit">The unit used by the operation.</param>
        public MemorySensor(string id, LocalizedSensorName name, SensorType sensorType, double? value, string unit)
        {
            ID    = id   ?? string.Empty;

            Update(name, sensorType, value, unit);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private LocalizedSensorName _name;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name => _name.Text;

        /// <inheritdoc/>
        public SensorType SensorType { get; private set; }

        /// <inheritdoc/>
        public double? Value { get; internal set; }

        /// <inheritdoc/>
        public string Unit { get; private set; }

        #endregion

        #region Internal

        /// <summary>
        /// Updates the mutable reading and metadata of a cached sensor.
        /// </summary>
        internal void Update(LocalizedSensorName name, SensorType sensorType, double? value, string unit)
        {
            _name      = name ?? LocalizedSensorName.FromDefaultText(string.Empty);
            SensorType = sensorType;
            Value      = value;
            Unit       = unit ?? string.Empty;
        }

        #endregion
    }
}
