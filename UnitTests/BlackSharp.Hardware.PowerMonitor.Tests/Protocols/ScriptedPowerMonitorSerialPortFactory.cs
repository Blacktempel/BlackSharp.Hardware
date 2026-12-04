// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Interop;

namespace BlackSharp.Hardware.PowerMonitor.Tests.Protocols
{
    /// <summary>
    /// Opens scripted serial transactions and records their output bytes in memory.
    /// </summary>
    internal sealed class ScriptedPowerMonitorSerialPortFactory : IPowerMonitorSerialPortFactory
    {
        #region Fields

        /// <summary>
        /// Stores the response data supplied to each serial transaction.
        /// </summary>
        private readonly Queue<ScriptedPort> _ports = new();

        #endregion

        #region Properties

        /// <summary>
        /// Gets the initial RTS flag recorded at each open.
        /// </summary>
        public List<bool> RtsOnOpen { get; } = new();

        /// <summary>
        /// Gets the number of port opens that have not been consumed.
        /// </summary>
        public int Pending => _ports.Count;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IPowerMonitorSerialPort Open(string portName, int baudRate, int timeoutMilliseconds, bool enableRTS)
        {
            Assert.AreEqual("fixture-wireview", portName);
            Assert.AreEqual(115200, baudRate);
            Assert.IsGreaterThan(0, timeoutMilliseconds);
            Assert.IsNotEmpty(_ports);

            RtsOnOpen.Add(enableRTS);

            return _ports.Dequeue();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Queues a scripted reply for the next port open.
        /// </summary>
        /// <param name="response">The first reply returned by the port.</param>
        /// <param name="followUpResponse">The optional reply released by the second write.</param>
        /// <returns>The scripted port for that transaction.</returns>
        internal ScriptedPort Enqueue(byte[] response, byte[] followUpResponse = null)
        {
            var port = new ScriptedPort(response, followUpResponse);
            _ports.Enqueue(port);

            return port;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Delivers a fragmented synthetic reply over a single recorded port.
        /// </summary>
        internal sealed class ScriptedPort : IPowerMonitorSerialPort
        {
            #region Constructor

            /// <summary>
            /// Initializes a port with a reply and an optional follow-up reply.
            /// </summary>
            /// <param name="response">The first reply to deliver.</param>
            /// <param name="followUpResponse">The optional reply released by the second write.</param>
            internal ScriptedPort(byte[] response, byte[] followUpResponse)
            {
                _response         = new MemoryStream(response, false);
                _followUpResponse = followUpResponse;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the unread portion of the reply.
            /// </summary>
            private MemoryStream _response;

            /// <summary>
            /// Stores the reply released by the second write.
            /// </summary>
            private readonly byte[] _followUpResponse;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the written frames in transmission order.
            /// </summary>
            internal List<byte[]> Writes { get; } = new();

            /// <summary>
            /// Gets the RTS values written after opening the port.
            /// </summary>
            internal List<bool> RtsChanges { get; } = new();

            /// <summary>
            /// Gets whether the protocol disposed this transaction's port.
            /// </summary>
            internal bool Disposed { get; private set; }

            /// <summary>
            /// Gets or sets the zero-based write index that simulates disconnection.
            /// </summary>
            internal int? FailWriteIndex { get; set; }

            /// <inheritdoc/>
            public int BytesToRead => (int)(_response.Length - _response.Position);

            /// <inheritdoc/>
            public bool RtsEnable { set => RtsChanges.Add(value); }

            #endregion

            #region Public

            /// <inheritdoc/>
            public int Read(byte[] buffer, int offset, int count)
            {
                var length = _response.Read(buffer, offset, Math.Min(count, 7));

                return length != 0 ? length : throw new TimeoutException("The scripted response ended early.");
            }

            /// <inheritdoc/>
            public void Write(byte[] buffer, int offset, int count)
            {
                if (Writes.Count == FailWriteIndex)
                {
                    throw new IOException("The scripted port disconnected.");
                }

                var written = new byte[count];
                Buffer.BlockCopy(buffer, offset, written, 0, count);
                Writes.Add(written);

                if (Writes.Count == 2 && _followUpResponse != null)
                {
                    _response.Dispose();
                    _response = new MemoryStream(_followUpResponse, false);
                }
            }

            /// <inheritdoc/>
            public void Dispose()
            {
                Disposed = true;
                _response.Dispose();
            }

            #endregion
        }

        #endregion
    }
}
