// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.PSU.Models
{
    /// <summary>
    /// Represents measured PSU efficiency data at low-line and high-line input voltage.
    /// </summary>
    internal sealed class PSUEfficiencyProfile
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PSUEfficiencyProfile"/> class.
        /// </summary>
        /// <param name="lowLinePoints">The measurements captured at 115 volts.</param>
        /// <param name="highLinePoints">The measurements captured at 230 volts.</param>
        public PSUEfficiencyProfile(
            PSUEfficiencyPoint[] lowLinePoints,
            PSUEfficiencyPoint[] highLinePoints)
            : this(
                Math.Min(
                    GetLastOutputPower(lowLinePoints),
                    GetLastOutputPower(highLinePoints)),
                lowLinePoints,
                highLinePoints)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PSUEfficiencyProfile"/> class.
        /// </summary>
        /// <param name="maximumOutputPower">The nominal maximum DC output power in watts.</param>
        /// <param name="lowLinePoints">The measurements captured at 115 volts.</param>
        /// <param name="highLinePoints">The measurements captured at 230 volts.</param>
        public PSUEfficiencyProfile(
            double maximumOutputPower,
            PSUEfficiencyPoint[] lowLinePoints,
            PSUEfficiencyPoint[] highLinePoints)
        {
            ValidatePoints(lowLinePoints , nameof(lowLinePoints ));
            ValidatePoints(highLinePoints, nameof(highLinePoints));

            if (!IsFinitePositive(maximumOutputPower))
            {
                throw new ArgumentOutOfRangeException(nameof(maximumOutputPower));
            }

            _lowLinePoints      = (PSUEfficiencyPoint[])lowLinePoints .Clone();
            _highLinePoints     = (PSUEfficiencyPoint[])highLinePoints.Clone();

            _maximumOutputPower = maximumOutputPower;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the nominal high-line measurement voltage.
        /// </summary>
        private const double HighLineVoltage = 230.0;

        /// <summary>
        /// Defines the nominal low-line measurement voltage.
        /// </summary>
        private const double LowLineVoltage  = 115.0;

        /// <summary>
        /// Stores the high-line measurements associated with this instance.
        /// </summary>
        private readonly PSUEfficiencyPoint[] _highLinePoints;

        /// <summary>
        /// Stores the low-line measurements associated with this instance.
        /// </summary>
        private readonly PSUEfficiencyPoint[] _lowLinePoints;

        /// <summary>
        /// Stores the nominal maximum output power associated with this instance.
        /// </summary>
        private readonly double _maximumOutputPower;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to calculate input power by interpolating measured conversion losses.
        /// </summary>
        /// <param name="inputVoltage">The measured AC input voltage in volts.</param>
        /// <param name="outputPower">The measured DC output power in watts.</param>
        /// <param name="inputPower">When this method returns, contains the estimated AC input power.</param>
        /// <returns><see langword="true"/> when the value was calculated; otherwise, <see langword="false"/>.</returns>
        public bool TryCalculateInputPower(double inputVoltage, double outputPower, out double inputPower)
        {
            inputPower = 0.0;

            if (!IsFinitePositive(inputVoltage)
             || !IsFinitePositive(outputPower)
             || outputPower > _maximumOutputPower
             || !TryInterpolateLoss(_lowLinePoints, outputPower, out var lowLineLoss)
             || !TryInterpolateLoss(_highLinePoints, outputPower, out var highLineLoss))
            {
                return false;
            }

            double voltageFactor = (inputVoltage - LowLineVoltage) / (HighLineVoltage - LowLineVoltage);
            voltageFactor = Math.Max(0.0, Math.Min(1.0, voltageFactor));

            double lossPower = lowLineLoss + (highLineLoss - lowLineLoss) * voltageFactor;

            inputPower = outputPower + lossPower;

            return IsFinitePositive(inputPower) && inputPower >= outputPower;
        }

        #endregion

        #region Private

        /// <summary>
        /// Gets the last output-power value from a measurement series.
        /// </summary>
        /// <param name="points">The measurement points.</param>
        /// <returns>The last measured output power, or zero when the series is unavailable.</returns>
        private static double GetLastOutputPower(PSUEfficiencyPoint[] points)
        {
            return points == null || points.Length == 0
                 ? 0.0
                 : points[points.Length - 1].OutputPower;
        }

        /// <summary>
        /// Determines whether the specified value is finite and positive.
        /// </summary>
        /// <param name="value">The value to inspect.</param>
        /// <returns>
        /// <see langword="true"/> when the value is finite and positive; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsFinitePositive(double value)
        {
            return value > 0.0
                && SensorValue.IsValid(value);
        }

        /// <summary>
        /// Attempts to interpolate conversion loss for the requested output power.
        /// </summary>
        /// <param name="points">The ordered measurement points.</param>
        /// <param name="outputPower">The requested output power in watts.</param>
        /// <param name="lossPower">When this method returns, contains the interpolated conversion loss.</param>
        /// <returns><see langword="true"/> when interpolation succeeded; otherwise, <see langword="false"/>.</returns>
        private static bool TryInterpolateLoss(
            PSUEfficiencyPoint[] points,
            double outputPower,
            out double lossPower)
        {
            lossPower = 0.0;

            if (outputPower <= points[0].OutputPower)
            {
                lossPower = points[0].LossPower;

                return true;
            }

            if (outputPower >= points[points.Length - 1].OutputPower)
            {
                lossPower = points[points.Length - 1].LossPower;

                return true;
            }

            for (int index = 1; index < points.Length; ++index)
            {
                var upperPoint = points[index];

                if (outputPower > upperPoint.OutputPower)
                {
                    continue;
                }

                var lowerPoint = points[index - 1];

                double outputFactor = (outputPower - lowerPoint.OutputPower) / (upperPoint.OutputPower - lowerPoint.OutputPower);

                lossPower = lowerPoint.LossPower + (upperPoint.LossPower - lowerPoint.LossPower) * outputFactor;

                return true;
            }

            return false;
        }

        /// <summary>
        /// Validates an ordered set of efficiency measurements.
        /// </summary>
        /// <param name="points">The points to validate.</param>
        /// <param name="parameterName">The public parameter name used for validation failures.</param>
        private static void ValidatePoints(PSUEfficiencyPoint[] points, string parameterName)
        {
            if (points == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            if (points.Length == 0)
            {
                throw new ArgumentException("At least one efficiency point is required.", parameterName);
            }

            double previousOutputPower = 0.0;

            for (int index = 0; index < points.Length; ++index)
            {
                var point = points[index];

                if (!IsFinitePositive(point.OutputPower)
                 || !IsFinitePositive(point.InputPower)
                 || point.InputPower < point.OutputPower
                 || point.OutputPower <= previousOutputPower)
                {
                    throw new ArgumentException(
                        "Efficiency points must be finite, ordered and physically valid.",
                        parameterName);
                }

                previousOutputPower = point.OutputPower;
            }
        }

        #endregion
    }
}
