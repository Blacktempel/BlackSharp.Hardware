// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Protocols.Asus;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Asus
{
    /// <summary>
    /// Verifies Ryujin III identity, telemetry and fan control.
    /// </summary>
    [TestClass]
    public sealed class AsusRyujinIIIDeviceTests
    {
        #region Public

        /// <summary>
        /// Limits the protocol to documented Ryujin III product identifiers.
        /// </summary>
        [TestMethod]
        public void IsSupported_RejectsOtherAsusHIDDevices()
        {
            // Arrange
            var extreme = HIDDeviceTestFactory.Create("extreme", 0x0B05, 0x1BCB);
            var white   = HIDDeviceTestFactory.Create("white"  , 0x0B05, 0x1ADA);
            var other   = HIDDeviceTestFactory.Create("other"  , 0x0B05, 0x1988);

            // Act and assert
            Assert.IsTrue(AsusRyujinIIIDevice.IsSupported(extreme));
            Assert.IsTrue(AsusRyujinIIIDevice.IsSupported(white));

            Assert.IsFalse(AsusRyujinIIIDevice.IsSupported(other));
            Assert.IsFalse(AsusRyujinIIIDevice.IsSupported(null));
        }

        /// <summary>
        /// Reads liquid temperature and both measured tachometer values at their protocol offsets.
        /// </summary>
        [TestMethod]
        public void TryDecodeStatus_RequiresValidatedStatusReport()
        {
            // Arrange
            var report = new byte[65];
            report[0] = 0xEC;
            report[1] = 0x19;
            report[5] = 29;
            report[6] = 9;
            report[7] = 0xEC;
            report[8] = 0x04;
            report[10] = 0x66;
            report[11] = 0x03;

            // Act
            var decoded = AsusRyujinIIIDevice.TryDecodeStatus(report, out var temperature, out var pumpRPM, out var fanRPM);

            // Assert
            Assert.IsTrue(decoded);

            Assert.AreEqual(29.9, temperature, 0.001);
            Assert.AreEqual(1260, pumpRPM);
            Assert.AreEqual(870, fanRPM);

            Assert.IsFalse(AsusRyujinIIIDevice.TryDecodeStatus(new byte[5], out _, out _, out _));

            report[1] = 0;

            Assert.IsFalse(AsusRyujinIIIDevice.TryDecodeStatus(report, out _, out _, out _));
        }

        /// <summary>
        /// Verifies rejection of invalid duty reports.
        /// </summary>
        [TestMethod]
        public void TryDecodeDuty_UsesPumpAndFanDutyFields()
        {
            // Arrange
            var report = new byte[] { 0xEC, 0x1A, 0, 0, 30, 65 };

            // Act
            var decoded = AsusRyujinIIIDevice.TryDecodeDuty(report, out var pumpDuty, out var fanDuty);

            // Assert
            Assert.IsTrue(decoded);

            Assert.AreEqual(30, pumpDuty);
            Assert.AreEqual(65, fanDuty);

            report[5] = 101;

            Assert.IsFalse(AsusRyujinIIIDevice.TryDecodeDuty(report, out _, out _));
        }

        /// <summary>
        /// Verifies that refresh skips unrelated reports before combining the matching status and duty reports.
        /// An invalid duty report clears the previous readings.
        /// </summary>
        [TestMethod]
        public void RefreshRequiresBothStatusAndDutyReports()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(65, 65);
            var descriptor = HIDDeviceTestFactory.Create("ryujin", 0x0B05, 0x1AA2, 65, 65);

            connection.Enqueue(new byte[] { 0xEC, 0x21, 0, 0, 0, 0 }, CreateDuty(30, 60), CreateStatus(28));
            connection.Enqueue(CreateDuty(101, 60));
            connection.Enqueue(CreateDuty(35, 65), CreateStatus(32));

            using var device = new AsusRyujinIIIDevice(descriptor, new CoolerHardwareProviderOptions(), connection);

            // Act
            var initialized = device.Initialize();
            var coolant     = device.Sensors.Single(sensor => sensor.SensorType == SensorType.Temperature);
            var firstValue  = coolant.Value;
            var rejected    = device.Refresh();
            var unavailable = coolant.Value;
            var recovered   = device.Refresh();

            // Assert
            Assert.IsTrue(initialized);
            Assert.AreEqual(28D, firstValue);
            Assert.IsFalse(rejected);
            Assert.IsNull(unavailable);
            Assert.IsTrue(recovered);

            Assert.AreEqual(32D, coolant.Value);
            Assert.AreEqual(65D, device.FanControls.Single(control => control.ControlType == ControlType.Fan).CurrentDutyPercent);
            CollectionAssert.AreEqual(new byte[] { 0x9A, 0x99, 0x9A, 0x9A, 0x99 }, connection.Writes.Select(report => report[1]).ToArray());

            Assert.IsTrue(connection.Writes.All(report => report.Length == 65 && report[0] == 0xEC));
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        /// <summary>
        /// Verifies that fan duty can be restored with the pump duty unchanged.
        /// A restoration that fails verification remains eligible for retry.
        /// </summary>
        [TestMethod]
        public void FanDutyRestorePreservesThePumpAndRequiresVerification()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(65, 65);
            var descriptor = HIDDeviceTestFactory.Create("ryujin", 0x0B05, 0x1AA2, 65, 65);
            var options    = new CoolerHardwareProviderOptions { EnableFanControlWrites = true };

            connection.Enqueue(CreateDuty(30, 60), CreateStatus(28));
            connection.Enqueue(CreateDuty(30, 62));
            connection.Enqueue(CreateDuty(40, 62));
            connection.Enqueue();
            connection.Enqueue(CreateDuty(40, 73));
            connection.Enqueue(CreateDuty(47, 73));
            connection.Enqueue();
            connection.Enqueue(CreateDuty(47, 63));
            connection.Enqueue(CreateDuty(52, 63));
            connection.Enqueue();
            connection.Enqueue(CreateDuty(52, 62));

            using var device = new AsusRyujinIIIDevice(descriptor, options, connection);
            Assert.IsTrue(device.Initialize());

            var state = (ICoolerDeviceFanControlState)device;
            var fan   = device.FanControls.Single(control => control.ControlType == ControlType.Fan);

            // Act
            var refused       = device.TrySetManualFanDutyPercent(fan, 73);
            var captured      = state.TryCaptureFanControlState(fan);
            var changed       = device.TrySetManualFanDutyPercent(fan, 73);
            var manualDuty    = fan.CurrentDutyPercent;
            var failedRestore = state.TryRestoreFanControlState();
            var restored      = state.TryRestoreFanControlState();
            var restoredAgain = state.TryRestoreFanControlState();

            // Assert
            Assert.IsFalse(refused);
            Assert.IsTrue(captured);
            Assert.IsTrue(changed);

            Assert.AreEqual(73D, manualDuty);

            Assert.IsFalse(failedRestore);
            Assert.IsTrue(restored);
            Assert.IsTrue(restoredAgain);

            var overrides = connection.Writes.Where(report => report[1] == 0x1A).ToArray();

            Assert.HasCount(3, overrides);

            CollectionAssert.AreEqual(new byte[] { 0xEC, 0x1A, 1, 40, 73 }, overrides[0].Take(5).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0xEC, 0x1A, 1, 47, 62 }, overrides[1].Take(5).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0xEC, 0x1A, 1, 52, 62 }, overrides[2].Take(5).ToArray());
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates the shortest duty response with both channel values.
        /// </summary>
        /// <param name="pump">The reported pump duty.</param>
        /// <param name="fan">The reported fan duty.</param>
        /// <returns>The duty response.</returns>
        private static byte[] CreateDuty(byte pump, byte fan)
        {
            return new byte[] { 0xEC, 0x1A, 0, 0, pump, fan };
        }

        /// <summary>
        /// Creates the shortest status response with two tachometers.
        /// </summary>
        /// <param name="coolant">The coolant temperature in degrees Celsius.</param>
        /// <returns>The status response.</returns>
        private static byte[] CreateStatus(byte coolant)
        {
            return new byte[] { 0xEC, 0x19, 0, 0, 0, coolant, 0, 0xEC, 0x04, 0, 0x66, 0x03 };
        }

        #endregion
    }
}
