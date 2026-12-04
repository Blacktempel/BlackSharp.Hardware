// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Protocols.Thermaltake;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Thermaltake
{
    /// <summary>
    /// Verifies Riing Plus report parsing and per-port command construction.
    /// </summary>
    [TestClass]
    public sealed class ThermaltakeRiingPlusDeviceTests
    {
        #region Public

        /// <summary>
        /// Accepts only the documented Riing Plus HID identities.
        /// </summary>
        [TestMethod]
        public void IsSupported_RequiresRiingPlusIdentity()
        {
            // Arrange
            var riing = HIDDeviceTestFactory.Create("riing", 0x264A, 0x1FA5);
            var other = HIDDeviceTestFactory.Create("other", 0x264A, 0x2135);

            // Act and assert
            Assert.IsTrue(ThermaltakeRiingPlusDevice.IsSupported(riing));
            Assert.IsFalse(ThermaltakeRiingPlusDevice.IsSupported(other));
            Assert.IsFalse(ThermaltakeRiingPlusDevice.IsSupported(null));
        }

        /// <summary>
        /// Decodes only the response to the selected port's fan-data query.
        /// </summary>
        [TestMethod]
        public void TryDecodeFanData_RequiresMatchingPortAndPlausibleValues()
        {
            // Arrange
            var report = new byte[] { 0, 0x33, 0x51, 2, 0, 45, 0xB0, 0x04 };

            // Act
            var decoded = ThermaltakeRiingPlusDevice.TryDecodeFanData(report, 1, out var speed, out var duty);

            // Assert
            Assert.IsTrue(decoded);

            Assert.AreEqual(1200, speed);
            Assert.AreEqual((byte)45, duty);

            Assert.IsFalse(ThermaltakeRiingPlusDevice.TryDecodeFanData(report, 0, out _, out _));

            report[5] = 101;

            Assert.IsFalse(ThermaltakeRiingPlusDevice.TryDecodeFanData(report, 1, out _, out _));
        }

        /// <summary>
        /// Encodes a volatile speed change for just one port.
        /// </summary>
        [TestMethod]
        public void CreateSpeedReport_DoesNotSaveProfile()
        {
            // Act
            var report = ThermaltakeRiingPlusDevice.CreateSpeedReport(4, 60);

            // Assert
            CollectionAssert.AreEqual(new byte[] { 0, 0x32, 0x51, 5, 0x01, 60 }, report);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ThermaltakeRiingPlusDevice.CreateSpeedReport(5, 60));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ThermaltakeRiingPlusDevice.CreateSpeedReport(0, 101));
        }

        /// <summary>
        /// Verifies that an unacknowledged write restores the saved duty and preserves the displayed value.
        /// </summary>
        [TestMethod]
        public void RejectedDutyCommandSendsTheCapturedDutyBackToTheSamePort()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection();
            var wrongPort  = new byte[] { 0, 0x33, 0x51, 2, 0, 45, 0xB0, 0x04 };
            var status     = new byte[] { 0, 0x33, 0x51, 1, 0, 41, 0xB0, 0x04 };

            connection.Enqueue(wrongPort, status);
            connection.Enqueue(null);
            connection.Enqueue(null);
            connection.Enqueue(null);
            connection.Enqueue(null);
            connection.Enqueue(status);
            connection.Enqueue(new byte[] { 0, 0x32, 0x51, 0x00 });
            connection.Enqueue(new byte[] { 0, 0x32, 0x51, 0xFC });

            var descriptor = HIDDeviceTestFactory.Create("test-riing-controller", 0x264A, 0x1FA5, 64, 64);
            var options    = new CoolerHardwareProviderOptions { EnableFanControlWrites = true };

            using var device = new ThermaltakeRiingPlusDevice(descriptor, options, connection);

            var state = (ICoolerDeviceFanControlState)device;

            // Act
            var initialized = device.Initialize();
            var control     = device.FanControls[0];
            var captured    = state.TryCaptureFanControlState(control);
            var changed     = device.TrySetManualFanDutyPercent(control, 10);
            var restored    = state.TryRestoreFanControlState();

            // Assert
            Assert.IsTrue(initialized);
            Assert.IsTrue(captured);
            Assert.IsFalse(changed);
            Assert.IsTrue(restored);

            Assert.AreEqual(41D, control.CurrentDutyPercent);
            Assert.IsNull(device.FanControls[1].CurrentDutyPercent);
            Assert.HasCount(4, connection.Writes);

            CollectionAssert.AreEqual(new byte[] { 0, 0x33, 0x51, 1 }, connection.Writes[0].Take(4).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0, 0x32, 0x51, 1, 0x01, 20 }, connection.Writes[2].Take(6).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0, 0x32, 0x51, 1, 0x01, 41 }, connection.Writes[3].Take(6).ToArray());
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        /// <summary>
        /// Verifies a port's unavailable readings are removed independently of a responding port.
        /// </summary>
        [TestMethod]
        public void RefreshClearsOnlyPortsThatDidNotReply()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection();
            var first      = new byte[] { 0, 0x33, 0x51, 1, 0, 41, 0xB0, 0x04 };
            var second     = new byte[] { 0, 0x33, 0x51, 2, 0, 62, 0xDC, 0x05 };
            connection.Enqueue(first);
            connection.Enqueue(second);
            connection.Enqueue(null);
            connection.Enqueue(null);
            connection.Enqueue(null);

            connection.Enqueue(second, second, second);
            connection.Enqueue(second);
            connection.Enqueue(null);
            connection.Enqueue(null);
            connection.Enqueue(null);

            using var device = new ThermaltakeRiingPlusDevice(
                HIDDeviceTestFactory.Create("fixture-riing", 0x264A, 0x1FA5, 64, 64),
                new CoolerHardwareProviderOptions(), connection);

            Assert.IsTrue(device.Initialize());
            Assert.AreEqual(41D, device.FanControls[0].CurrentDutyPercent);

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsTrue(refreshed);
            Assert.IsNull(device.FanControls[0].CurrentDutyPercent);

            Assert.AreEqual(FanControlMode.Unknown, device.FanControls[0].CurrentMode);
            Assert.AreEqual(62D, device.FanControls[1].CurrentDutyPercent);
            Assert.AreEqual(1500D, device.Sensors.Single(sensor => sensor.ID == device.FanControls[1].SensorID).Value);
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        /// <summary>
        /// Verifies successful restoration of one port is not repeated when a different port must be retried.
        /// </summary>
        [TestMethod]
        public void RestoreRetriesOnlyThePortThatDidNotAcknowledge()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection();
            var first      = new byte[] { 0, 0x33, 0x51, 1, 0, 41, 0xB0, 0x04 };
            var second     = new byte[] { 0, 0x33, 0x51, 2, 0, 62, 0xDC, 0x05 };
            var success    = new byte[] { 0, 0x32, 0x51, 0xFC };

            connection.Enqueue(first);
            connection.Enqueue(second);
            connection.Enqueue(null);
            connection.Enqueue(null);
            connection.Enqueue(null);
            connection.Enqueue(first);
            connection.Enqueue(second);
            connection.Enqueue(success);
            connection.Enqueue(success);
            connection.Enqueue();
            connection.Enqueue(success);
            connection.Enqueue(success);

            using var device = new ThermaltakeRiingPlusDevice(
                HIDDeviceTestFactory.Create("fixture-riing", 0x264A, 0x1FA5, 64, 64),
                new CoolerHardwareProviderOptions { EnableFanControlWrites = true }, connection);

            Assert.IsTrue(device.Initialize());
            var state = (ICoolerDeviceFanControlState)device;
            var fan1  = device.FanControls[0];
            var fan2  = device.FanControls[1];

            // Act
            var refused = device.TrySetManualFanDutyPercent(fan1, 80);

            Assert.IsTrue(state.TryCaptureFanControlState(fan1));
            Assert.IsTrue(state.TryCaptureFanControlState(fan1));
            Assert.IsTrue(state.TryCaptureFanControlState(fan2));
            Assert.IsTrue(device.TrySetManualFanDutyPercent(fan1, 80));
            Assert.IsTrue(device.TrySetManualFanDutyPercent(fan2, 75));

            var partiallyRestored = state.TryRestoreFanControlState();
            var pendingDuty       = fan1.CurrentDutyPercent;
            var restoredDuty      = fan2.CurrentDutyPercent;
            var restored          = state.TryRestoreFanControlState();

            // Assert
            Assert.IsFalse(refused);
            Assert.IsFalse(partiallyRestored);

            Assert.AreEqual(80D, pendingDuty);
            Assert.AreEqual(62D, restoredDuty);

            Assert.IsTrue(restored);
            Assert.AreEqual(41D, fan1.CurrentDutyPercent);

            var writes = connection.Writes.Where(report => report[1] == 0x32).ToArray();

            CollectionAssert.AreEqual(new byte[] { 1, 2, 1,  2,  1 }, writes.Select(report => report[3]).ToArray());
            CollectionAssert.AreEqual(new byte[] { 80,75,41, 62, 41 }, writes.Select(report => report[5]).ToArray());
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        #endregion
    }
}
