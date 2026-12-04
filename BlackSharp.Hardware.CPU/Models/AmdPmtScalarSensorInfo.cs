// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Describes one version-specific scalar sensor in an AMD PM table.
    /// </summary>
    internal sealed class AmdPmtScalarSensorInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a scalar PMT sensor descriptor.
        /// </summary>
        /// <param name="id">The stable sensor identifier within the PM table.</param>
        /// <param name="tableIndex">The index of the float in the PM table.</param>
        /// <param name="name">The localized sensor name.</param>
        /// <param name="sensorType">The sensor measurement type.</param>
        /// <param name="unit">The measurement unit.</param>
        /// <param name="multiplier">The factor that converts the PMT value to the measurement unit.</param>
        internal AmdPmtScalarSensorInfo(string id, int tableIndex, LocalizedSensorName name, SensorType sensorType, string unit, double multiplier = 1.0)
        {
            ID         = id;
            TableIndex = tableIndex;
            Name       = name;
            SensorType = sensorType;
            Unit       = unit;
            Multiplier = multiplier;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the stable sensor identifier within the PM table.
        /// </summary>
        internal string ID { get; }

        /// <summary>
        /// Gets the zero-based float index in the PM table.
        /// </summary>
        internal int TableIndex { get; }

        /// <summary>
        /// Gets the localized sensor name.
        /// </summary>
        internal LocalizedSensorName Name { get; }

        /// <summary>
        /// Gets the sensor measurement type.
        /// </summary>
        internal SensorType SensorType { get; }

        /// <summary>
        /// Gets the measurement unit.
        /// </summary>
        internal string Unit { get; }

        /// <summary>
        /// Gets the factor that converts the PMT value to the measurement unit.
        /// </summary>
        internal double Multiplier { get; }

        #endregion
    }
}
