// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Sensors.Intel
{
    /// <summary>
    /// Represents a graphics counter reading and its sampling timestamp.
    /// </summary>
    internal readonly struct IntelCometLakeGpuCounterSample
    {
        #region Constructor

        /// <summary>
        /// Creates a sample from a counter reading and a sampling timestamp.
        /// </summary>
        /// <param name="count">The counter's raw value.</param>
        /// <param name="timestamp">The sampling timestamp in seconds.</param>
        public IntelCometLakeGpuCounterSample(ulong count, double timestamp)
        {
            Count     = count;
            Timestamp = timestamp;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the counter's raw value.
        /// </summary>
        public ulong Count { get; }

        /// <summary>
        /// Gets the sampling timestamp in seconds.
        /// </summary>
        public double Timestamp { get; }

        #endregion
    }
}
