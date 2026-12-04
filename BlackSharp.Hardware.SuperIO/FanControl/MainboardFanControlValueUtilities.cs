// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.FanControl
{
    /// <summary>
    /// Provides reusable operations for mainboard fan control value.
    /// </summary>
    internal static class MainboardFanControlValueUtilities
    {
        #region Public

        /// <summary>
        /// Formats raw duty percentage.
        /// </summary>
        /// <param name="rawDuty">The raw duty used by the operation.</param>
        /// <returns>The formatted raw duty percentage text.</returns>
        public static string FormatRawDutyPercentage(byte rawDuty)
        {
            return $"{ToPercentage(rawDuty):0.#}%";
        }

        /// <summary>
        /// Processes from percentage for the mainboard fan control value component.
        /// </summary>
        /// <param name="percentage">The percentage used by the operation.</param>
        /// <returns>The value produced by from percentage.</returns>
        public static byte FromPercentage(double percentage)
        {
            return (byte)Math.Round(percentage * byte.MaxValue / 100.0);
        }

        /// <summary>
        /// Processes to percentage for the mainboard fan control value component.
        /// </summary>
        /// <param name="rawDuty">The raw duty used by the operation.</param>
        /// <returns>The value produced by to percentage.</returns>
        public static double ToPercentage(byte rawDuty)
        {
            return rawDuty * 100.0 / byte.MaxValue;
        }

        #endregion
    }
}
