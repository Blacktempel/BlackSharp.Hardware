// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory PMIC telemetry data implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryPMICTelemetryData
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryPMICTelemetryData"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="value">The value to use for memory PMIC telemetry data.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="selector">The selector used by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        public MemoryPMICTelemetryData(
            string name,
            SensorType sensorType,
            double value,
            string unit,
            ushort address,
            ushort register,
            byte? selector,
            byte rawValue,
            string source)
            : this(
                LocalizedSensorName.FromDefaultText(name),
                sensorType,
                value,
                unit,
                address,
                register,
                selector,
                rawValue,
                source)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryPMICTelemetryData"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="value">The value to use for memory PMIC telemetry data.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="selector">The selector used by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        public MemoryPMICTelemetryData(
            LocalizedSensorName name,
            SensorType sensorType,
            double value,
            string unit,
            ushort address,
            ushort register,
            byte? selector,
            byte rawValue,
            string source)
        {
            _name      = name ?? LocalizedSensorName.FromDefaultText(string.Empty);
            SensorType = sensorType;
            Value      = value;
            Unit       = unit ?? string.Empty;
            Address    = address;
            Register   = register;
            Selector   = selector;
            RawValue   = rawValue;
            Source     = source ?? string.Empty;
        }

        #endregion

        #region Fields

        private readonly LocalizedSensorName _name;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name => _name.Text;

        /// <summary>
        /// Gets the sensor type.
        /// </summary>
        public SensorType SensorType { get; }

        /// <summary>
        /// Gets the value.
        /// </summary>
        public double Value { get; }

        /// <summary>
        /// Gets the unit.
        /// </summary>
        public string Unit { get; }

        /// <summary>
        /// Gets the address.
        /// </summary>
        public ushort Address { get; }

        /// <summary>
        /// Gets the register.
        /// </summary>
        public ushort Register { get; }

        /// <summary>
        /// Gets the selector.
        /// </summary>
        public byte? Selector { get; }

        /// <summary>
        /// Gets the raw value.
        /// </summary>
        public byte RawValue { get; }

        /// <summary>
        /// Gets the source.
        /// </summary>
        public string Source { get; }

        /// <summary>
        /// Gets the localized name.
        /// </summary>
        internal LocalizedSensorName LocalizedName => _name;

        #endregion
    }
}
