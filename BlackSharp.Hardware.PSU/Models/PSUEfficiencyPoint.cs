// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Models
{
    /// <summary>
    /// Represents one measured PSU efficiency point.
    /// </summary>
    internal readonly struct PSUEfficiencyPoint
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PSUEfficiencyPoint"/> structure.
        /// </summary>
        /// <param name="outputPower">The measured DC output power in watts.</param>
        /// <param name="inputPower">The measured AC input power in watts.</param>
        public PSUEfficiencyPoint(double outputPower, double inputPower)
        {
            OutputPower = outputPower;
            InputPower  = inputPower;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the measured AC input power in watts.
        /// </summary>
        public double InputPower { get; }

        /// <summary>
        /// Gets the measured conversion loss in watts.
        /// </summary>
        public double LossPower => InputPower - OutputPower;

        /// <summary>
        /// Gets the measured DC output power in watts.
        /// </summary>
        public double OutputPower { get; }

        #endregion
    }
}
