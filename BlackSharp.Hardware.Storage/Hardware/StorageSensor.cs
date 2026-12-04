// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Storage.Hardware
{
    /// <summary>
    /// Provides the storage sensor implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class StorageSensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageSensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        internal StorageSensor(string id, string name, SensorType sensorType, string unit)
            : this(id, LocalizedSensorName.FromDefaultText(name), sensorType, unit)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageSensor"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        internal StorageSensor(string id, LocalizedSensorName name, SensorType sensorType, string unit)
            : this(id, name, null, sensorType, unit)
        {
        }

        /// <summary>
        /// Initializes a sensor with an optional Storage Spaces label key.
        /// </summary>
        /// <param name="id">The stable sensor identifier.</param>
        /// <param name="name">The fallback sensor name.</param>
        /// <param name="nameKey">The Storage Spaces label key, if applicable.</param>
        /// <param name="sensorType">The sensor type.</param>
        /// <param name="unit">The sensor unit.</param>
        private StorageSensor(string id, LocalizedSensorName name, StorageSpacesTextKey? nameKey,
            SensorType sensorType, string unit)
        {
            ID         = id ?? string.Empty;
            _name      = name ?? LocalizedSensorName.FromDefaultText(string.Empty);
            _nameKey   = nameKey;
            SensorType = sensorType;
            Unit       = unit ?? string.Empty;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private readonly LocalizedSensorName _name;

        /// <summary>
        /// Stores the optional Storage Spaces label key.
        /// </summary>
        private readonly StorageSpacesTextKey? _nameKey;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name => _nameKey.HasValue ? StorageSpacesTextTranslation.GetText(_nameKey.Value) : _name.Text;

        /// <inheritdoc/>
        public SensorType SensorType { get; }

        /// <inheritdoc/>
        public string Unit { get; }

        /// <inheritdoc/>
        public double? Value { get; internal set; }

        #endregion

        #region Internal

        /// <summary>
        /// Creates a sensor whose name follows the current resource culture.
        /// </summary>
        /// <param name="id">The stable sensor identifier.</param>
        /// <param name="nameKey">The localized Storage Spaces label key.</param>
        /// <param name="sensorType">The sensor type.</param>
        /// <param name="unit">The sensor unit.</param>
        /// <param name="value">The initial sensor value.</param>
        /// <returns>The sensor with a culture-aware name.</returns>
        internal static StorageSensor CreateLocalized(string id, StorageSpacesTextKey nameKey,
            SensorType sensorType, string unit, double? value)
        {
            return new StorageSensor(id, null, nameKey, sensorType, unit) { Value = value };
        }

        #endregion
    }
}
