// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Network.Models
{
    /// <summary>
    /// Exposes the Atlantic-2 controller's single physical temperature sensor.
    /// </summary>
    internal sealed class AquantiaThermalSensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Creates a sensor with a stable PCI-derived identifier.
        /// </summary>
        /// <param name="id">The sensor identifier.</param>
        public AquantiaThermalSensor(string id)
        {
            ID = id ?? throw new ArgumentNullException(nameof(id));
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name => SensorNameTranslation.GetText(SensorNameKey.Temperature);

        /// <inheritdoc/>
        public SensorType SensorType => SensorType.Temperature;

        /// <inheritdoc/>
        public string Unit => HardwareUnits.Celsius;

        /// <inheritdoc/>
        public double? Value { get; internal set; }

        #endregion
    }
}
