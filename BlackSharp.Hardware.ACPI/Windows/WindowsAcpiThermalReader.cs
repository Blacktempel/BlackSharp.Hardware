// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;

namespace BlackSharp.Hardware.ACPI.Windows
{
    /// <summary>
    /// Reads the current temperature reported by a Windows ACPI thermal zone.
    /// </summary>
    internal static class WindowsAcpiThermalReader
    {
        #region Fields

        /// <summary>
        /// Defines the lowest plausible temperature, in tenths of a kelvin.
        /// </summary>
        private const uint MinimumDecikelvin = 1731;

        /// <summary>
        /// Defines the highest plausible temperature, in tenths of a kelvin.
        /// </summary>
        private const uint MaximumDecikelvin = 4731;

        /// <summary>
        /// Converts tenths of a kelvin to degrees Celsius.
        /// </summary>
        private const double CelsiusOffset = 273.15D;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to read the zone temperature.
        /// </summary>
        /// <param name="driver">The open driver used for the kernel-mode query.</param>
        /// <param name="devicePath">The thermal-zone device-interface path.</param>
        /// <param name="celsius">Receives the temperature in degrees Celsius.</param>
        /// <returns><see langword="true"/> when the zone provided a plausible temperature.</returns>
        public static bool TryReadTemperature(DriverDevice driver, string devicePath, out double celsius)
        {
            celsius = 0D;

            if (driver == null
             || !driver.TryReadAcpiThermalZoneTemperature(devicePath, out var decikelvin, out _))
            {
                return false;
            }

            return TryConvertTemperature(decikelvin, out celsius);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Converts a driver-provided decikelvin reading to Celsius.
        /// </summary>
        /// <param name="decikelvin">The native temperature in tenths of a kelvin.</param>
        /// <param name="celsius">Receives the temperature in degrees Celsius.</param>
        /// <returns><see langword="true"/> when the response contains a plausible temperature.</returns>
        internal static bool TryConvertTemperature(uint decikelvin, out double celsius)
        {
            celsius = 0D;

            if (decikelvin < MinimumDecikelvin || decikelvin > MaximumDecikelvin)
            {
                return false;
            }

            celsius = decikelvin / 10D - CelsiusOffset;

            return true;
        }

        #endregion
    }
}
