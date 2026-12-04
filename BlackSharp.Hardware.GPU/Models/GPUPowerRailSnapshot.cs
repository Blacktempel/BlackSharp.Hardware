// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Contains a sample from one GPU power-monitor channel.
    /// </summary>
    public readonly struct GPUPowerRailSnapshot
    {
        #region Constructor

        /// <summary>
        /// Initializes a sample with its channel identity and available readings.
        /// </summary>
        /// <param name="channelIndex">The zero-based native channel index.</param>
        /// <param name="railID">The native electrical rail identifier.</param>
        /// <param name="hasDuplicateRailID">Whether the monitor lists the same rail ID for multiple channels.</param>
        /// <param name="isSummation">Whether the driver marks the channel as a sum.</param>
        /// <param name="isEstimated">Whether the driver marks the channel as an estimate.</param>
        /// <param name="power">The power in watts, if available.</param>
        /// <param name="current">The current in amperes, if available.</param>
        /// <param name="voltage">The voltage in volts, if available.</param>
        public GPUPowerRailSnapshot(
            int channelIndex,
            int railID,
            bool hasDuplicateRailID,
            bool isSummation,
            bool isEstimated,
            double? power,
            double? current,
            double? voltage)
        {
            ChannelIndex       = channelIndex;
            RailID             = railID;
            HasDuplicateRailID = hasDuplicateRailID;
            IsSummation        = isSummation;
            IsEstimated        = isEstimated;
            Power              = power;
            Current            = current;
            Voltage            = voltage;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the zero-based native channel index.
        /// </summary>
        public int ChannelIndex { get; }

        /// <summary>
        /// Gets the native electrical rail identifier.
        /// </summary>
        public int RailID { get; }

        /// <summary>
        /// Gets whether the monitor lists the same rail ID for multiple channels.
        /// </summary>
        public bool HasDuplicateRailID { get; }

        /// <summary>
        /// Gets whether the driver marks this channel as a sum.
        /// </summary>
        public bool IsSummation { get; }

        /// <summary>
        /// Gets whether the driver marks this channel as an estimate.
        /// </summary>
        public bool IsEstimated { get; }

        /// <summary>
        /// Gets the power in watts, or <see langword="null"/> when unavailable.
        /// </summary>
        public double? Power { get; }

        /// <summary>
        /// Gets the current in amperes, or <see langword="null"/> when unavailable.
        /// </summary>
        public double? Current { get; }

        /// <summary>
        /// Gets the voltage in volts, or <see langword="null"/> when unavailable.
        /// </summary>
        public double? Voltage { get; }

        #endregion
    }
}
