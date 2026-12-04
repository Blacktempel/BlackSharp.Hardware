// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.GPU.Sensors
{
    /// <summary>
    /// Provides the GPU sensor implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPUSensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUSensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        internal GPUSensor(string id, string name, SensorType sensorType, string unit)
            : this(id, LocalizedSensorName.FromDefaultText(name), sensorType, unit)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUSensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        internal GPUSensor(string id, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            ID    = id   ?? string.Empty;
            _name = name ?? LocalizedSensorName.FromDefaultText(string.Empty);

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
            set => _name = LocalizedSensorName.FromDefaultText(value);
        }

        /// <inheritdoc/>
        public SensorType SensorType { get; }

        /// <inheritdoc/>
        public string Unit { get; }

        /// <inheritdoc/>
        public double? Value { get; set; }

        #endregion
    }
}
