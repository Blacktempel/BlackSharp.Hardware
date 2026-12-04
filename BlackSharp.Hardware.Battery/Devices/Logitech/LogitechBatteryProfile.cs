// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Battery.Devices.Logitech
{
    /// <summary>
    /// Interpolates a battery model's voltage calibration into a state-of-charge percentage.
    /// </summary>
    internal sealed class LogitechBatteryProfile
    {
        #region Constructor

        /// <summary>
        /// Initializes a profile with separate discharge and charging calibration points.
        /// </summary>
        /// <param name="name">The diagnostic model identifier.</param>
        /// <param name="discharging">The voltage-to-percentage discharge calibration.</param>
        /// <param name="charging">The voltage-to-percentage charging calibration.</param>
        internal LogitechBatteryProfile(string name, IEnumerable<KeyValuePair<double, double>> discharging, IEnumerable<KeyValuePair<double, double>> charging)
        {
            Name         = name;
            _discharging = Normalize(discharging);
            _charging    = Normalize(charging);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores discharge calibration points in ascending voltage order.
        /// </summary>
        private readonly KeyValuePair<double, double>[] _discharging;

        /// <summary>
        /// Stores charging calibration points in ascending voltage order.
        /// </summary>
        private readonly KeyValuePair<double, double>[] _charging;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the diagnostic model identifier used in reports.
        /// </summary>
        internal string Name { get; }

        #endregion

        #region Internal

        /// <summary>
        /// Estimates state of charge from a valid single-cell voltage.
        /// </summary>
        /// <param name="millivolts">The measured cell voltage.</param>
        /// <param name="charging">Whether the battery is actively charging.</param>
        /// <param name="fullyCharged">Whether the device explicitly reports charge completion.</param>
        /// <returns>The estimated percentage, or <see langword="null"/> for an invalid measurement.</returns>
        internal double? Estimate(uint millivolts, bool charging, bool fullyCharged)
        {
            // Accept single-cell voltage measurements from 2500 to 5000 millivolts.
            if (millivolts < 2500 || millivolts > 5000)
            {
                return null;
            }

            if (fullyCharged)
            {
                return 100;
            }

            var curve = charging && _charging.Length != 0 ? _charging : _discharging;

            if (curve.Length == 0)
            {
                return null;
            }

            var percentage = Interpolate(curve, millivolts);

            // Cap active charging estimates at 99 percent; explicit completion reports produce 100 percent.
            return Math.Round(Math.Max(0, Math.Min(charging ? 99 : 100, percentage)), 1);
        }

        #endregion

        #region Private

        /// <summary>
        /// Interpolates adjacent calibration points, clamping measurements outside the calibrated range.
        /// </summary>
        /// <param name="curve">The sorted calibration points.</param>
        /// <param name="voltage">The measured voltage in millivolts.</param>
        /// <returns>The interpolated state of charge.</returns>
        private static double Interpolate(KeyValuePair<double, double>[] curve, double voltage)
        {
            if (voltage <= curve[0].Key)
            {
                return curve[0].Value;
            }

            // Locate the first upper bound; duplicate voltages were combined when the profile was loaded.
            for (int index = 1; index < curve.Length; ++index)
            {
                var upper = curve[index];

                if (voltage <= upper.Key)
                {
                    var lower = curve[index - 1];

                    return lower.Value + (upper.Value - lower.Value) * (voltage - lower.Key) / (upper.Key - lower.Key);
                }
            }

            return curve[curve.Length - 1].Value;
        }

        /// <summary>
        /// Combines repeated ADC voltages and suppresses small reversals caused by calibration noise.
        /// </summary>
        /// <param name="points">The original calibration points.</param>
        /// <returns>Finite, monotonically increasing calibration points.</returns>
        private static KeyValuePair<double, double>[] Normalize(IEnumerable<KeyValuePair<double, double>> points)
        {
            var result = new List<KeyValuePair<double, double>>();
            double minimum = 0;

            // Measurement tables can contain repeated voltages and small backwards steps in discharged energy.
            foreach (var group in points
                .Where(point => point.Key > 0 && !double.IsInfinity(point.Key)
                             && !double.IsNaN(point.Value) && !double.IsInfinity(point.Value))
                .GroupBy(point => point.Key).OrderBy(group => group.Key))
            {
                var percentage = Math.Max(minimum, Math.Min(100, group.Average(point => point.Value)));

                result.Add(new KeyValuePair<double, double>(group.Key, percentage));
                minimum = percentage;
            }

            return result.ToArray();
        }

        #endregion
    }
}
