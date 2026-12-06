// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.UPS.Protocol;
using BlackSharp.Hardware.UPS.Provider;
using BlackSharp.Hardware.UPS.Tests.Provider;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace BlackSharp.Hardware.UPS.Tests.Protocol
{
    /// <summary>
    /// Verifies NUT response framing, input validation and the shared read deadline.
    /// </summary>
    [TestClass]
    public sealed class NUTClientTests
    {
        #region Public

        /// <summary>
        /// Verifies that invalid entries prevent a complete list from being applied as a hardware change.
        /// </summary>
        /// <param name="invalidEntry">The malformed line that follows a valid UPS entry.</param>
        [TestMethod]
        [DataRow("UPS incomplete")]
        [DataRow("UPS bad/name \"Unusable\"")]
        [DataRow("UPS malformed unquoted")]
        [DataRow("END LIST VAR desk")]
        public void ListUPSRejectsMalformedListsWithoutReturningPartialDevices(string invalidEntry)
        {
            // Arrange
            var transport = new ScriptedNUTConnectionFactory(
                "BEGIN LIST UPS\nUPS desk \"Desk UPS\"\n" + invalidEntry + "\nEND LIST UPS\n");

            var client = new NUTClient(new UPSHardwareProviderOptions { TimeoutMilliseconds = int.MaxValue }, transport);

            // Act
            var succeeded = client.TryListUPS(out var devices);

            // Assert
            Assert.IsFalse(succeeded);
            Assert.IsEmpty(devices);
            CollectionAssert.AreEqual(new[] { "LIST UPS\n" }, transport.Commands);
        }

        /// <summary>
        /// Verifies that the reader decodes valid variables and ignores a malformed measurement.
        /// </summary>
        [TestMethod]
        public void ListVariablesPreservesEscapedValuesAndSkipsMalformedEntries()
        {
            // Arrange
            var transport = new ScriptedNUTConnectionFactory(
                "BEGIN LIST VAR desk\r\n"
                + "VAR desk ups.model \"Desk \\\"A\\\"\"\r\n"
                + "VAR desk battery.charge \"85\"\r\n"
                + "VAR desk battery.charge incomplete\r\n"
                + "END LIST VAR desk\r\n");

            var client = new NUTClient(new UPSHardwareProviderOptions { TimeoutMilliseconds = int.MaxValue }, transport);

            // Act
            var variables = client.ListVariables("desk");

            // Assert
            Assert.HasCount(2, variables);
            Assert.AreEqual("Desk \"A\"", variables["ups.model"]);
            Assert.AreEqual("85", variables["battery.charge"]);
        }

        /// <summary>
        /// Verifies that a name containing a line break is rejected before opening a connection.
        /// </summary>
        [TestMethod]
        public void ListVariablesRejectsMultilineDeviceNameWithoutOpeningConnection()
        {
            // Arrange
            var transport = new ScriptedNUTConnectionFactory();
            var client    = new NUTClient(new UPSHardwareProviderOptions { TimeoutMilliseconds = int.MaxValue }, transport);

            // Act
            var variables = client.ListVariables("desk\nLIST UPS");

            // Assert
            Assert.IsEmpty(variables);
            Assert.IsEmpty(transport.Commands);
        }

        /// <summary>
        /// Verifies the TCP query path against a synthetic server on an ephemeral loopback port.
        /// </summary>
        /// <returns>A task that completes when the server observes the client command.</returns>
        [TestMethod]
        public async Task ListUPSReadsACompleteResponseOverLoopback()
        {
            // Arrange
            var listener = new TcpListener(IPAddress.Loopback, 0);
            Task<string> server = null;

            listener.Start();

            bool succeeded;
            IReadOnlyDictionary<string, string> devices;
            string command = null;

            try
            {
                var client = new NUTClient(new UPSHardwareProviderOptions
                {
                    Host                = IPAddress.Loopback.ToString(),
                    Port                = ((IPEndPoint)listener.LocalEndpoint).Port,
                    TimeoutMilliseconds = 10_000,
                });

                var acceptedPeer = listener.AcceptTcpClientAsync();

                server = Task.Factory.StartNew(
                    () =>
                    {
                        using var peer    = acceptedPeer.GetAwaiter().GetResult();
                        using var stream  = peer.GetStream();
                        using var reader  = new StreamReader(stream, Encoding.ASCII, false, 1024, true);

                        stream.ReadTimeout  = 10_000;
                        stream.WriteTimeout = 10_000;

                        var request  = reader.ReadLine();
                        var response = Encoding.ASCII.GetBytes(
                            "BEGIN LIST UPS\r\nUPS fixture \"Lab UPS\"\r\nEND LIST UPS\r\n");

                        stream.Write(response, 0, response.Length);

                        return request;
                    },
                    CancellationToken.None,
                    TaskCreationOptions.LongRunning,
                    TaskScheduler.Default);

                // Act
                succeeded = client.TryListUPS(out devices);
            }
            finally
            {
                listener.Stop();

                if (server != null)
                {
                    command = await server;
                }
            }

            // Assert
            Assert.IsTrue(succeeded);
            Assert.AreEqual("LIST UPS", command);
            Assert.HasCount(1, devices);
            Assert.AreEqual("Lab UPS", devices["fixture"]);
        }

        /// <summary>
        /// Verifies that bytes arriving within each socket timeout cannot extend the total NUT query deadline.
        /// </summary>
        [TestMethod]
        public void SlowDripResponseCannotRestartTheQueryDeadline()
        {
            // Arrange
            var client = new NUTClient(new UPSHardwareProviderOptions { TimeoutMilliseconds = 1000 });

            using var stream = new TimedResponseStream("a\nbcdef\n");

            // Act
            var firstLine = client.ReadLine(stream, stream.GetElapsedMilliseconds);

            // Assert
            Assert.AreEqual("a", firstLine);

            Assert.ThrowsExactly<IOException>(() => client.ReadLine(stream, stream.GetElapsedMilliseconds));

            Assert.AreEqual(5L, stream.Position);

            CollectionAssert.AreEqual(new[] { 1000, 800, 600, 400, 200 }, stream.ReadTimeouts);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Records read timeouts and advances elapsed time by 200 milliseconds per byte.
        /// </summary>
        private sealed class TimedResponseStream : MemoryStream
        {
            #region Constructor

            /// <summary>
            /// Stores the encoded response in the stream.
            /// </summary>
            /// <param name="response">The response to encode as ASCII.</param>
            public TimedResponseStream(string response)
                : base(Encoding.ASCII.GetBytes(response))
            {
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the read timeouts requested by the client.
            /// </summary>
            public List<int> ReadTimeouts { get; } = new();

            /// <inheritdoc/>
            public override int ReadTimeout
            {
                get => ReadTimeouts.Last();
                set => ReadTimeouts.Add(value);
            }

            #endregion

            #region Public

            /// <summary>
            /// Returns the simulated elapsed time for the bytes consumed.
            /// </summary>
            /// <returns>The elapsed time in milliseconds.</returns>
            public long GetElapsedMilliseconds()
            {
                return Position * 200L;
            }

            #endregion
        }

        #endregion
    }
}
