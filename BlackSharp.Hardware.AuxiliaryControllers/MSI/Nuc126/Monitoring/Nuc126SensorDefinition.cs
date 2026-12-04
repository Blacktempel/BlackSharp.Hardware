// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring
{
    /// <summary>
    /// Provides the nuc 126 sensor definition implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class Nuc126SensorDefinition
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126SensorDefinition"/> class.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        public Nuc126SensorDefinition(Nuc126SensorSource source, int index, string name, SensorType sensorType, string unit)
            : this(source, index, LocalizedSensorName.FromDefaultText(name), sensorType, unit)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126SensorDefinition"/> class.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="index"/> is outside the supported range.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="name"/> is <see langword="null"/>.
        /// </exception>
        public Nuc126SensorDefinition(
            Nuc126SensorSource source,
            int index,
            LocalizedSensorName name,
            SensorType sensorType,
            string unit)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            Source = source;
            Index  = index;

            _name = name ?? throw new ArgumentNullException(nameof(name));

            SensorType = sensorType;

            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private readonly LocalizedSensorName _name;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the source.
        /// </summary>
        public Nuc126SensorSource Source { get; }

        /// <summary>
        /// Gets the index.
        /// </summary>
        public int Index { get; }

        /// <summary>
        /// Gets the stable identifier associated with this instance.
        /// </summary>
        public string ID => Source switch
        {
            Nuc126SensorSource.Voltage     => $"NUC126.V{Index}",
            Nuc126SensorSource.Temperature => $"NUC126.T{Index}",
            Nuc126SensorSource.Fan         => $"NUC126.FAN{Index}",
            Nuc126SensorSource.WaterFlow   => $"NUC126.FLOW{Index}",
            _                              => $"NUC126.SENSOR{Index}",
        };

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name => _name.Text;

        /// <summary>
        /// Gets the sensor type.
        /// </summary>
        public SensorType SensorType { get; }

        /// <summary>
        /// Gets the unit.
        /// </summary>
        public string Unit { get; }

        #endregion
    }
}
