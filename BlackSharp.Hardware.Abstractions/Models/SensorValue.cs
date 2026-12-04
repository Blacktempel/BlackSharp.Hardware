// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Models
{
    /// <summary>
    /// Provides validation for optional sensor values.
    /// </summary>
    public static class SensorValue
    {
        #region Public

        /// <summary>
        /// Determines whether a sensor value is present and finite.
        /// </summary>
        /// <param name="value">The optional sensor value.</param>
        /// <returns>
        /// <see langword="true"/> when the value is present and finite;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsValid(double? value)
        {
            return value.HasValue
                && !double.IsNaN(value.Value)
                && !double.IsInfinity(value.Value);
        }

        #endregion
    }
}
