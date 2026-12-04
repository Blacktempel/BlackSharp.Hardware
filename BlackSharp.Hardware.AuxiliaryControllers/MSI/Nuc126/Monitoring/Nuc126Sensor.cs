// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring
{
    /// <summary>
    /// Provides the nuc 126 sensor implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class Nuc126Sensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126Sensor"/> class.
        /// </summary>
        /// <param name="definition">The definition used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="definition"/> is <see langword="null"/>.
        /// </exception>
        internal Nuc126Sensor(Nuc126SensorDefinition definition)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the definition state associated with this instance.
        /// </summary>
        private readonly Nuc126SensorDefinition _definition;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID => _definition.ID;

        /// <inheritdoc/>
        public string Name => _definition.Name;

        /// <inheritdoc/>
        public SensorType SensorType => _definition.SensorType;

        /// <inheritdoc/>
        public double? Value { get; internal set; }

        /// <inheritdoc/>
        public string Unit => _definition.Unit;

        #endregion
    }
}
