// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Protocols.Nzxt;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Nzxt
{
    /// <summary>
    /// Verifies Control Hub identity, telemetry offsets and single-channel duty commands.
    /// </summary>
    [TestClass]
    public sealed class NZXTControlHubDeviceTests
    {
        #region Public

        /// <summary>
        /// Keeps the Control Hub distinct from older NZXT devices.
        /// </summary>
        [TestMethod]
        public void IsSupported_RequiresControlHubIdentity()
        {
            // Arrange
            var controlHub = HIDDeviceTestFactory.Create("control-hub", 0x1E71, 0x2022);
            var grid       = HIDDeviceTestFactory.Create("grid"       , 0x1E71, 0x1711);

            // Act and assert
            Assert.IsTrue(NZXTControlHubDevice.IsSupported(controlHub));
            Assert.IsFalse(NZXTControlHubDevice.IsSupported(grid));
            Assert.IsFalse(NZXTControlHubDevice.IsSupported(null));
        }

        /// <summary>
        /// Verifies independent tachometer decoding for every fan.
        /// </summary>
        [TestMethod]
        public void TryDecodeStatus_ReadsFiveIndependentFans()
        {
            // Arrange
            var report = new byte[64];

            report[0] = 0x67;
            report[1] = 0x02;

            for (int channel = 0; channel < 5; channel++)
            {
                var rpm = 1000 + channel * 200;
                report[16 + channel] = 2;
                report[24 + channel * 2] = (byte)rpm;
                report[25 + channel * 2] = (byte)(rpm >> 8);
                report[40 + channel] = (byte)(30 + channel * 10);
            }

            // Act
            var decoded = NZXTControlHubDevice.TryDecodeStatus(report, out var speeds, out var duties);

            // Assert
            Assert.IsTrue(decoded);

            CollectionAssert.AreEqual(new[] { 1000, 1200, 1400, 1600, 1800 }, speeds);
            CollectionAssert.AreEqual(new byte[] { 30, 40, 50, 60, 70 }, duties);

            Assert.IsFalse(NZXTControlHubDevice.TryDecodeStatus(new byte[56], out _, out _));

            report[44] = 101;

            Assert.IsFalse(NZXTControlHubDevice.TryDecodeStatus(report, out _, out _));
        }

        /// <summary>
        /// Selects exactly the requested output in a manual-duty HID command.
        /// </summary>
        [TestMethod]
        public void CreateDutyReport_TargetsOnlyOneChannel()
        {
            // Act
            var command = NZXTControlHubDevice.CreateDutyReport(4, 65);

            // Assert
            CollectionAssert.AreEqual(new byte[] { 0x62, 0x01, 0x10, 0, 0, 0, 0, 65 }, command);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => NZXTControlHubDevice.CreateDutyReport(5, 65));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => NZXTControlHubDevice.CreateDutyReport(0, 101));
        }

        /// <summary>
        /// Verifies that a duty cannot be changed before capture and that a failed restore can be retried.
        /// </summary>
        [TestMethod]
        public void FanControlRestoresTheCapturedDutyAfterAConnectionFailure()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection();

            connection.Enqueue(new byte[64], CreateStatus(1750, 40));
            connection.Enqueue(CreateStatus(1750, 57));
            connection.Enqueue();
            connection.Enqueue(null);
            connection.Enqueue();

            var descriptor = HIDDeviceTestFactory.Create("test-control-hub", 0x1E71, 0x2022, 64, 64);
            var options    = new CoolerHardwareProviderOptions { EnableFanControlWrites = true };

            using var device = new NZXTControlHubDevice(descriptor, options, connection);

            var state = (ICoolerDeviceFanControlState)device;

            // Act
            var initialized   = device.Initialize();
            var control       = device.FanControls[4];
            var uncaptured    = device.TrySetManualFanDutyPercent(control, 80);
            var captured      = state.TryCaptureFanControlState(control);
            var changed       = device.TrySetManualFanDutyPercent(control, 80);
            var failedRestore = state.TryRestoreFanControlState();
            var dutyOnFailure = control.CurrentDutyPercent;
            var restored      = state.TryRestoreFanControlState();

            // Assert
            Assert.IsTrue(initialized);
            Assert.IsFalse(uncaptured);
            Assert.IsTrue(captured);
            Assert.IsTrue(changed);
            Assert.IsFalse(failedRestore);

            Assert.AreEqual(80D, dutyOnFailure);

            Assert.IsTrue(restored);

            Assert.AreEqual(57D, control.CurrentDutyPercent);
            Assert.AreEqual(40D, device.FanControls[0].CurrentDutyPercent);
            Assert.HasCount(4, connection.Writes);

            CollectionAssert.AreEqual(new byte[] { 0x60, 0x02 }, connection.Writes[0].Take(2).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x66, 0x01 }, connection.Writes[1].Take(2).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x62, 0x01, 0x10, 0, 0, 0, 0, 80 }, connection.Writes[2].Take(8).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x62, 0x01, 0x10, 0, 0, 0, 0, 57 }, connection.Writes[3].Take(8).ToArray());

            Assert.AreEqual(0, connection.RemainingSessions);
        }

        /// <summary>
        /// Verifies that lost telemetry clears old readings and that a later status restores them.
        /// </summary>
        [TestMethod]
        public void RefreshReplacesStaleTelemetryWhenStatusReturns()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection();

            connection.Enqueue(CreateStatus(1200, 40));
            connection.Enqueue(new byte[6]);
            connection.Enqueue(CreateStatus(1680, 50));

            var descriptor = HIDDeviceTestFactory.Create("test-control-hub", 0x1E71, 0x2022, 64, 64);

            using var device = new NZXTControlHubDevice(descriptor, new CoolerHardwareProviderOptions(), connection);

            // Act
            var initialized = device.Initialize();
            var sensor      = device.Sensors.Last(item => item.SensorType == SensorType.Fan);
            var before      = sensor.Value;
            var failed      = device.Refresh();
            var unavailable = sensor.Value;
            var recovered   = device.Refresh();

            // Assert
            Assert.IsTrue(initialized);
            Assert.AreEqual(1200D, before);

            Assert.IsFalse(failed);
            Assert.IsNull(unavailable);
            Assert.IsTrue(recovered);

            Assert.AreEqual(1680D, sensor.Value);
            Assert.AreEqual(50D, device.FanControls[4].CurrentDutyPercent);
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a status response containing readings for five outputs.
        /// </summary>
        /// <param name="rpm">The speed reported for output five.</param>
        /// <param name="duty">The duty reported for output five.</param>
        /// <returns>The input report bytes.</returns>
        private static byte[] CreateStatus(int rpm, byte duty)
        {
            var report = new byte[64];

            report[0]  = 0x67;
            report[1]  = 0x02;
            report[40] = 40;
            report[32] = (byte)rpm;
            report[33] = (byte)(rpm >> 8);
            report[44] = duty;

            return report;
        }

        #endregion
    }
}
