// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.PSU.Models;

namespace BlackSharp.Hardware.PSU.Decoding
{
    /// <summary>
    /// Provides power and efficiency calculations for supported power-supply telemetry.
    /// </summary>
    public static class PSUPowerEstimator
    {
        #region Fields

        /// <summary>
        /// Defines the fixed maximum measured efficiency percent value used by this component.
        /// </summary>
        private const double MaximumMeasuredEfficiencyPercent = 100.0;

        /// <summary>
        /// Defines the fixed percent multiplier value used by this component.
        /// </summary>
        private const double PercentMultiplier                = 100.0;

        #endregion

        #region Public

        /// <summary>
        /// Calculates efficiency from measured output and input power.
        /// </summary>
        /// <param name="outputPower">The measured output power in watts.</param>
        /// <param name="inputPower">The measured input power in watts.</param>
        /// <param name="efficiencyPercent">The calculated efficiency percentage.</param>
        /// <returns>
        /// <see langword="true"/> when the efficiency was calculated; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool TryCalculateEfficiency(double outputPower, double inputPower, out double efficiencyPercent)
        {
            efficiencyPercent = 0.0;

            if (!IsFinitePositive(outputPower) || !IsFinitePositive(inputPower))
            {
                return false;
            }

            efficiencyPercent = Math.Min(
                outputPower / inputPower * PercentMultiplier,
                MaximumMeasuredEfficiencyPercent);

            return IsFinitePositive(efficiencyPercent);
        }

        /// <summary>
        /// Calculates input power from output power and a reported efficiency percentage.
        /// </summary>
        /// <param name="outputPower">The reported output power in watts.</param>
        /// <param name="efficiencyPercent">The reported efficiency percentage.</param>
        /// <param name="inputPower">The calculated input power in watts.</param>
        /// <returns>
        /// <see langword="true"/> when the input power was calculated; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool TryCalculateInputPowerFromEfficiency(
            double outputPower,
            double efficiencyPercent,
            out double inputPower)
        {
            inputPower = 0.0;

            if (!IsFinitePositive(outputPower)
             || !IsFinitePositive(efficiencyPercent)
             || efficiencyPercent > MaximumMeasuredEfficiencyPercent)
            {
                return false;
            }

            inputPower = outputPower / (efficiencyPercent / PercentMultiplier);

            return IsFinitePositive(inputPower);
        }

        /// <summary>
        /// Estimates Corsair PSU input power and efficiency from the model, input voltage and output power.
        /// </summary>
        /// <param name="model">The PSU model name.</param>
        /// <param name="inputVoltage">The measured AC input voltage in volts.</param>
        /// <param name="outputPower">The summed DC output power in watts.</param>
        /// <param name="estimatedInputPower">The estimated AC input power in watts.</param>
        /// <param name="efficiencyPercent">The estimated efficiency percentage.</param>
        /// <returns>
        /// <see langword="true"/> when both values were estimated; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool TryEstimateCorsairInputPower(
            string model,
            double inputVoltage,
            double outputPower,
            out double estimatedInputPower,
            out double efficiencyPercent)
        {
            return TryEstimateCorsairInputPower(
                model,
                null,
                inputVoltage,
                outputPower,
                out estimatedInputPower,
                out efficiencyPercent);
        }

        /// <summary>
        /// Estimates Corsair PSU input power and efficiency from the device identity and measured power data.
        /// </summary>
        /// <param name="model">The PSU model name.</param>
        /// <param name="productID">The USB product ID when it is available.</param>
        /// <param name="inputVoltage">The measured AC input voltage in volts.</param>
        /// <param name="outputPower">The summed DC output power in watts.</param>
        /// <param name="estimatedInputPower">The estimated AC input power in watts.</param>
        /// <param name="efficiencyPercent">The estimated efficiency percentage.</param>
        /// <returns>
        /// <see langword="true"/> when both values were estimated; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool TryEstimateCorsairInputPower(
            string model,
            int? productID,
            double inputVoltage,
            double outputPower,
            out double estimatedInputPower,
            out double efficiencyPercent)
        {
            estimatedInputPower = 0.0;
            efficiencyPercent   = 0.0;

            if (!IsFinitePositive(inputVoltage) || !IsFinitePositive(outputPower))
            {
                return false;
            }

            PSUEfficiencyProfile profile = CorsairPSUEfficiencyProfiles.Resolve(model, productID);

            if (profile == null
             || !profile.TryCalculateInputPower(inputVoltage, outputPower, out estimatedInputPower)
             || !TryCalculateEfficiency(outputPower, estimatedInputPower, out efficiencyPercent))
            {
                estimatedInputPower = 0.0;
                efficiencyPercent   = 0.0;

                return false;
            }

            return true;
        }

        #endregion

        #region Private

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

        #endregion
    }
}
