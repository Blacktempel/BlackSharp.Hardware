// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.PowerMonitor.Models
{
    /// <summary>
    /// Provides the power monitor sensor implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class PowerMonitorSensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PowerMonitorSensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        internal PowerMonitorSensor(string id, string name, SensorType sensorType, string unit)
            : this(id, LocalizedSensorName.FromDefaultText(name), sensorType, unit)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PowerMonitorSensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="id"/> is <see langword="null"/>.
        /// </exception>
        internal PowerMonitorSensor(string id, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            ID    = id   ?? throw new ArgumentNullException(nameof(id  ));
            _name = name ?? throw new ArgumentNullException(nameof(name));

            SensorType = sensorType;
            Unit       = unit ?? string.Empty;
        }

        #endregion

        #region Fields

        private LocalizedSensorName _name;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name
        {
            get => _name.Text;
            internal set => _name = LocalizedSensorName.FromDefaultText(value);
        }

        /// <summary>
        /// Gets or sets the localized sensor name associated with this instance.
        /// </summary>
        internal LocalizedSensorName LocalizedName
        {
            get => _name;
            set => _name = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <inheritdoc/>
        public SensorType SensorType { get; internal set; }

        /// <inheritdoc/>
        public double? Value { get; internal set; }

        /// <inheritdoc/>
        public string Unit { get; internal set; }

        #endregion
    }
}
