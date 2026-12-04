// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Devices;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Discovery;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.AuxiliaryControllers.Tests.MSI.Nuc126.Provider
{
    /// <summary>
    /// Verifies NUC126 device boundary handling and provider discovery behavior.
    /// </summary>
    [TestClass]
    public sealed class Nuc126DeviceAndProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies constructor validation, report framing, unavailable devices, and disposal.
        /// </summary>
        [TestMethod]
        public void DeviceHandlesReportShapesAndUnavailableInterfaces()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var profile));

            var device = new HIDDevice("missing-nuc126-device", 64, 64);

            Assert.ThrowsExactly<ArgumentNullException>(() => new Nuc126Device(null, 0x7D75, profile));
            Assert.ThrowsExactly<ArgumentNullException>(() => new Nuc126Device(device, 0x7D75, null));

            using var connection = new TestReportConnection(new byte[64]) { OpenSucceeds = false };
            using var controller = new Nuc126Device(device, 0x7D75, profile, connection);

            Assert.Contains("missing-nuc126-device", controller.ID, StringComparison.Ordinal);

            Assert.AreSame(profile, controller.Profile);

            Assert.IsFalse(controller.TryReadSensors(out var unavailableSnapshot));
            Assert.IsNotNull(unavailableSnapshot);

            var exactReport = controller.CreateOutputReport(new byte[] { 1, 2, 3 });

            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, exactReport.Take(3).ToArray());

            using var prefixedController = new Nuc126Device(new HIDDevice("prefixed", 65, 65), 0x7D75, profile);

            var prefixedReport = prefixedController.CreateOutputReport(new byte[] { 1, 2, 3 });

            CollectionAssert.AreEqual(new byte[] { 0, 1, 2, 3 }, prefixedReport.Take(4).ToArray());

            using var shortController = new Nuc126Device(new HIDDevice("short", 1, 1), 0x7D75, profile);

            Assert.IsNull(shortController.CreateOutputReport(new byte[] { 1, 2, 3 }));

            controller.Dispose();

            Assert.IsFalse(controller.TryReadSensors(out var disposedSnapshot));
            Assert.IsNotNull(disposedSnapshot);
        }

        /// <summary>
        /// Verifies that a complete prefixed report is sent and the response timeout is reset.
        /// </summary>
        [TestMethod]
        public void ReadSensorsUsesCompleteReportsAndResetsTimeout()
        {
            // Arrange
            const ushort ProductID = 0x7D75;

            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var profile));

            var payload = Nuc126Protocol.CreateReadSensorsPayload(ProductID);

            payload[10] = 42;

            var frame  = Nuc126Protocol.CreateCommandRequest(Nuc126Protocol.ReadSensorsCommand, payload);
            var report = new byte[frame.Length + 1];

            Buffer.BlockCopy(frame, 0, report, 1, frame.Length);

            using var connection = new TestReportConnection(report);
            using var controller = new Nuc126Device(new HIDDevice("fixture", 65, 65), ProductID, profile, connection);

            // Act
            var succeeded = controller.TryReadSensors(out var snapshot);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(42d, snapshot.Temperatures[0]);

            Assert.HasCount(65, connection.WrittenReport);

            Assert.AreEqual((byte)0, connection.WrittenReport[0]);

            CollectionAssert.AreEqual(Nuc126Protocol.CreateReadSensorsRequest(ProductID), connection.WrittenReport.Skip(1).ToArray());

            Assert.AreEqual(1500, connection.ReadTimeout);

            Assert.IsTrue(connection.IsDisposed);
        }

        /// <summary>
        /// Verifies that water-flow sampling ignores a report with a different selector.
        /// </summary>
        [TestMethod]
        public void WaterFlowExchangeSkipsAnUnrelatedReport()
        {
            // Arrange
            const ushort productID = 0x7E17;
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7E17", out var profile));

            var readings = Nuc126Protocol.CreateReadSensorsPayload(productID);
            readings[10] = 35;

            var waterFlow = Nuc126Protocol.CreateWaterFlowPayload();
            waterFlow[3] = 0x88;
            waterFlow[4] = 0x01;

            var first = Nuc126Protocol.CreateCommandRequest(Nuc126Protocol.ReadSensorsCommand, readings);
            var water = Nuc126Protocol.CreateCommandRequest(Nuc126Protocol.ReadSensorsCommand, waterFlow);

            using var connection = new TestReportConnection(first.Concat(first).Concat(water).ToArray(), first.Length);
            using var device     = new Nuc126Device(new HIDDevice("water-flow-fixture", 64, 64), productID, profile, connection);

            // Act
            var read = device.TryReadSensors(out var snapshot);

            // Assert
            Assert.IsTrue(read);

            Assert.HasCount(2, connection.WrittenReports);

            Assert.AreEqual(35D, snapshot.Temperatures[0]);
            Assert.AreEqual(10D, snapshot.WaterFlow);
            CollectionAssert.AreEqual(water.Take(11).ToArray(), connection.WrittenReports[1].Take(11).ToArray());
        }

        /// <summary>
        /// Verifies that the legacy controller requests both register groups per block and decodes readings from each group.
        /// </summary>
        [TestMethod]
        public void LegacyExchangeReadsBothRegisterGroupsForEveryBlock()
        {
            // Arrange
            const ushort productID = 0x7C34;
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7C34", out var profile));

            var responses = new List<byte>(7 * Nuc126Protocol.RequiredFrameLength);
            responses.AddRange(Nuc126Protocol.CreateReadSensorsRequest(productID));

            // Append one synthetic response for each legacy A/B block pair in exchange order.
            for (int block = 0; block < 3; ++block)
            {
                var first  = Nuc126Protocol.CreateLegacySensorPayload(block);
                var second = Nuc126Protocol.CreateLegacySensorPayload(block);

                if (block == 1)
                {
                    first[4] = 125;
                }

                if (block == 0)
                {
                    second[4] = 30;
                    second[9] = 96;
                }

                responses.AddRange(Nuc126Protocol.CreateCommandRequest(Nuc126Protocol.ReadLegacyGroupACommand, first));
                responses.AddRange(Nuc126Protocol.CreateCommandRequest(Nuc126Protocol.ReadLegacyGroupBCommand, second));
            }

            using var connection = new TestReportConnection(responses.ToArray(), Nuc126Protocol.RequiredFrameLength);
            using var device     = new Nuc126Device(new HIDDevice("legacy-fixture", 64, 64), productID, profile, connection);

            // Act
            var read = device.TryReadSensors(out var snapshot);

            // Assert
            Assert.IsTrue(read);

            Assert.AreEqual(1D, snapshot.Voltages[4]);
            Assert.AreEqual(30.375D, snapshot.Temperatures[7]);

            CollectionAssert.AreEqual(
                new[] { (byte)0xA0, (byte)0xA2, (byte)0xA3, (byte)0xA2, (byte)0xA3, (byte)0xA2, (byte)0xA3 },
                connection.WrittenReports.Select(frame => frame[1]).ToArray());

            CollectionAssert.AreEqual(new byte[] { 1, 1, 12, 12, 16, 16 },
                connection.WrittenReports.Skip(1).Select(frame => frame[11]).ToArray());
        }

        /// <summary>
        /// Verifies that a transport read failure does not publish a sensor value.
        /// </summary>
        /// <param name="denied">When true, simulates denied access. Otherwise simulates a read timeout.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void FailedSensorExchangeLeavesReadingsUnavailable(bool denied)
        {
            // Arrange
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var profile));

            using var connection = new TestReportConnection(new byte[64])
            {
                ReadFailure = denied ? new UnauthorizedAccessException() : new TimeoutException(),
            };

            using var device = new Nuc126Device(new HIDDevice("failed-fixture", 64, 64), 0x7D75, profile, connection);

            // Act
            var read = device.TryReadSensors(out var snapshot);

            // Assert
            Assert.IsFalse(read);

            Assert.HasCount(1, connection.WrittenReports);

            Assert.IsTrue(connection.IsDisposed);
            Assert.IsFalse(snapshot.Temperatures.Any(value => value.HasValue));
        }

        /// <summary>
        /// Verifies provider identity filtering, overloads and repeatable disposal.
        /// </summary>
        [TestMethod]
        public void ProviderFiltersMissingAndUnsupportedMainboards()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new Nuc126HardwareProvider(null, null));

            using (var provider = new Nuc126HardwareProvider(new TestIdentityProvider(null), null, null))
            {
                Assert.IsEmpty(provider.DiscoverHardware());
                Assert.IsEmpty(provider.DiscoverNuc126Hardware());
                Assert.IsEmpty(provider.Hardware);
            }

            using (var provider = new Nuc126HardwareProvider(
                       new TestIdentityProvider(new Nuc126MainboardIdentity("Other", "Unsupported")),
                       new SensorLifecycleOptions(),
                       null))
            {
                Assert.IsEmpty(provider.DiscoverNuc126Hardware());
            }

            using var configuredProvider = new Nuc126HardwareProvider(
                new TestIdentityProvider(new Nuc126MainboardIdentity("Other", "Unsupported")),
                new SensorLifecycleOptions(),
                null);

            Assert.IsNotNull(configuredProvider.Hardware);
            Assert.IsEmpty(configuredProvider.DiscoverNuc126Hardware());
        }

        /// <summary>
        /// Verifies that the configured auxiliary diagnostics path is used.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void ProviderOptionsSelectDiagnosticFile()
        {
            // Arrange
            var filePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");

            var previousPath  = HardwareAssemblyLog<Nuc126HardwareProvider>.Logger.FilePath;
            var previousLevel = HardwareAssemblyLog<Nuc126HardwareProvider>.LogLevel;

            try
            {
                HardwareAssemblyLog<Nuc126HardwareProvider>.LogLevel = LogLevel.Error;

                // Act
                using var provider = new Nuc126HardwareProvider(
                    new Nuc126HardwareProviderOptions { LogFilePath = filePath },
                    new TestIdentityProvider(null),
                    null);

                HardwareAssemblyLog<Nuc126HardwareProvider>.Error("Auxiliary diagnostic");

                // Assert
                Assert.AreEqual(filePath, HardwareAssemblyLog<Nuc126HardwareProvider>.Logger.FilePath);

                StringAssert.Contains(File.ReadAllText(filePath), "Auxiliary diagnostic");
            }
            finally
            {
                HardwareAssemblyLog<Nuc126HardwareProvider>.ConfigureFilePath(previousPath);
                HardwareAssemblyLog<Nuc126HardwareProvider>.LogLevel = previousLevel;

                File.Delete(filePath);
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Returns a report fixture and captures the request written to its stream.
        /// </summary>
        private sealed class TestReportConnection : MemoryStream, IHIDReportConnection
        {
            #region Constructor

            /// <summary>
            /// Creates a connection that reads the supplied response.
            /// </summary>
            /// <param name="response">The sequence of reports returned by the stream.</param>
            /// <param name="reportLength">The length of each report, or zero for a single complete report.</param>
            public TestReportConnection(byte[] response, int reportLength = 0)
                : base(response, false)
            {
                InputReportLength  = reportLength == 0 ? response.Length : reportLength;
                OutputReportLength = InputReportLength;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override bool CanTimeout => true;

            /// <inheritdoc/>
            public override int ReadTimeout { get; set; }

            /// <inheritdoc/>
            public int InputReportLength { get; }

            /// <inheritdoc/>
            public int OutputReportLength { get; }

            /// <summary>
            /// Gets or sets whether a new open succeeds.
            /// </summary>
            public bool OpenSucceeds { get; set; } = true;

            /// <summary>
            /// Gets whether the fixture stream was disposed.
            /// </summary>
            public bool IsDisposed { get; private set; }

            /// <summary>
            /// Gets the last report written to the fixture.
            /// </summary>
            public byte[] WrittenReport => WrittenReports.LastOrDefault();

            /// <summary>
            /// Gets the outgoing reports in the order they were written.
            /// </summary>
            public List<byte[]> WrittenReports { get; } = new();

            /// <summary>
            /// Gets or sets the exception to raise on read.
            /// </summary>
            public Exception ReadFailure { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryOpenStream(out Stream stream)
            {
                var opened = OpenSucceeds && !IsDisposed;

                stream = opened ? this : null;

                return opened;
            }

            /// <inheritdoc/>
            public override void Write(byte[] buffer, int offset, int count)
            {
                var report = new byte[count];

                Buffer.BlockCopy(buffer, offset, report, 0, count);

                WrittenReports.Add(report);
            }

            /// <inheritdoc/>
            public override int Read(byte[] buffer, int offset, int count)
            {
                if (ReadFailure != null)
                {
                    throw ReadFailure;
                }

                int received = base.Read(buffer, offset, count);

                // Report a timeout once the scripted responses are exhausted.
                return received == 0 ? throw new TimeoutException("The test connection has no more reports.") : received;
            }

            #endregion

            #region Protected

            /// <inheritdoc/>
            protected override void Dispose(bool disposing)
            {
                IsDisposed = true;

                base.Dispose(disposing);
            }

            #endregion
        }

        sealed class TestIdentityProvider : INuc126MainboardIdentityProvider
        {
            #region Constructor

            public TestIdentityProvider(Nuc126MainboardIdentity identity)
            {
                Identity = identity;
            }

            #endregion

            #region Properties

            public Nuc126MainboardIdentity Identity { get; }

            #endregion

            #region Public

            public Nuc126MainboardIdentity GetIdentity()
            {
                return Identity;
            }

            #endregion
        }

        #endregion
    }
}
