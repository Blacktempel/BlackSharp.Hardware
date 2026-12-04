// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Battery.Tests.Devices.Logitech
{
    /// <summary>
    /// Supplies scripted HID++ replies and records output reports.
    /// </summary>
    internal sealed class ScriptedLogitechStream : Stream
    {
        #region Fields

        /// <summary>
        /// Holds complete input reports in the order in which the device would send them.
        /// </summary>
        private readonly Queue<byte[]> _replies = new();

        private int _readTimeout;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override bool CanRead => !Disposed;

        /// <inheritdoc/>
        public override bool CanSeek => false;

        /// <inheritdoc/>
        public override bool CanTimeout => true;

        /// <inheritdoc/>
        public override bool CanWrite => !Disposed;

        /// <summary>
        /// Gets whether the shared transport has been closed.
        /// </summary>
        internal bool Disposed { get; private set; }

        /// <inheritdoc/>
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc/>
        public override long Position
        {
            get
            {
                throw new NotSupportedException();
            }
            set
            {
                throw new NotSupportedException();
            }
        }

        /// <inheritdoc/>
        public override int ReadTimeout
        {
            get => _readTimeout;
            set
            {
                if (TimeoutConfigurationFailure != null)
                {
                    throw TimeoutConfigurationFailure;
                }

                _readTimeout = value;
            }
        }

        /// <inheritdoc/>
        public override int WriteTimeout { get; set; }

        /// <summary>
        /// Gets or sets the exception for setting the read timeout.
        /// </summary>
        internal Exception TimeoutConfigurationFailure { get; set; }

        /// <summary>
        /// Gets or sets the failure raised by a report write.
        /// </summary>
        internal Exception WriteFailure { get; set; }

        /// <summary>
        /// Gets the output reports captured during the test.
        /// </summary>
        internal List<byte[]> WrittenReports { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public override void Flush()
        {
        }

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_replies.Count == 0)
            {
                throw new TimeoutException("No scripted HID++ reply is available.");
            }

            var report = _replies.Dequeue();

            if (count < report.Length)
            {
                throw new IOException("The input buffer cannot hold the scripted report.");
            }

            Array.Copy(report, 0, buffer, offset, report.Length);

            return report.Length;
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

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count)
        {
            if (WriteFailure != null)
            {
                throw WriteFailure;
            }

            var report = new byte[count];

            Array.Copy(buffer, offset, report, 0, count);
            WrittenReports.Add(report);
        }

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            Disposed = true;

            base.Dispose(disposing);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Appends one complete input report to the scripted device response sequence.
        /// </summary>
        /// <param name="report">The input report, including its report identifier.</param>
        internal void QueueReply(byte[] report)
        {
            _replies.Enqueue(report);
        }

        #endregion
    }
}
