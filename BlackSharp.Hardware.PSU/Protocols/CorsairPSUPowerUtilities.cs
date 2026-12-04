// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Decoding;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides reusable operations for Corsair PSU power.
    /// </summary>
    static class CorsairPSUPowerUtilities
    {
        #region Public

        /// <summary>
        /// Calculates output power.
        /// </summary>
        /// <param name="reportedOutputPower">The reported output power used by the operation.</param>
        /// <param name="power12">The power 12 used by the operation.</param>
        /// <param name="power5">The power 5 used by the operation.</param>
        /// <param name="power3V3">The power 3 V 3 used by the operation.</param>
        /// <param name="power12V2">The power 12 V 2 used by the operation.</param>
        /// <param name="power5VSB">The power 5 VSB used by the operation.</param>
        /// <returns>The calculated output power value.</returns>
        public static double? CalculateOutputPower(
            double? reportedOutputPower,
            double? power12,
            double? power5,
            double? power3V3,
            double? power12V2 = null,
            double? power5VSB = null)
        {
            if (!power12.HasValue || !power5.HasValue || !power3V3.HasValue)
            {
                // The PSU's aggregate measurement remains the safest fallback when any mandatory rail is missing.
                return reportedOutputPower;
            }

            // Prefer the sum of rail measurements because several models expose an inaccurate aggregate register.
            double outputPower = power12.Value + power5.Value + power3V3.Value;

            if (power12V2.HasValue)
            {
                outputPower += power12V2.Value;
            }

            if (power5VSB.HasValue)
            {
                outputPower += power5VSB.Value;
            }

            return outputPower;
        }

        /// <summary>
        /// Attempts to estimate input power.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="productID">The USB product ID when it is available.</param>
        /// <param name="inputVoltage">The input voltage used by the operation.</param>
        /// <param name="outputPower">The output power used by the operation.</param>
        /// <param name="estimatedInputPower">
        /// When this method returns, contains the estimated input power result.
        /// </param>
        /// <param name="efficiencyPercent">When this method returns, contains the efficiency percent result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryEstimateInputPower(
            string model,
            int? productID,
            double? inputVoltage,
            double? outputPower,
            out double estimatedInputPower,
            out double efficiencyPercent)
        {
            estimatedInputPower = 0;
            efficiencyPercent   = 0;

            return inputVoltage.HasValue
                && outputPower.HasValue
                && PSUPowerEstimator.TryEstimateCorsairInputPower(
                       model,
                       productID,
                       inputVoltage.Value,
                       outputPower.Value,
                       out estimatedInputPower,
                       out efficiencyPercent);
        }

        /// <summary>
        /// Updates estimated power sensors.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="productID">The USB product ID when it is available.</param>
        /// <param name="inputVoltage">The input voltage used by the operation.</param>
        /// <param name="outputPower">The output power used by the operation.</param>
        /// <param name="setSensorValue">The set sensor value used by the operation.</param>
        public static void UpdateEstimatedPowerSensors(
            string model,
            int? productID,
            double? inputVoltage,
            double? outputPower,
            Action<string, double?> setSensorValue)
        {
            if (setSensorValue == null
             || !TryEstimateInputPower(
                    model,
                    productID,
                    inputVoltage,
                    outputPower,
                    out var estimatedInputPower,
                    out var efficiencyPercent))
            {
                return;
            }

            setSensorValue("EstimatedInputPower", estimatedInputPower);
            setSensorValue("Efficiency"         , efficiencyPercent  );
        }

        #endregion
    }
}
