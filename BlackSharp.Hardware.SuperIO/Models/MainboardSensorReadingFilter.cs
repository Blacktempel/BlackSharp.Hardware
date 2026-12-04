// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.SuperIO.Models
{
    /// <summary>
    /// Filters mainboard sensor readings according to the shared sensor-value validity rules.
    /// </summary>
    public static class MainboardSensorReadingFilter
    {
        #region Public

        /// <summary>
        /// Returns only readings with a finite value. The original list is returned when all readings are available.
        /// </summary>
        /// <param name="readings">The readings to filter.</param>
        /// <returns>The original list or a filtered list containing only available readings.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="readings"/> is <see langword="null"/>.</exception>
        public static IReadOnlyList<MainboardSensorReading> GetAvailableReadings(
            IReadOnlyList<MainboardSensorReading> readings)
        {
            if (readings == null)
            {
                throw new ArgumentNullException(nameof(readings));
            }

            List<MainboardSensorReading> availableReadings = null;

            // Avoid allocating when every reading is valid. Once an invalid value appears, copy the
            // valid prefix and collect only valid readings from that point onward.
            for (int i = 0; i < readings.Count; ++i)
            {
                var reading = readings[i];

                if (SensorValue.IsValid(reading.Value))
                {
                    availableReadings?.Add(reading);
                    continue;
                }

                if (availableReadings == null)
                {
                    availableReadings = new List<MainboardSensorReading>(readings.Count);

                    for (int existingIndex = 0; existingIndex < i; ++existingIndex)
                    {
                        availableReadings.Add(readings[existingIndex]);
                    }
                }
            }

            return availableReadings ?? readings;
        }

        #endregion
    }
}
