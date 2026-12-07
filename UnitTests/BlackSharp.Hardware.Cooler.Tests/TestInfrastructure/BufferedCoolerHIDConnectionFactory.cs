// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Tests.TestInfrastructure
{
    /// <summary>
    /// Opens an in-memory stream for each cooler HID transaction.
    /// </summary>
    internal sealed class BufferedCoolerHIDConnectionFactory : ICoolerHIDConnectionFactory
    {
        #region Properties

        /// <summary>
        /// Gets or sets the bytes read by newly opened streams.
        /// </summary>
        internal byte[] Payload { get; set; } = Array.Empty<byte>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public IHIDReportConnection Create(HIDDevice device, int timeoutMilliseconds)
        {
            return new BufferedConnection(this, device, timeoutMilliseconds);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies report lengths and opens streams for one synthetic device.
        /// </summary>
        private sealed class BufferedConnection : IHIDReportConnection
        {
            #region Constructor

            /// <summary>
            /// Stores the report lengths and timeout for the synthetic endpoint.
            /// </summary>
            /// <param name="factory">The source of report bytes.</param>
            /// <param name="device">The synthetic HID endpoint.</param>
            /// <param name="timeoutMilliseconds">The timeout reported by the stream in milliseconds.</param>
            public BufferedConnection(BufferedCoolerHIDConnectionFactory factory, HIDDevice device, int timeoutMilliseconds)
            {
                _factory             = factory;
                _timeoutMilliseconds = timeoutMilliseconds;
                InputReportLength    = device.MaximumInputReportLength;
                OutputReportLength   = device.MaximumOutputReportLength;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the source of bytes for newly opened streams.
            /// </summary>
            private readonly BufferedCoolerHIDConnectionFactory _factory;

            /// <summary>
            /// Stores the timeout reported by the stream in milliseconds.
            /// </summary>
            private readonly int _timeoutMilliseconds;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public int InputReportLength { get; }

            /// <inheritdoc/>
            public int OutputReportLength { get; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryOpenStream(out Stream stream)
            {
                stream = new BufferedReportStream(_factory.Payload) { ReadTimeout = _timeoutMilliseconds };

                return true;
            }

            #endregion
        }

        /// <summary>
        /// Reads stored report bytes and discards outgoing reports.
        /// </summary>
        private sealed class BufferedReportStream : MemoryStream
        {
            #region Constructor

            /// <summary>
            /// Initializes the input with the supplied report bytes.
            /// </summary>
            /// <param name="payload">The report bytes to read.</param>
            public BufferedReportStream(byte[] payload)
                : base(payload, false)
            {
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override int ReadTimeout { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Discards an outgoing report.
            /// </summary>
            /// <param name="buffer">The outgoing report buffer.</param>
            /// <param name="offset">The offset of the report in the buffer.</param>
            /// <param name="count">The report length in bytes.</param>
            public override void Write(byte[] buffer, int offset, int count)
            {
            }

            #endregion
        }

        #endregion
    }
}
