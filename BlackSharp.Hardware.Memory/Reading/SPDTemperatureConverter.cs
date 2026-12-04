// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Extracts and decodes temperature fields from DIMM thermal sensor registers.
    /// </summary>
    internal static class SPDTemperatureConverter
    {
        #region Public

        /// <summary>
        /// Converts a signed 13-bit temperature field to degrees Celsius.
        /// </summary>
        /// <param name="rawTemperature">The temperature field after the register's non-temperature bits have been cleared.</param>
        /// <returns>The temperature in degrees Celsius.</returns>
        public static double ConvertTemperature(ushort rawTemperature)
        {
            if ((rawTemperature & 0x1000) != 0)
            {
                rawTemperature = (ushort)(rawTemperature & ~0x1000);

                return rawTemperature * 0.0625 - 256;
            }

            return rawTemperature * 0.0625;
        }

        /// <summary>
        /// Clears the three status bits and bit zero from a DDR3 thermal sensor register.
        /// </summary>
        /// <param name="rawTemperature">The 16-bit thermal sensor register value.</param>
        /// <returns>The masked temperature field, including its sign bit.</returns>
        public static ushort StripDDR3StatusBits(ushort rawTemperature)
        {
            return (ushort)(rawTemperature & 0x1FFE);
        }

        /// <summary>
        /// Removes the three alarm bits from a DDR4 TSOD reading and preserves the signed temperature.
        /// </summary>
        /// <param name="rawTemperature">The 16-bit TSOD register value.</param>
        /// <returns>The encoded 13-bit temperature field, including its sign bit.</returns>
        public static ushort StripDDR4StatusBits(ushort rawTemperature)
        {
            return (ushort)(rawTemperature & 0x1FFF);
        }

        #endregion
    }
}
