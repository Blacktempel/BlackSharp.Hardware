// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Protocols.Nzxt;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Nzxt
{
    /// <summary>
    /// Verifies GRID+ V3 device exchanges using synthetic reports.
    /// </summary>
    [TestClass]
    public sealed class NZXTGridV3DeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies a device whose report stream cannot be opened publishes no phantom fans.
        /// </summary>
        [TestMethod]
        public void InitializationRejectsAnUnavailableConnection()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(21, 65);
            connection.Enqueue(null);

            var descriptor = HIDDeviceTestFactory.Create("fixture-grid", 0x1E71, 0x1711, 21, 65);
            using var device = new NZXTGridV3Device(descriptor, new CoolerHardwareProviderOptions(), connection);

            // Act
            var initialized = device.Initialize();

            // Assert
            Assert.IsFalse(initialized);

            Assert.IsEmpty(device.Sensors);
            Assert.IsEmpty(device.FanControls);
            Assert.IsEmpty(connection.Writes);

            Assert.AreEqual(0, connection.RemainingSessions);
        }

        /// <summary>
        /// Requires firmware metadata during initialization.
        /// </summary>
        [TestMethod]
        public void InitializationRequiresFirmwareMetadata()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(21, 65);
            var status     = CreateStatus(960);
            status[11] = 0;
            status[14] = 0;

            connection.Enqueue(status);

            var descriptor = HIDDeviceTestFactory.Create("fixture-grid", 0x1E71, 0x1711, 21, 65);
            using var device = new NZXTGridV3Device(descriptor, new CoolerHardwareProviderOptions(), connection);

            // Act
            var initialized = device.Initialize();

            // Assert
            Assert.IsFalse(initialized);
            Assert.IsEmpty(device.Sensors);
            Assert.IsEmpty(device.FanControls);

            CollectionAssert.AreEqual(new byte[] { 0x5C, 0x5D, 0x59 }, connection.Writes.Select(report => report[1]).ToArray());
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        /// <summary>
        /// Verifies a write changes only the addressed fan and its cached duty survives a temporary telemetry failure.
        /// </summary>
        [TestMethod]
        public void FanDutyIsRetainedAcrossAnUnavailableStatusReport()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(21, 65);
            connection.Enqueue(CreateStatus(950));
            connection.Enqueue(CreateStatus(980));
            connection.Enqueue();
            connection.Enqueue(new byte[21]);
            connection.Enqueue(CreateStatus(1250));

            var descriptor = HIDDeviceTestFactory.Create("fixture-grid", 0x1E71, 0x1711, 21, 65);
            var options    = new CoolerHardwareProviderOptions { EnableFanControlWrites = true };

            using var device = new NZXTGridV3Device(descriptor, options, connection);

            // Act
            var initialized = device.Initialize();
            var fan         = device.FanControls[2];
            var fanSensor   = device.Sensors.Single(sensor => sensor.ID == fan.SensorID);
            var dutySensor  = device.Sensors.Single(sensor => sensor.ID.EndsWith("/Duty/Fan3", StringComparison.Ordinal));
            var initialRPM  = fanSensor.Value;
            var initialDuty = dutySensor.Value;

            var written = device.TrySetManualFanDutyPercent(fan, 67);
            var failed  = device.Refresh();
            var lostRPM = fanSensor.Value;
            var resumed = device.Refresh();

            // Assert
            Assert.IsTrue(initialized);

            Assert.AreEqual("2.5", device.FirmwareVersion);
            Assert.AreEqual(980D, initialRPM);
            Assert.AreEqual(40D, initialDuty);

            Assert.IsTrue(written);
            Assert.IsFalse(failed);

            Assert.IsNull(lostRPM);
            Assert.IsTrue(resumed);

            Assert.AreEqual(1250D, fanSensor.Value);
            Assert.AreEqual(67D, dutySensor.Value);
            Assert.AreEqual(40D, device.FanControls[1].CurrentDutyPercent);
            Assert.AreEqual(FanControlMode.ManualDuty, fan.CurrentMode);

            var write = connection.Writes.Single(report => report[0] == 0x02);

            CollectionAssert.AreEqual(new byte[] { 0x02, 0x4D, 2, 0, 67 }, write.Take(5).ToArray());

            Assert.HasCount(65, write);
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a status report with firmware metadata and the third channel's speed.
        /// </summary>
        /// <param name="rpm">The third channel's loaded speed.</param>
        /// <returns>The simulated GRID report.</returns>
        private static byte[] CreateStatus(int rpm)
        {
            var report = new byte[21];
            report[ 0] = 0x04;
            report[ 3] = (byte)(rpm >> 8);
            report[ 4] = (byte)rpm;
            report[ 7] = 12;
            report[ 9] = 1;
            report[11] = 2;
            report[14] = 5;
            report[15] = 0x20;

            return report;
        }

        #endregion
    }
}
