// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Protocols;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.Hardware.PSU.Tests.TestInfrastructure;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Tests.Devices
{
    /// <summary>
    /// Checks XG Plus device selection, report decoding and transport failure handling.
    /// </summary>
    [TestClass]
    public sealed class CoolerMasterXGPlusPSUDeviceTests
    {
        #region Public

        /// <summary>
        /// Accepts the XG750 telemetry interface only when both report sizes support the protocol.
        /// </summary>
        /// <param name="vendorID">The USB vendor identifier.</param>
        /// <param name="productID">The USB product identifier.</param>
        /// <param name="inputLength">The input report size in bytes.</param>
        /// <param name="outputLength">The output report size in bytes.</param>
        /// <param name="interfaceNumber">The known USB interface number, or <see langword="null"/>.</param>
        /// <param name="expected">Whether this interface should support XG Plus reports.</param>
        [TestMethod]
        [DataRow(0x2516, 0x017B, 64, 64, 0, true)]
        [DataRow(0x2516, 0x017B, 64, 64, null, true)]
        [DataRow(0x2516, 0x017B, 65, 65, 0, true)]
        [DataRow(0x2516, 0x017B, 64, 64, 1, false)]
        [DataRow(0x2516, 0x017B, 64, 64, 2, false)]
        [DataRow(0x2516, 0x017B, 64, 64, 3, false)]
        [DataRow(0x2516, 0x017B, 64, 64, -1, false)]
        [DataRow(0x2516, 0x017B, 63, 64, 0, false)]
        [DataRow(0x2516, 0x017B, 64, 63, 0, false)]
        [DataRow(0x2516, 0x017B, 0, 0, null, false)]
        [DataRow(0x2516, 0x017A, 64, 64, 0, false)]
        [DataRow(0x2516, 0x017C, 64, 64, 0, false)]
        [DataRow(0x2517, 0x017B, 64, 64, 0, false)]
        public void IsSupportedRequiresVerifiedProductAndTelemetryInterface(
            int vendorID,
            int productID,
            int inputLength,
            int outputLength,
            int? interfaceNumber,
            bool expected)
        {
            // Arrange
            var product = PSUUSBProductIDs.CoolerMasterXG750PlusPlatinum;

            // Act
            var supported = CoolerMasterXGPlusPSUDevice.IsSupported(vendorID, productID, inputLength, outputLength, interfaceNumber);

            // Assert
            Assert.AreEqual(0x017B, product);
            Assert.AreEqual(expected, supported);
        }

        /// <summary>
        /// Reads firmware, decodes little-endian telemetry and writes the two read commands.
        /// </summary>
        /// <param name="fanSpeed">The expected fan speed in revolutions per minute.</param>
        /// <param name="power">The expected total power in watts.</param>
        /// <param name="temperature">The expected temperature in degrees Celsius.</param>
        /// <param name="reportLength">The input/output report size in bytes.</param>
        [TestMethod]
        [DataRow(1234, 321, 42, 64)]
        [DataRow(1234, 321, 42, 65)]
        [DataRow(0, 0, 0, 64)]
        [DataRow(4999, 1999, 149, 64)]
        public void ReadsFirmwareAndLittleEndianTelemetry(int fanSpeed, int power, int temperature, int reportLength)
        {
            // Arrange
            var firmware        = new CoolerMasterXGPlusTestStream(CreateFirmwareReport());
            var telemetry       = new CoolerMasterXGPlusTestStream(CreateTelemetryReport(fanSpeed, power, temperature));

            var connection      = new CoolerMasterXGPlusTestConnection(firmware, telemetry)
            {
                InputReportLength  = reportLength,
                OutputReportLength = reportLength
            };

            using var device = CreateDevice(connection);

            // Act
            var initialized = device.Initialize();
            var refreshed   = device.Refresh();

            // Assert
            Assert.IsTrue(initialized);
            Assert.IsTrue(refreshed);

            Assert.AreEqual("0x42", device.FirmwareVersion);
            Assert.AreEqual(PSUProtocol.CoolerMasterXGPlusHID, device.Protocol);

            Assert.HasCount(3, device.Sensors);

            AssertTelemetry(device, fanSpeed, power, temperature);

            AssertRequest(firmware, 0x01, reportLength);
            AssertRequest(telemetry, 0x06, reportLength);

            Assert.AreEqual(2, connection.OpenCount);
            Assert.AreEqual(1, firmware.ReadCount);
            Assert.AreEqual(1, telemetry.ReadCount);
            Assert.AreEqual(1, firmware.DisposeCount);
            Assert.AreEqual(1, telemetry.DisposeCount);
        }

        /// <summary>
        /// Clears previously decoded sensor values when any telemetry value exceeds its accepted range.
        /// </summary>
        /// <param name="fanSpeed">The reported fan speed in revolutions per minute.</param>
        /// <param name="power">The reported total power in watts.</param>
        /// <param name="temperature">The reported temperature in degrees Celsius.</param>
        [TestMethod]
        [DataRow(5000, 100, 40)]
        [DataRow(65535, 100, 40)]
        [DataRow(1000, 2000, 40)]
        [DataRow(1000, 65535, 40)]
        [DataRow(1000, 100, 150)]
        [DataRow(1000, 100, 65535)]
        public void InvalidTelemetryClearsAllPreviousSensorValues(int fanSpeed, int power, int temperature)
        {
            // Arrange
            var valid           = new CoolerMasterXGPlusTestStream(CreateTelemetryReport(1000, 100, 40));
            var invalid         = new CoolerMasterXGPlusTestStream(CreateTelemetryReport(fanSpeed, power, temperature));
            var connection      = new CoolerMasterXGPlusTestConnection(valid, invalid);

            using var device = CreateDevice(connection);

            Assert.IsTrue(device.Refresh());

            AssertTelemetry(device, 1000, 100, 40);

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsFalse(refreshed);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            AssertRequest(invalid, 0x06, 64);

            Assert.AreEqual(1, invalid.DisposeCount);
        }

        /// <summary>
        /// Skips foreign headers, commands, and report kinds on the original request stream.
        /// </summary>
        [TestMethod]
        public void RefreshConsumesForeignReportsBeforeMatchingTelemetry()
        {
            // Arrange
            var wrongHeader     = CreateTelemetryReport(1000, 100, 40);
            var wrongCommand    = CreateTelemetryReport(1000, 100, 40);
            var wrongKind       = CreateTelemetryReport(1000, 100, 40);

            wrongHeader[1]  = 0x81;
            wrongCommand[2] = 0x01;
            wrongKind[3]    = 0x01;

            var stream = new CoolerMasterXGPlusTestStream(
                wrongHeader,
                wrongCommand,
                wrongKind,
                CreateTelemetryReport(1025, 258, 41));

            var connection = new CoolerMasterXGPlusTestConnection(stream);

            using var device = CreateDevice(connection);

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsTrue(refreshed);

            AssertTelemetry(device, 1025, 258, 41);

            Assert.AreEqual(1, connection.OpenCount);
            Assert.AreEqual(4, stream.ReadCount);

            AssertRequest(stream, 0x06, 64);

            Assert.AreEqual(1, stream.DisposeCount);

            Assert.IsNotEmpty(stream.ReadTimeouts);

            Assert.IsTrue(stream.ReadTimeouts.All(timeout => timeout > 0 && timeout <= 1500));
            Assert.IsTrue(stream.WriteTimeouts.All(timeout => timeout > 0 && timeout <= 1500));
        }

        /// <summary>
        /// Stops reading after four foreign reports even when matching telemetry follows.
        /// </summary>
        [TestMethod]
        public void RefreshRejectsMatchingReportAfterReadLimit()
        {
            // Arrange
            var foreign         = CreateFirmwareReport();
            var stream          = new CoolerMasterXGPlusTestStream(foreign, foreign, foreign, foreign, CreateTelemetryReport(1000, 100, 40));
            var connection      = new CoolerMasterXGPlusTestConnection(stream);

            using var device = CreateDevice(connection);

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsFalse(refreshed);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            Assert.AreEqual(1, connection.OpenCount);
            Assert.AreEqual(4, stream.ReadCount);

            AssertRequest(stream, 0x06, 64);

            Assert.AreEqual(1, stream.DisposeCount);
        }

        /// <summary>
        /// Rejects truncated firmware responses using the actual byte count returned by the stream.
        /// </summary>
        /// <param name="length">The number of firmware response bytes available.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(4)]
        [DataRow(5)]
        [DataRow(9)]
        public void InitializeRejectsTruncatedFirmwareReports(int length)
        {
            // Arrange
            var stream          = new CoolerMasterXGPlusTestStream(CreateFirmwareReport().Take(length).ToArray());
            var connection      = new CoolerMasterXGPlusTestConnection(stream);

            using var device = CreateDevice(connection);

            // Act
            var initialized = device.Initialize();

            // Assert
            Assert.IsFalse(initialized);
            Assert.IsTrue(string.IsNullOrEmpty(device.FirmwareVersion));

            AssertRequest(stream, 0x01, 64);

            Assert.AreEqual(1, connection.OpenCount);
            Assert.AreEqual(1, stream.DisposeCount);
        }

        /// <summary>
        /// Rejects short telemetry reports or frames with an invalid report identifier.
        /// </summary>
        /// <param name="length">The number of response bytes available.</param>
        /// <param name="reportID">The response report identifier.</param>
        [TestMethod]
        [DataRow(0, 0)]
        [DataRow(4, 0)]
        [DataRow(9, 0)]
        [DataRow(10, 1)]
        public void RefreshRejectsIncompleteReportsOrUnexpectedReportID(int length, int reportID)
        {
            // Arrange
            var report          = CreateTelemetryReport(1000, 100, 40);

            report[0] = (byte)reportID;

            var stream     = new CoolerMasterXGPlusTestStream(report.Take(length).ToArray());
            var connection = new CoolerMasterXGPlusTestConnection(stream);

            using var device = CreateDevice(connection);

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsFalse(refreshed);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            AssertRequest(stream, 0x06, 64);

            Assert.AreEqual(1, connection.OpenCount);
            Assert.AreEqual(1, stream.DisposeCount);
        }

        /// <summary>
        /// Reports unavailable streams as failed operations, clearing telemetry from an earlier refresh.
        /// </summary>
        [TestMethod]
        public void MissingStreamClearsTelemetryAndRejectsInitialization()
        {
            // Arrange
            var connection      = new CoolerMasterXGPlusTestConnection(new CoolerMasterXGPlusTestStream(CreateTelemetryReport(1000, 100, 40)));

            using var device = CreateDevice(connection);

            Assert.IsTrue(device.Refresh());

            // Act
            var refreshed   = device.Refresh();
            var initialized = device.Initialize();

            // Assert
            Assert.IsFalse(refreshed);
            Assert.IsFalse(initialized);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            Assert.AreEqual(3, connection.OpenCount);
        }

        /// <summary>
        /// Rejects invalid report sizes or a nonpositive command timeout before opening the connection.
        /// </summary>
        /// <param name="inputLength">The input report size in bytes.</param>
        /// <param name="outputLength">The output report size in bytes.</param>
        /// <param name="timeout">The command timeout in milliseconds.</param>
        [TestMethod]
        [DataRow(63, 64, 1500)]
        [DataRow(64, 63, 1500)]
        [DataRow(64, 64, 0)]
        [DataRow(64, 64, -1)]
        public void InvalidReportSizesOrTimeoutPreventTransportAccess(int inputLength, int outputLength, int timeout)
        {
            // Arrange

            var connection      = new CoolerMasterXGPlusTestConnection
            {
                InputReportLength  = inputLength,
                OutputReportLength = outputLength
            };

            using var device = new CoolerMasterXGPlusPSUDevice(
                new HIDDevice("cooler-master-xg-plus-test", 64, 64),
                new PSUHardwareProviderOptions
                {
                    IOTimeoutMilliseconds = timeout,
                    HIDConnectionFactory = new FixedPSUHIDConnectionFactory(connection)
                });

            // Act
            var initialized = device.Initialize();
            var refreshed   = device.Refresh();

            // Assert
            Assert.IsFalse(initialized);
            Assert.IsFalse(refreshed);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            Assert.AreEqual(0, connection.OpenCount);
        }

        /// <summary>
        /// Converts opening, writing and reading failures into unsuccessful refresh results.
        /// </summary>
        /// <param name="stage">Zero selects opening; one selects writing; two selects reading.</param>
        /// <param name="failure">Zero selects an I/O error; one selects a timeout; two selects denied access.</param>
        [TestMethod]
        [DataRow(0, 0)]
        [DataRow(0, 1)]
        [DataRow(0, 2)]
        [DataRow(1, 0)]
        [DataRow(1, 1)]
        [DataRow(1, 2)]
        [DataRow(2, 0)]
        [DataRow(2, 1)]
        [DataRow(2, 2)]
        public void RefreshHandlesTransportExceptions(int stage, int failure)
        {
            // Arrange
            var successful      = new CoolerMasterXGPlusTestStream(CreateTelemetryReport(1000, 100, 40));
            var failing         = new CoolerMasterXGPlusTestStream(CreateTelemetryReport(1000, 100, 40));
            var connection      = new CoolerMasterXGPlusTestConnection(successful, failing);
            var exception       = CreateTransportException(failure);

            using var device = CreateDevice(connection);

            Assert.IsTrue(device.Refresh());

            if (stage == 0)
            {
                connection.OpenException = exception;
            }
            else if (stage == 1)
            {
                failing.WriteException = exception;
            }
            else
            {
                failing.ReadException = exception;
            }

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsFalse(refreshed);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            Assert.AreEqual(2, connection.OpenCount);
            Assert.AreEqual(stage == 0 ? 0 : 1, failing.DisposeCount);
            Assert.AreEqual(stage == 0 ? 0 : 1, failing.WriteCount);
            Assert.AreEqual(stage == 2 ? 1 : 0, failing.ReadCount);
        }

        /// <summary>
        /// Keeps fan control unavailable when writes are enabled in provider options.
        /// </summary>
        [TestMethod]
        public void EnablingWritesDoesNotCreateFanControlCommands()
        {
            // Arrange
            var stream          = new CoolerMasterXGPlusTestStream(CreateTelemetryReport(1000, 100, 40));
            var connection      = new CoolerMasterXGPlusTestConnection(stream);

            using var device = new CoolerMasterXGPlusPSUDevice(
                new HIDDevice("cooler-master-xg-plus-test", 64, 64),
                new PSUHardwareProviderOptions
                {
                    EnableFanControlWrites = true,
                    HIDConnectionFactory = new FixedPSUHIDConnectionFactory(connection)
                });

            // Act
            var refreshed = device.Refresh();
            var manual    = device.TrySetManualFanDutyPercent(null, 50);
            var automatic = device.TrySetAutomaticFanControl(null);
            var mode      = device.TrySetFanControlMode(null, FanControlMode.ManualDuty);

            // Assert
            Assert.IsTrue(refreshed);

            Assert.IsEmpty(device.FanControls);

            Assert.IsFalse(manual);
            Assert.IsFalse(automatic);
            Assert.IsFalse(mode);

            Assert.AreEqual(1, connection.OpenCount);

            AssertRequest(stream, 0x06, 64);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates an XG Plus parser using a synthetic HID path with 64-byte reports.
        /// </summary>
        /// <param name="connection">The synthetic report connection for this device.</param>
        /// <returns>The device with the supplied report connection.</returns>
        private static CoolerMasterXGPlusPSUDevice CreateDevice(IHIDReportConnection connection)
        {
            return new CoolerMasterXGPlusPSUDevice(
                new HIDDevice("cooler-master-xg-plus-test", 64, 64),
                new PSUHardwareProviderOptions
                {
                    HIDConnectionFactory = new FixedPSUHIDConnectionFactory(connection)
                });
        }

        /// <summary>
        /// Creates a firmware response containing revision 0x42.
        /// </summary>
        /// <returns>A ten-byte firmware response including report identifier zero.</returns>
        private static byte[] CreateFirmwareReport()
        {
            return new byte[] { 0x00, 0x80, 0x01, 0x03, 0x42, 0, 0, 0, 0, 0 };
        }

        /// <summary>
        /// Encodes fan speed, total power, and temperature into a telemetry response.
        /// </summary>
        /// <param name="fanSpeed">The fan speed in revolutions per minute.</param>
        /// <param name="power">The total power in watts.</param>
        /// <param name="temperature">The temperature in degrees Celsius.</param>
        /// <returns>A ten-byte response with little-endian unsigned fields.</returns>
        private static byte[] CreateTelemetryReport(int fanSpeed, int power, int temperature)
        {
            return new byte[]
            {
                0x00, 0x80, 0x06, 0x03,
                (byte)fanSpeed, (byte)(fanSpeed >> 8),
                (byte)power, (byte)(power >> 8),
                (byte)temperature, (byte)(temperature >> 8)
            };
        }

        /// <summary>
        /// Checks all three sensor values, their shared units, and their stable identifier suffixes.
        /// </summary>
        /// <param name="device">The parser exposing the sensors.</param>
        /// <param name="fanSpeed">The expected fan speed in revolutions per minute.</param>
        /// <param name="power">The expected total power in watts.</param>
        /// <param name="temperature">The expected temperature in degrees Celsius.</param>
        private static void AssertTelemetry(CoolerMasterXGPlusPSUDevice device, int fanSpeed, int power, int temperature)
        {
            var fan               = device.Sensors.Single(sensor => sensor.SensorType == SensorType.Fan);
            var totalPower        = device.Sensors.Single(sensor => sensor.SensorType == SensorType.Power);
            var temperatureSensor = device.Sensors.Single(sensor => sensor.SensorType == SensorType.Temperature);

            Assert.AreEqual((double?)fanSpeed, fan.Value);
            Assert.AreEqual((double?)power, totalPower.Value);
            Assert.AreEqual((double?)temperature, temperatureSensor.Value);
            Assert.AreEqual(HardwareUnits.RevolutionsPerMinute, fan.Unit);
            Assert.AreEqual(HardwareUnits.Watts, totalPower.Unit);
            Assert.AreEqual(HardwareUnits.Celsius, temperatureSensor.Unit);

            Assert.IsTrue(fan.ID.EndsWith("Fan", StringComparison.Ordinal));
            Assert.IsTrue(totalPower.ID.EndsWith("TotalPower", StringComparison.Ordinal));
            Assert.IsTrue(temperatureSensor.ID.EndsWith("Temperature", StringComparison.Ordinal));
        }

        /// <summary>
        /// Checks that one padded reading request was written to a report stream.
        /// </summary>
        /// <param name="stream">The stream recording the request.</param>
        /// <param name="command">The expected reading command.</param>
        /// <param name="length">The expected report size in bytes.</param>
        private static void AssertRequest(CoolerMasterXGPlusTestStream stream, byte command, int length)
        {
            Assert.AreEqual(1, stream.WriteCount);

            Assert.HasCount(1, stream.Writes);

            var expected = new byte[length];

            expected[1] = 0x80;
            expected[2] = command;
            expected[3] = 0x01;

            CollectionAssert.AreEqual(expected, stream.Writes[0]);
        }

        /// <summary>
        /// Creates one of the three transport exceptions handled by the protocol parser.
        /// </summary>
        /// <param name="failure">Zero selects an I/O error; one selects a timeout; other values select denied access.</param>
        /// <returns>The selected exception instance.</returns>
        private static Exception CreateTransportException(int failure)
        {
            switch (failure)
            {
                case 0:
                {
                    return new IOException("Simulated HID I/O failure.");
                }
                case 1:
                {
                    return new TimeoutException("Simulated HID timeout.");
                }
                default:
                {
                    return new UnauthorizedAccessException("Simulated HID access failure.");
                }
            }
        }

        #endregion
    }
}
