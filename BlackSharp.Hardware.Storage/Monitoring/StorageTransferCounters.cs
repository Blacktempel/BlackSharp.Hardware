// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Represents cumulative disk I/O counters sampled at a timestamp.
    /// </summary>
    internal readonly struct StorageTransferCounters
    {
        #region Constructor

        /// <summary>
        /// Records the byte counters with the current timestamp.
        /// </summary>
        /// <param name="bytesRead">The total number of bytes read.</param>
        /// <param name="bytesWritten">The total number of bytes written.</param>
        internal StorageTransferCounters(ulong bytesRead, ulong bytesWritten)
            : this(bytesRead, bytesWritten, Stopwatch.GetTimestamp())
        {
        }

        /// <summary>
        /// Records the byte counters with the supplied timestamp.
        /// </summary>
        /// <param name="bytesRead">The total number of bytes read.</param>
        /// <param name="bytesWritten">The total number of bytes written.</param>
        /// <param name="timestamp">The sample time in <see cref="Stopwatch"/> ticks.</param>
        internal StorageTransferCounters(ulong bytesRead, ulong bytesWritten, long timestamp)
        {
            BytesRead    = bytesRead;
            BytesWritten = bytesWritten;
            Timestamp    = timestamp;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the total number of bytes read.
        /// </summary>
        internal ulong BytesRead { get; }

        /// <summary>
        /// Gets the total number of bytes written.
        /// </summary>
        internal ulong BytesWritten { get; }

        /// <summary>
        /// Gets the sample time in <see cref="Stopwatch"/> ticks.
        /// </summary>
        internal long Timestamp { get; }

        #endregion
    }
}
