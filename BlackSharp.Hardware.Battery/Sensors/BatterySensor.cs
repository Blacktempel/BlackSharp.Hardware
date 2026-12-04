// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Battery.Sensors
{
    /// <summary>
    /// Provides the battery sensor implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class BatterySensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="BatterySensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        internal BatterySensor(string id, string name, SensorType sensorType, string unit)
            : this(id, LocalizedSensorName.FromDefaultText(name), sensorType, unit)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BatterySensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is invalid.</exception>
        internal BatterySensor(string id, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            ID = string.IsNullOrWhiteSpace(id)
                ? throw new ArgumentException("The sensor ID must not be empty.", nameof(id))
                : id;

            _name = name ?? LocalizedSensorName.FromDefaultText(string.Empty);

            SensorType = sensorType;
            Unit       = unit ?? string.Empty;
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
        public SensorType SensorType { get; }

        /// <inheritdoc/>
        public double? Value { get; internal set; }

        /// <inheritdoc/>
        public string Unit { get; }

        #endregion

        #region Internal

        /// <summary>
        /// Updates name.
        /// </summary>
        /// <param name="nameKey">The name key used by the operation.</param>
        internal void SetName(SensorNameKey nameKey)
        {
            _name = new LocalizedSensorName(nameKey);
        }

        #endregion
    }
}
