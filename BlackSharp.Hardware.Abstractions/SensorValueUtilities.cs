// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Provides common validation for sensor values.
    /// </summary>
    public static class SensorValueUtilities
    {
        #region Public

        /// <summary>
        /// Converts non-finite floating-point values to an absent sensor value.
        /// </summary>
        /// <param name="value">The value to normalize.</param>
        /// <returns>The finite value, or <see langword="null"/> when the value is not finite.</returns>
        public static double? NormalizeFinite(double? value)
        {
            return SensorValue.IsValid(value)
                 ? value
                 : null;
        }

        /// <summary>
        /// Normalizes a percentage sensor value to the inclusive range from zero to one hundred.
        /// </summary>
        /// <param name="value">The percentage value to normalize.</param>
        /// <returns>
        /// The normalized percentage, or <see langword="null"/> when the value is absent,
        /// non-finite, or negative.
        /// </returns>
        public static double? NormalizePercentage(double? value)
        {
            value = NormalizeFinite(value);

            if (!value.HasValue || value.Value < 0)
            {
                return null;
            }

            return value.Value > 100
                 ? 100
                 : value;
        }

        #endregion
    }
}
