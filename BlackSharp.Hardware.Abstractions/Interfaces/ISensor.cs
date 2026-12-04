// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for sensor operations.
    /// </summary>
    public interface ISensor
    {
        #region Properties

        /// <summary>
        /// Gets the stable identifier associated with this instance.
        /// </summary>
        string ID { get; }

        /// <summary>
        /// Gets the name.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets the sensor type.
        /// </summary>
        SensorType SensorType { get; }

        /// <summary>
        /// Gets the value.
        /// </summary>
        double? Value { get; }

        /// <summary>
        /// Gets the unit.
        /// </summary>
        string Unit { get; }

        #endregion
    }
}
