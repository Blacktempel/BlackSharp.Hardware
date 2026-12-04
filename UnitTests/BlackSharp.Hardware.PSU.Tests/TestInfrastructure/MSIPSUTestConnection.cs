// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Tests.TestInfrastructure
{
    /// <summary>
    /// Replays MSI HID exchanges from a register-keyed response table.
    /// </summary>
    internal sealed class MSIPSUTestConnection : IHIDReportConnection
    {
        #region Fields

        /// <summary>
        /// The HID reports keyed by the command byte and register byte.
        /// </summary>
        private readonly Dictionary<int, byte[]> _reports = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public int InputReportLength => 65;

        /// <inheritdoc/>
        public int OutputReportLength => 65;

        /// <summary>
        /// Gets copies of the HID reports sent by the parser.
        /// </summary>
        internal List<byte[]> Requests { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryOpenStream(out Stream stream)
        {
            stream = new ExchangeStream(this);
            return true;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Records a response with the HID report ID and the command echo.
        /// </summary>
        /// <param name="command">The command byte.</param>
        /// <param name="register">The register byte.</param>
        /// <param name="payload">The bytes following the command echo.</param>
        /// <param name="pad">Whether to pad the response to the input report length.</param>
        internal void SetReply(byte command, byte register, byte[] payload, bool pad = true)
        {
            var report = new byte[pad ? InputReportLength : payload.Length + 3];
            report[1]  = command;
            report[2]  = register;

            payload.CopyTo(report, 3);

            _reports[(command << 8) | register] = report;
        }

        /// <summary>
        /// Removes the response for a command and register.
        /// </summary>
        /// <param name="command">The command byte.</param>
        /// <param name="register">The register byte.</param>
        internal void RemoveReply(byte command, byte register)
        {
            _reports.Remove((command << 8) | register);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Uses a memory buffer to expose the response to the latest request.
        /// </summary>
        private sealed class ExchangeStream : MemoryStream
        {
            #region Constructor

            /// <summary>
            /// Stores the connection containing request history and scripted responses.
            /// </summary>
            /// <param name="connection">The connection supplying the response table.</param>
            internal ExchangeStream(MSIPSUTestConnection connection)
            {
                _connection = connection;
            }

            #endregion

            #region Fields

            /// <summary>
            /// The connection containing the report table.
            /// </summary>
            private readonly MSIPSUTestConnection _connection;

            #endregion

            #region Public

            /// <summary>
            /// Records a request and replaces the read buffer with its scripted response.
            /// </summary>
            /// <param name="buffer">The source buffer containing the request.</param>
            /// <param name="offset">The first byte of the request.</param>
            /// <param name="count">The number of request bytes.</param>
            public override void Write(byte[] buffer, int offset, int count)
            {
                var request = new byte[count];
                Buffer.BlockCopy(buffer, offset, request, 0, count);

                _connection.Requests.Add(request);

                SetLength(0);

                if (count >= 3 && _connection._reports.TryGetValue((request[1] << 8) | request[2], out var report))
                {
                    base.Write(report, 0, report.Length);
                }

                Position = 0;
            }

            #endregion
        }

        #endregion
    }
}
