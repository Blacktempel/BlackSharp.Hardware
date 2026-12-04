// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Tests.TestInfrastructure
{
    /// <summary>
    /// Replays HID responses and records how the device uses the stream.
    /// </summary>
    internal sealed class CoolerMasterXGPlusTestStream : Stream
    {
        #region Constructor

        /// <summary>
        /// Queues the reports consumed by successive reads.
        /// </summary>
        /// <param name="reports">The reports in reading order.</param>
        public CoolerMasterXGPlusTestStream(params byte[][] reports)
        {
            _reports = new Queue<byte[]>(reports);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores response reports awaiting a read operation.
        /// </summary>
        private readonly Queue<byte[]> _reports;

        private int _readTimeout;

        private int _writeTimeout;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override bool CanRead => true;

        /// <inheritdoc/>
        public override bool CanSeek => false;

        /// <inheritdoc/>
        public override bool CanTimeout => true;

        /// <inheritdoc/>
        public override bool CanWrite => true;

        /// <inheritdoc/>
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc/>
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <summary>
        /// Gets or sets the read timeout in milliseconds, recording each assigned value.
        /// </summary>
        public override int ReadTimeout
        {
            get => _readTimeout;
            set
            {
                _readTimeout = value;
                ReadTimeouts.Add(value);
            }
        }

        /// <summary>
        /// Gets or sets the write timeout in milliseconds, recording each assigned value.
        /// </summary>
        public override int WriteTimeout
        {
            get => _writeTimeout;
            set
            {
                _writeTimeout = value;
                WriteTimeouts.Add(value);
            }
        }

        /// <summary>
        /// Gets the copied request reports from successful writes.
        /// </summary>
        public List<byte[]> Writes { get; } = new();

        /// <summary>
        /// Gets the timeout values assigned to read operations in milliseconds.
        /// </summary>
        public List<int> ReadTimeouts { get; } = new();

        /// <summary>
        /// Gets the timeout values assigned to write operations in milliseconds.
        /// </summary>
        public List<int> WriteTimeouts { get; } = new();

        /// <summary>
        /// Gets the number of attempted reads.
        /// </summary>
        public int ReadCount { get; private set; }

        /// <summary>
        /// Gets the number of attempted writes.
        /// </summary>
        public int WriteCount { get; private set; }

        /// <summary>
        /// Gets the number of explicit disposal calls.
        /// </summary>
        public int DisposeCount { get; private set; }

        /// <summary>
        /// Gets or sets the exception raised by a read; <see langword="null"/> permits queued reports.
        /// </summary>
        public Exception ReadException { get; set; }

        /// <summary>
        /// Gets or sets the exception raised by a write; <see langword="null"/> records the request.
        /// </summary>
        public Exception WriteException { get; set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override void Flush()
        {
        }

        /// <summary>
        /// Copies the next queued report into the supplied buffer.
        /// </summary>
        /// <param name="buffer">The destination buffer.</param>
        /// <param name="offset">The first destination index.</param>
        /// <param name="count">The maximum number of bytes to copy.</param>
        /// <returns>The copied byte count, or zero when no reports remain.</returns>
        public override int Read(byte[] buffer, int offset, int count)
        {
            ++ReadCount;

            if (ReadException != null)
            {
                throw ReadException;
            }

            if (_reports.Count == 0)
            {
                return 0;
            }

            var report = _reports.Dequeue();
            var length = Math.Min(count, report.Length);

            Buffer.BlockCopy(report, 0, buffer, offset, length);

            return length;
        }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Copies the supplied request report into the recorded writes.
        /// </summary>
        /// <param name="buffer">The request buffer.</param>
        /// <param name="offset">The first request index.</param>
        /// <param name="count">The number of request bytes to copy.</param>
        public override void Write(byte[] buffer, int offset, int count)
        {
            ++WriteCount;

            if (WriteException != null)
            {
                throw WriteException;
            }

            var request = new byte[count];

            Buffer.BlockCopy(buffer, offset, request, 0, count);
            Writes.Add(request);
        }

        #endregion

        #region Protected

        /// <summary>
        /// Counts explicit disposal calls.
        /// </summary>
        /// <param name="disposing">Whether managed disposal was requested.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ++DisposeCount;
            }

            base.Dispose(disposing);
        }

        #endregion
    }
}
