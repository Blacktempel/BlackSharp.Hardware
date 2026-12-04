// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Chipset.Sensors
{
    /// <summary>
    /// Represents a localized chipset measurement.
    /// </summary>
    public sealed class ChipsetSensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes one chipset sensor.
        /// </summary>
        /// <param name="id">The stable sensor identifier.</param>
        /// <param name="name">The localized sensor name.</param>
        /// <param name="type">The sensor type.</param>
        /// <param name="unit">The measurement unit.</param>
        internal ChipsetSensor(string id, SensorNameKey name, SensorType type, string unit)
        {
            ID         = id ?? throw new ArgumentNullException(nameof(id));
            _name      = new LocalizedSensorName(name);
            SensorType = type;
            Unit       = unit ?? string.Empty;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Resolves the name for the current UI culture.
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
