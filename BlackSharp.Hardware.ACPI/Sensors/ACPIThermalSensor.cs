// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.ACPI.Sensors
{
    /// <summary>
    /// Exposes the current temperature of an ACPI thermal zone.
    /// </summary>
    internal sealed class ACPIThermalSensor : ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes a temperature sensor with a stable identifier.
        /// </summary>
        /// <param name="id">The sensor identifier.</param>
        public ACPIThermalSensor(string id)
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
