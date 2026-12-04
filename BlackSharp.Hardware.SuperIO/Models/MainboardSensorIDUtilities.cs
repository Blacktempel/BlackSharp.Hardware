// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Interfaces;
using System.Globalization;

namespace BlackSharp.Hardware.SuperIO.Models
{
    /// <summary>
    /// Provides stable fallback IDs for mainboard sensor readings.
    /// </summary>
    public static class MainboardSensorIDUtilities
    {
        #region Public

        /// <summary>
        /// Returns an existing sensor ID or creates one from its source, chip, type, register, and name.
        /// </summary>
        /// <param name="sensor">The sensor.</param>
        /// <param name="source">The source category.</param>
        /// <param name="chipIndex">The mainboard chip index.</param>
        /// <returns>The existing or generated sensor ID.</returns>
        public static string GetOrCreateID(ISensor sensor, string source, uint chipIndex)
        {
            if (sensor == null)
            {
                return string.Empty;
            }

            if (sensor is MainboardSensorReading reading
             && string.IsNullOrWhiteSpace(sensor.ID))
            {
                return HardwareIDUtilities.CombineSegments(
                    source ?? string.Empty,
                    chipIndex.ToString(CultureInfo.InvariantCulture),
                    sensor.SensorType.ToString(),
                    reading.Register.ToString("X4", CultureInfo.InvariantCulture),
                    sensor.Name);
            }

            return sensor.ID;
        }

        #endregion
    }
}
