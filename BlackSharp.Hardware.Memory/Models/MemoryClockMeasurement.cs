// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Contains a clock measurement used by memory-controller calculations.
    /// </summary>
    public readonly struct MemoryClockMeasurement
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryClockMeasurement"/> structure.
        /// </summary>
        /// <param name="timestampStart">The initial timestamp-counter value.</param>
        /// <param name="timestampEnd">The final timestamp-counter value.</param>
        /// <param name="elapsedNanoseconds">The elapsed wall-clock duration, in nanoseconds.</param>
        public MemoryClockMeasurement(ulong timestampStart, ulong timestampEnd, ulong elapsedNanoseconds)
        {
            TimestampStart     = timestampStart;
            TimestampEnd       = timestampEnd;
            ElapsedNanoseconds = elapsedNanoseconds;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the elapsed wall-clock duration, in nanoseconds.
        /// </summary>
        public ulong ElapsedNanoseconds { get; }

        /// <summary>
        /// Gets the final timestamp-counter value.
        /// </summary>
        public ulong TimestampEnd       { get; }

        /// <summary>
        /// Gets the initial timestamp-counter value.
        /// </summary>
        public ulong TimestampStart     { get; }

        #endregion
    }
}
