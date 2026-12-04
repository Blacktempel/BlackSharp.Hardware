// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Models
{
    /// <summary>
    /// Specifies configuration used by the sensor lifecycle component.
    /// </summary>
    public sealed class SensorLifecycleOptions
    {
        #region Fields

        /// <summary>
        /// Default threshold count of missing sensor values that triggers removal of a sensor.
        /// </summary>
        public const int DefaultMissingSensorValueRemovalThreshold = 50;

        /// <summary>
        /// Default threshold count of missing sensor values that marks a sensor as stale.
        /// </summary>
        public const int DefaultMissingSensorValueStaleThreshold = 5;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the number of consecutive missing values before a published sensor is removed.
        /// </summary>
        /// <remarks>
        /// Use zero only when sensor identifiers come from a stable, finite set; dynamically generated identifiers can
        /// otherwise cause the collection to grow for the lifetime of its hardware instance.
        /// </remarks>
        public int MissingValueRemovalThreshold { get; set; } = DefaultMissingSensorValueRemovalThreshold;

        /// <summary>
        /// Gets or sets the number of consecutive missing values before a published sensor becomes stale.
        /// </summary>
        /// <remarks>Zero disables stale marking while retaining the last valid reading.</remarks>
        public int MissingValueStaleThreshold { get; set; } = DefaultMissingSensorValueStaleThreshold;

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the sensor lifecycle component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public SensorLifecycleOptions Clone()
        {
            return new SensorLifecycleOptions
            {
                MissingValueRemovalThreshold = MissingValueRemovalThreshold,
                MissingValueStaleThreshold   = MissingValueStaleThreshold,
            };
        }

        /// <summary>
        /// Normalizes missing value removal threshold.
        /// </summary>
        /// <param name="value">The value to use for normalize missing value removal threshold.</param>
        /// <returns>The normalized missing value removal threshold value.</returns>
        public static int NormalizeMissingValueRemovalThreshold(int value)
        {
            return NormalizeThreshold(value);
        }

        /// <summary>
        /// Normalizes the stale threshold for missing sensor values.
        /// </summary>
        /// <param name="value">The configured missing-value stale threshold.</param>
        /// <returns>The normalized missing-value stale threshold.</returns>
        public static int NormalizeMissingValueStaleThreshold(int value)
        {
            return NormalizeThreshold(value);
        }

        #endregion

        #region Private

        /// <summary>
        /// Normalizes the threshold value to ensure it is not negative.
        /// </summary>
        /// <param name="value">The threshold value to normalize.</param>
        /// <returns>The normalized threshold value.</returns>
        private static int NormalizeThreshold(int value)
        {
            return value < 0 ? 0 : value;
        }

        #endregion
    }
}
