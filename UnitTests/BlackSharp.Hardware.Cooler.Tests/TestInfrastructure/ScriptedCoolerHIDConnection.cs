// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Tests.TestInfrastructure
{
    /// <summary>
    /// Supplies scripted HID reports and captures device writes in memory.
    /// </summary>
    internal sealed class ScriptedCoolerHIDConnection : IHIDReportConnection
    {
        #region Constructor

        /// <summary>
        /// Initializes the fixture with the HID report lengths exposed by the simulated device.
        /// </summary>
        /// <param name="inputReportLength">The maximum input report length in bytes.</param>
        /// <param name="outputReportLength">The required output report length in bytes.</param>
        internal ScriptedCoolerHIDConnection(int inputReportLength = 64, int outputReportLength = 64)
        {
            InputReportLength  = inputReportLength;
            OutputReportLength = outputReportLength;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the input reports for each expected open attempt.
        /// </summary>
        private readonly Queue<ReportStream> _sessions = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public int InputReportLength { get; }

        /// <inheritdoc/>
        public int OutputReportLength { get; }

        /// <summary>
        /// Gets the complete reports written to all opened streams.
        /// </summary>
        internal List<byte[]> Writes { get; } = new();

        /// <summary>
        /// Gets the number of connection attempts still expected by the fixture.
        /// </summary>
        internal int RemainingSessions => _sessions.Count;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryOpenStream(out Stream stream)
        {
            Assert.IsTrue(_sessions.Count > 0, "Unexpected HID connection attempt.");

            stream = _sessions.Dequeue();

            return stream != null;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Queues reports for the next stream.
        /// </summary>
        /// <param name="reports">The input reports in read order, or null to fail the open attempt.</param>
        internal void Enqueue(params byte[][] reports)
        {
            _sessions.Enqueue(reports == null ? null : new ReportStream(reports, Writes));
        }

        /// <summary>
        /// Queues a transaction whose first read fails after opening the connection.
        /// </summary>
        /// <param name="failure">The read failure reported by the stream.</param>
        internal void EnqueueReadFailure(Exception failure)
        {
            _sessions.Enqueue(new ReportStream(Array.Empty<byte[]>(), Writes, failure));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides one recorded report per read and retains each written report separately.
        /// </summary>
        private sealed class ReportStream : MemoryStream, IHIDFeatureReportStream
        {
            #region Constructor

            /// <summary>
            /// Initializes a stream for the next group of input reports.
            /// </summary>
            /// <param name="reports">The input reports in read order.</param>
            /// <param name="writes">The destination for written reports.</param>
            /// <param name="readFailure">The exception raised by input reads, or null for normal input.</param>
            internal ReportStream(IEnumerable<byte[]> reports, List<byte[]> writes, Exception readFailure = null)
            {
                _reports     = new Queue<byte[]>(reports);
                _writes      = writes;
                _readFailure = readFailure;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the reports not yet read from this stream.
            /// </summary>
            private readonly Queue<byte[]> _reports;

            /// <summary>
            /// Stores the fixture's written reports.
            /// </summary>
            private readonly List<byte[]> _writes;

            /// <summary>
            /// Stores an optional exception for a failed input transaction.
            /// </summary>
            private readonly Exception _readFailure;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override int ReadTimeout { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public void GetFeature(byte[] report)
            {
                if (Read(report, 0, report.Length) != report.Length)
                {
                    throw new EndOfStreamException("The simulated HID feature report is incomplete.");
                }
            }

            /// <inheritdoc/>
            public void SetFeature(byte[] report)
            {
                Write(report, 0, report.Length);
            }

            /// <inheritdoc/>
            public override int Read(byte[] buffer, int offset, int count)
            {
                if (_readFailure != null)
                {
                    throw _readFailure;
                }

                if (_reports.Count == 0)
                {
                    return 0;
                }

                var report = _reports.Dequeue();

                Assert.IsTrue(count >= report.Length);
                Array.Copy(report, 0, buffer, offset, report.Length);

                return report.Length;
            }

            /// <inheritdoc/>
            public override void Write(byte[] buffer, int offset, int count)
            {
                var report = new byte[count];

                Array.Copy(buffer, offset, report, 0, count);
                _writes.Add(report);
            }

            #endregion
        }

        #endregion
    }
}
