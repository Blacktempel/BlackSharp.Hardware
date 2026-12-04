// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Tests.TestInfrastructure
{
    /// <summary>
    /// Supplies queued report streams to Cooler Master XG Plus protocol tests.
    /// </summary>
    internal sealed class CoolerMasterXGPlusTestConnection : IHIDReportConnection
    {
        #region Constructor

        /// <summary>
        /// Queues the report streams returned by successive open attempts.
        /// </summary>
        /// <param name="streams">The report streams in opening order.</param>
        public CoolerMasterXGPlusTestConnection(params Stream[] streams)
        {
            _streams = new Queue<Stream>(streams);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores streams awaiting an open attempt.
        /// </summary>
        private readonly Queue<Stream> _streams;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public int InputReportLength { get; set; } = 64;

        /// <inheritdoc/>
        public int OutputReportLength { get; set; } = 64;

        /// <summary>
        /// Gets the number of attempted stream openings.
        /// </summary>
        public int OpenCount { get; private set; }

        /// <summary>
        /// Gets or sets the exception raised by each stream opening; <see langword="null"/> permits queued streams.
        /// </summary>
        public Exception OpenException { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Returns the next queued stream, raising the configured opening exception when present.
        /// </summary>
        /// <param name="stream">Receives the next stream, or <see langword="null"/> when the queue is empty.</param>
        /// <returns><see langword="true"/> when a queued stream is available.</returns>
        public bool TryOpenStream(out Stream stream)
        {
            ++OpenCount;

            if (OpenException != null)
            {
                throw OpenException;
            }

            stream = _streams.Count > 0 ? _streams.Dequeue() : null;

            return stream != null;
        }

        #endregion
    }
}
