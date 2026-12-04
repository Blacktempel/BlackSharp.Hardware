// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Describes one NVIDIA GPU power-policy domain measurement.
    /// </summary>
    public sealed class GPUPowerPolicySensorSnapshot
    {
        #region Constructor

        /// <summary>
        /// Initializes a power-policy domain measurement.
        /// </summary>
        /// <param name="domain">The native policy-domain index.</param>
        /// <param name="type">The sensor type determined from the native unit.</param>
        /// <param name="value">The measured value in watts or amperes.</param>
        public GPUPowerPolicySensorSnapshot(int domain, SensorType type, double value)
        {
            Domain = domain;
            Type   = type;
            Value  = value;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the native policy-domain index.
        /// </summary>
        public int Domain { get; }

        /// <summary>
        /// Gets the sensor type determined from the native unit.
        /// </summary>
        public SensorType Type { get; }

        /// <summary>
        /// Gets the measured value in watts or amperes.
        /// </summary>
        public double Value { get; }

        #endregion
    }
}
