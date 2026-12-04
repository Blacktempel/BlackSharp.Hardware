// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Interop;
using System.Text;

namespace BlackSharp.Hardware.Cooler.Tests.TestInfrastructure
{
    /// <summary>
    /// Supplies scripted serial sessions.
    /// </summary>
    internal sealed class ScriptedCoolerSerialPort : ICoolerSerialPort
    {
        #region Constructor

        /// <summary>
        /// Queues the connections returned by consecutive open calls.
        /// </summary>
        /// <param name="sessions">Connections in open order; a null entry is an unavailable port.</param>
        public ScriptedCoolerSerialPort(params Session[] sessions)
        {
            _sessions = new Queue<Session>(sessions);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Contains sessions that have not yet been opened.
        /// </summary>
        private readonly Queue<Session> _sessions;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the number of queued connections that have not been opened.
        /// </summary>
        public int RemainingSessions => _sessions.Count;

        #endregion

        #region Public

        /// <inheritdoc/>
        public ICoolerSerialConnection Open(string portName, uint baudRate, int timeoutMilliseconds, bool enableRTS, bool purgeAfterConfigure)
        {
            Assert.AreEqual("test-serial", portName);
            Assert.AreEqual(115200U, baudRate);
            Assert.AreEqual(10_000, timeoutMilliseconds);

            Assert.IsGreaterThan(0, _sessions.Count, "An unexpected serial connection was opened.");

            var session = _sessions.Dequeue();

            if (session != null)
            {
                Assert.AreEqual(session.EnableRTS, enableRTS);
                Assert.AreEqual(!session.EnableRTS, purgeAfterConfigure);
            }

            return session;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Pairs an expected serial write with its scripted reply.
        /// </summary>
        internal sealed class Exchange
        {
            #region Constructor

            /// <summary>
            /// Creates an ASCII command exchange.
            /// </summary>
            /// <param name="command">The command text before its terminating newline.</param>
            /// <param name="reply">The complete reply text, including any line endings.</param>
            public Exchange(string command, string reply)
                : this(Encoding.ASCII.GetBytes(command + "\n"), Encoding.ASCII.GetBytes(reply))
            {
            }

            /// <summary>
            /// Creates a binary command exchange.
            /// </summary>
            /// <param name="command">The expected command bytes.</param>
            /// <param name="reply">The bytes made available after a matching write.</param>
            public Exchange(byte[] command, byte[] reply)
            {
                Command = command;
                Reply   = reply;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the expected command bytes.
            /// </summary>
            public byte[] Command { get; }

            /// <summary>
            /// Gets the bytes queued after a matching write.
            /// </summary>
            public byte[] Reply { get; }

            #endregion
        }

        /// <summary>
        /// Matches each serial write to the next scripted command and queues its reply.
        /// </summary>
        internal sealed class Session : ICoolerSerialConnection
        {
            #region Constructor

            /// <summary>
            /// Creates a session with no initial input or RTS.
            /// </summary>
            /// <param name="commands">The expected exchanges in write order.</param>
            public Session(params Exchange[] commands)
                : this(false, Array.Empty<byte>(), commands)
            {
            }

            /// <summary>
            /// Creates a session with the supplied initial input.
            /// </summary>
            /// <param name="enableRTS">Whether the protocol opens with RTS enabled.</param>
            /// <param name="initialInput">Bytes available immediately after opening.</param>
            /// <param name="commands">The expected exchanges in write order.</param>
            public Session(bool enableRTS, byte[] initialInput, params Exchange[] commands)
            {
                EnableRTS = enableRTS;
                _input    = new Queue<byte>(initialInput);
                _commands = new Queue<Exchange>(commands);
            }

            #endregion

            #region Fields

            /// <summary>
            /// Contains the replies available to be read by the protocol.
            /// </summary>
            private readonly Queue<byte>     _input;

            /// <summary>
            /// Contains command exchanges pending on the open session.
            /// </summary>
            private readonly Queue<Exchange> _commands;

            #endregion

            #region Properties

            /// <summary>
            /// Gets whether RTS should be asserted when this connection is opened.
            /// </summary>
            public bool EnableRTS { get; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool ReadAtLeast(int minimumLength, int bufferLength, int timeoutMilliseconds, out byte[] data)
            {
                var available = Math.Min(_input.Count, bufferLength);
                data = null;

                if (available < minimumLength)
                {
                    _input.Clear();
                    return false;
                }

                data = new byte[available];

                // Deliver the next bytes of the current reply in serial arrival order.
                for (int index = 0; index < data.Length; ++index)
                {
                    data[index] = _input.Dequeue();
                }

                return true;
            }

            /// <inheritdoc/>
            public bool Write(byte[] data, int timeoutMilliseconds, out int bytesWritten)
            {
                Assert.IsGreaterThan(0, _commands.Count, "An unexpected serial command was written.");
                var command = _commands.Dequeue();

                CollectionAssert.AreEqual(command.Command, data);

                // Queue the response only after receiving the matching outbound bytes.
                foreach (var value in command.Reply)
                {
                    _input.Enqueue(value);
                }

                bytesWritten = data.Length;
                return true;
            }

            /// <inheritdoc/>
            public void Dispose()
            {
                Assert.IsEmpty(_commands, "The protocol closed its session before sending every expected command.");
            }

            #endregion
        }

        #endregion
    }
}
