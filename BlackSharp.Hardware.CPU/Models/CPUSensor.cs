// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Provides the CPU sensor implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class CPUSensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUSensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        internal CPUSensor(string id, string name, SensorType sensorType, string unit)
            : this(id, LocalizedSensorName.FromDefaultText(name), sensorType, unit)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUSensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="id"/> is <see langword="null"/>.
        /// </exception>
        internal CPUSensor(string id, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            ID    = id   ?? throw new ArgumentNullException(nameof(id  ));
            _name = name ?? throw new ArgumentNullException(nameof(name));

            SensorType = sensorType;
            Unit       = unit ?? string.Empty;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private readonly LocalizedSensorName _name;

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
    }
}
