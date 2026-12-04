// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.UPS.Hardware;
using BlackSharp.Hardware.UPS.Protocol;
using BlackSharp.Hardware.UPS.Provider;

namespace BlackSharp.Hardware.UPS.Tests.Provider
{
    /// <summary>
    /// Checks UPS identity/sensor discovery plus retention or removal after scripted NUT scans.
    /// </summary>
    [TestClass]
    public sealed class UPSHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Checks UPS identity, sensor identifiers and selected readings from LIST responses.
        /// Verifies that discovery sends only the two expected read commands.
        /// </summary>
        [TestMethod]
        public void DiscoverHardwareReadsUPSVariablesWithoutSendingWrites()
        {
            // Arrange
            var connections = new ScriptedNUTConnectionFactory(
                "BEGIN LIST UPS\nUPS desk \"Desk UPS\"\nEND LIST UPS\n",
                "BEGIN LIST VAR desk\n"
                + "VAR desk ups.mfr \"Example\"\n"
                + "VAR desk ups.model \"UPS-1\"\n"
                + "VAR desk battery.charge \"83.5\"\n"
                + "VAR desk battery.runtime \"1200\"\n"
                + "VAR desk ups.load \"42\"\n"
                + "VAR desk input.voltage \"230.1\"\n"
                + "VAR desk output.voltage \"229.9\"\n"
                + "VAR desk ups.status \"OB LB\"\n"
                + "END LIST VAR desk\n");

            var provider = new UPSHardwareProvider(
                new UPSHardwareProviderOptions { TimeoutMilliseconds = int.MaxValue },
                connections);

            // Act
            var hardware = provider.DiscoverHardware().Single();

            // Assert
            Assert.AreEqual(HardwareType.UPS, hardware.HardwareType);

            Assert.AreEqual("Desk UPS", hardware.Name);
            Assert.AreEqual("Example" , hardware.Manufacturer);
            Assert.AreEqual("UPS-1"   , hardware.Model);

            var sensorPrefix = HardwareIDUtilities.CombineSegments(hardware.ID, HardwareIDSegments.Sensor);

            var expectedSensorIDs = new[]
            {
                HardwareIDUtilities.CombineSegments(sensorPrefix, HardwareSensorID.Level  (nameof(SensorNameKey.ChargeLevel           ))),
                HardwareIDUtilities.CombineSegments(sensorPrefix, HardwareSensorID.Time   (nameof(SensorNameKey.RemainingTimeEstimated))),
                HardwareIDUtilities.CombineSegments(sensorPrefix, HardwareSensorID.Load   (nameof(SensorNameKey.Load                  ))),
                HardwareIDUtilities.CombineSegments(sensorPrefix, HardwareSensorID.Voltage(nameof(SensorNameKey.InputVoltage          ))),
                HardwareIDUtilities.CombineSegments(sensorPrefix, HardwareSensorID.Voltage(nameof(SensorNameKey.OutputVoltage         ))),
                HardwareIDUtilities.CombineSegments(sensorPrefix, HardwareSensorID.Status (nameof(SensorNameKey.OnBattery             ))),
            };

            CollectionAssert.AreEquivalent(expectedSensorIDs, hardware.Sensors.Select(sensor => sensor.ID).ToArray());

            Assert.AreEqual(83.5, hardware.Sensors.Single(sensor => sensor.ID == expectedSensorIDs[0]).Value);
            Assert.AreEqual(1D, hardware.Sensors.Single(sensor => sensor.ID == expectedSensorIDs[5]).Value);

            CollectionAssert.AreEqual(new[] { "LIST UPS\n", "LIST VAR desk\n" }, connections.Commands);
        }

        /// <summary>
        /// Verifies that a failed query clears stale readings. Recovery reuses the existing sensors.
        /// </summary>
        [TestMethod]
        public void RefreshClearsStaleReadingsAndRecoversWithTheSameSensors()
        {
            // Arrange
            var connections = new ScriptedNUTConnectionFactory(
                "BEGIN LIST UPS\nUPS desk \"Unavailable\"\nEND LIST UPS\n",
                "BEGIN LIST VAR desk\n"
                + "VAR desk input.voltage \"230.1\"\n"
                + "VAR desk ups.status \"OL CHRG\"\n"
                + "END LIST VAR desk\n",
                "ERR DRIVER-NOT-CONNECTED\n",
                "BEGIN LIST VAR desk\n"
                + "VAR desk input.voltage \"not a reading\"\n"
                + "VAR desk ups.status \"OB LB\"\n"
                + "END LIST VAR desk\n");

            var provider = new UPSHardwareProvider(
                new UPSHardwareProviderOptions { TimeoutMilliseconds = int.MaxValue },
                connections);

            var hardware  = (UPSHardware)provider.DiscoverHardware().Single();
            var voltage   = hardware.Sensors.Single(sensor => sensor.SensorType == SensorType.Voltage);
            var onBattery = hardware.Sensors.Single(sensor => sensor.SensorType == SensorType.Other);

            var initialVoltage   = voltage.Value;
            var initialOnBattery = onBattery.Value;

            // Act
            hardware.Refresh();

            var failedRefreshSucceeded = hardware.LastRefreshSucceeded;
            var voltageAfterFailure    = voltage.Value;
            var statusAfterFailure     = onBattery.Value;

            hardware.Refresh();

            // Assert
            Assert.AreEqual("desk", hardware.Name);
            Assert.AreEqual(230.1D, initialVoltage);
            Assert.AreEqual(0D, initialOnBattery);
            Assert.IsFalse(failedRefreshSucceeded);
            Assert.IsNull(voltageAfterFailure);
            Assert.IsNull(statusAfterFailure);
            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.IsNull(voltage.Value);
            Assert.AreEqual(1D, onBattery.Value);
            Assert.AreSame(onBattery, hardware.Sensors.Single(sensor => sensor.SensorType == SensorType.Other));
        }

        /// <summary>
        /// Verifies that rediscovery keeps healthy UPS instances and batch polling continues after one UPS fails.
        /// </summary>
        [TestMethod]
        public void RediscoveryReusesDevicesAndRefreshKeepsIndependentReadings()
        {
            // Arrange
            const string upsList = "BEGIN LIST UPS\nUPS first \"First UPS\"\nEND LIST UPS\n";

            var transport = new ScriptedNUTConnectionFactory(
                upsList,
                "BEGIN LIST VAR first\nVAR first battery.charge \"85\"\nEND LIST VAR first\n",
                upsList,
                "ERR DRIVER-NOT-CONNECTED\n");

            var otherTransport = new ScriptedNUTConnectionFactory(
                "BEGIN LIST VAR second\nVAR second battery.charge \"65\"\nEND LIST VAR second\n");

            var options  = new UPSHardwareProviderOptions { TimeoutMilliseconds = int.MaxValue };
            var provider = new UPSHardwareProvider(options, transport);
            var other    = new UPSHardware(new NUTClient(options, otherTransport), "fixture", 3493, "second", "Second UPS");

            // Act
            var initial      = provider.DiscoverHardware().Single();
            var rediscovered = provider.RediscoverHardware().Single();

            provider.RefreshHardware(new[] { rediscovered, other });
            provider.RefreshHardware(Array.Empty<IHardware>());

            // Assert
            Assert.AreSame(initial, rediscovered);
            Assert.IsFalse(((UPSHardware)rediscovered).LastRefreshSucceeded);
            Assert.IsNull(rediscovered.Sensors.Single().Value);
            Assert.IsTrue(other.LastRefreshSucceeded);
            Assert.AreEqual(65D, other.Sensors.Single().Value);
            CollectionAssert.AreEqual(
                new[] { "LIST UPS\n", "LIST VAR first\n", "LIST UPS\n", "LIST VAR first\n" },
                transport.Commands);
            CollectionAssert.AreEqual(new[] { "LIST VAR second\n" }, otherTransport.Commands);
        }

        /// <summary>
        /// Checks that failed/incomplete scans retain the existing UPS with no change event.
        /// A subsequent complete empty scan removes the UPS with one change event.
        /// </summary>
        /// <param name="failedResponse">The error or incomplete list returned by the failed scan, or null for a failed connection.</param>
        [TestMethod]
        [DataRow(null)]
        [DataRow("ERR DRIVER-NOT-CONNECTED\n")]
        [DataRow("BEGIN LIST UPS\n")]
        public void RediscoveryDistinguishesUnavailableServerFromRemovedUPS(string failedResponse)
        {
            // Arrange
            var connections = new ScriptedNUTConnectionFactory(
                "BEGIN LIST UPS\nUPS desk \"Desk UPS\"\nEND LIST UPS\n",
                "BEGIN LIST VAR desk\nVAR desk battery.charge \"80\"\nEND LIST VAR desk\n",
                failedResponse,
                "BEGIN LIST UPS\nEND LIST UPS\n");

            // The scripted transport requires no socket timeout.
            var provider = new UPSHardwareProvider(
                new UPSHardwareProviderOptions { TimeoutMilliseconds = int.MaxValue },
                connections);

            int changes = 0;
            provider.HardwareChanged += (_, _) => ++changes;

            // Act
            var initial             = provider.DiscoverHardware();
            var afterFailure        = provider.RediscoverHardware();
            var changesAfterFailure = changes;
            var afterRemoval        = provider.RediscoverHardware();

            // Assert
            Assert.HasCount(1, initial);
            Assert.HasCount(1, afterFailure);

            Assert.AreSame(initial[0], afterFailure[0]);

            Assert.IsEmpty(afterRemoval);
            Assert.IsEmpty(provider.Hardware);

            Assert.AreEqual(0, changesAfterFailure);
            Assert.AreEqual(1, changes);

            var expectedCommands = failedResponse == null
                ? new[] { "LIST UPS\n", "LIST VAR desk\n", "LIST UPS\n" }
                : new[] { "LIST UPS\n", "LIST VAR desk\n", "LIST UPS\n", "LIST UPS\n" };

            CollectionAssert.AreEqual(expectedCommands, connections.Commands);
        }

        #endregion
    }
}
