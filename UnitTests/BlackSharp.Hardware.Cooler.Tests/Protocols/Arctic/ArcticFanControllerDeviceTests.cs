// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Protocols.Arctic;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Arctic
{
    /// <summary>
    /// Verifies that the multi-channel duty report preserves unmodified fan settings.
    /// </summary>
    [TestClass]
    public sealed class ArcticFanControllerDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies the first duty write retries the telemetry read before replacing a single duty slot.
        /// </summary>
        [TestMethod]
        public void DutyWriteUsesRecentReadingsForTheOtherChannels()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(32, 32);
            var report     = CreateStatus();

            connection.Enqueue();
            connection.Enqueue(null);
            connection.Enqueue(new byte[3], report);
            connection.Enqueue();

            var descriptor = HIDDeviceTestFactory.Create("fixture-arctic", 0x3904, 0xF001, 32, 32);

            using var device = new ArcticFanControllerDevice(
                descriptor,
                new CoolerHardwareProviderOptions { EnableFanControlWrites = true },
                connection);

            Assert.IsTrue(device.Initialize());

            Assert.HasCount(10, device.FanControls);

            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            var selected = device.FanControls[3];

            // Act
            var changed = device.TrySetManualFanDutyPercent(selected, 75);

            // Assert
            Assert.IsTrue(changed);

            Assert.AreEqual(FanControlMode.ManualDuty, selected.CurrentMode);
            Assert.AreEqual(75D, selected.CurrentDutyPercent);
            Assert.AreEqual(29D, device.FanControls[9].CurrentDutyPercent);
            Assert.AreEqual(1600D, device.Sensors.Single(sensor => sensor.ID == selected.SensorID).Value);
            CollectionAssert.AreEqual(new byte[] { 1, 20, 21, 22, 75, 24, 25, 26, 27, 28, 29 }, connection.Writes.Single().Take(11).ToArray());
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        /// <summary>
        /// Verifies that an incomplete status or a stream exception clears previous readings.
        /// </summary>
        [TestMethod]
        public void RefreshRejectsIncompleteStatusAndTransportExceptions()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(32, 32);
            var report     = CreateStatus();

            connection.Enqueue();
            connection.Enqueue(report);
            connection.Enqueue(new byte[32], new byte[2], new byte[30]);

            connection.EnqueueReadFailure(new IOException("The controller was disconnected."));
            connection.EnqueueReadFailure(new TimeoutException("The controller did not return a status."));
            connection.EnqueueReadFailure(new UnauthorizedAccessException("The descriptor became unavailable."));
            connection.EnqueueReadFailure(new ObjectDisposedException("Controller"));
            connection.Enqueue(report);

            var descriptor = HIDDeviceTestFactory.Create("fixture-arctic", 0x3904, 0xF001, 32, 32);
            using var device = new ArcticFanControllerDevice(descriptor, new CoolerHardwareProviderOptions(), connection);

            Assert.IsTrue(device.Initialize());
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));

            // Act
            var refreshed = new bool[5];

            // Consume one scripted failure per refresh to verify every transport error is handled independently.
            for (int index = 0; index < refreshed.Length; ++index)
            {
                refreshed[index] = device.Refresh();
            }

            var valuesCleared = device.Sensors.All(sensor => sensor.Value == null);
            var recovered     = device.Refresh();

            // Assert
            Assert.IsTrue(refreshed.All(result => !result));
            Assert.IsTrue(valuesCleared);
            Assert.IsTrue(recovered);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));

            Assert.AreEqual(0, connection.RemainingSessions);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates ten distinct reported duties plus a tachometer reading for the fourth fan.
        /// </summary>
        /// <returns>The simulated controller report.</returns>
        private static byte[] CreateStatus()
        {
            var report = new byte[32];
            report[0] = 1;

            // Assign a different duty to each channel so unintended changes can be detected in the write report.
            for (int channel = 0; channel < 10; ++channel)
            {
                report[1 + channel] = (byte)(20 + channel);
            }

            report[17] = 0x40;
            report[18] = 0x06;

            return report;
        }

        #endregion
    }
}
