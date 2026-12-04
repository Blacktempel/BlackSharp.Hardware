// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.UPS.Protocol;
using System.Text;

namespace BlackSharp.Hardware.UPS.Tests.Provider
{
    /// <summary>
    /// Supplies one scripted response per NUT connection and records the commands.
    /// </summary>
    internal sealed class ScriptedNUTConnectionFactory : INUTConnectionFactory
    {
        #region Constructor

        /// <summary>
        /// Queues the responses in connection order.
        /// </summary>
        /// <param name="responses">The responses returned by successive connections; a null entry simulates a failed connection.</param>
        public ScriptedNUTConnectionFactory(params string[] responses)
        {
            _responses = new Queue<string>(responses);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Holds the responses for connections that have not opened yet.
        /// </summary>
        private readonly Queue<string> _responses;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the requests written to the streams, including their line terminators.
        /// </summary>
        public List<string> Commands { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public Stream Open(string host, int port, int timeoutMilliseconds)
        {
            Assert.IsGreaterThan(0, _responses.Count, "The client opened an unexpected connection.");

            var response = _responses.Dequeue();

            return response == null ? null : new ScriptedResponseStream(response, Commands);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Returns a fixed response and records request bytes separately.
        /// </summary>
        private sealed class ScriptedResponseStream : MemoryStream
        {
            #region Constructor

            /// <summary>
            /// Initializes the response buffer and request collector.
            /// </summary>
            /// <param name="response">The response bytes, encoded as ASCII.</param>
            /// <param name="commands">The collector for written requests.</param>
            public ScriptedResponseStream(string response, List<string> commands)
                : base(Encoding.ASCII.GetBytes(response))
            {
                _commands = commands;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Records the request lines sent by the client.
            /// </summary>
            private readonly List<string> _commands;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override bool CanTimeout => true;

            /// <inheritdoc/>
            public override int ReadTimeout { get; set; }

            /// <inheritdoc/>
            public override int WriteTimeout { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override void Write(byte[] buffer, int offset, int count)
            {
                _commands.Add(Encoding.ASCII.GetString(buffer, offset, count));
            }

            #endregion
        }

        #endregion
    }
}
