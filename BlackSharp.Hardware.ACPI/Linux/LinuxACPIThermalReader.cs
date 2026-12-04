// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace BlackSharp.Hardware.ACPI.Linux
{
    /// <summary>
    /// Reads ACPI thermal-zone temperatures from the Linux thermal class.
    /// </summary>
    internal static class LinuxACPIThermalReader
    {
        #region Fields

        /// <summary>
        /// Rejects temperatures below minus 100 degrees Celsius.
        /// </summary>
        private const long MinimumMillidegreesCelsius = -100000;

        /// <summary>
        /// Rejects temperatures above 200 degrees Celsius.
        /// </summary>
        private const long MaximumMillidegreesCelsius = 200000;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to read the current temperature of an ACPI thermal zone.
        /// </summary>
        /// <param name="zonePath">The thermal-zone directory.</param>
        /// <param name="celsius">Receives a plausible temperature in degrees Celsius.</param>
        /// <returns><see langword="true"/> when the zone provided a valid current reading.</returns>
        public static bool TryReadTemperature(string zonePath, out double celsius)
        {
            celsius = 0D;

            try
            {
                var text = File.ReadAllText(Path.Combine(zonePath, "temp")).Trim();

                if (!long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var millidegrees)
                 || millidegrees < MinimumMillidegreesCelsius
                 || millidegrees > MaximumMillidegreesCelsius)
                {
                    return false;
                }

                celsius = millidegrees / 1000D;

                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return false;
            }
        }

        #endregion
    }
}
