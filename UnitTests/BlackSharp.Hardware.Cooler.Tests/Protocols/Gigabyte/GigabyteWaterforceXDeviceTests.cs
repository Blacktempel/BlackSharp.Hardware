// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Protocols.Gigabyte;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Gigabyte
{
    /// <summary>
    /// Verifies WATERFORCE X status and control framing.
    /// </summary>
    [TestClass]
    public sealed class GigabyteWaterforceXDeviceTests
    {
        #region Public

        /// <summary>
        /// Accepts only the WATERFORCE X HID identity.
        /// </summary>
        [TestMethod]
        public void IsSupported_RequiresWaterforceIdentity()
        {
            // Arrange
            var cooler = HIDDeviceTestFactory.Create("waterforce", 0x1044, 0x7A4D);
            var other  = HIDDeviceTestFactory.Create("other"     , 0x1044, 0x7A4E);

            // Act and assert
            Assert.IsTrue(GigabyteWaterforceXDevice.IsSupported(cooler));
            Assert.IsFalse(GigabyteWaterforceXDevice.IsSupported(other));
            Assert.IsFalse(GigabyteWaterforceXDevice.IsSupported(null));
        }

        /// <summary>
        /// Decodes measured values only when the entire status report is valid.
        /// </summary>
        [TestMethod]
        public void TryDecodeStatus_RequiresCompleteStatusReport()
        {
            // Arrange
            var report = new byte[16];
            report[0] = 0x99;
            report[1] = 0xDA;
            report[2] = 0xD2;
            report[3] = 0x04;
            report[5] = 0x34;
            report[6] = 0x08;
            report[8] = 42;
            report[9] = 65;
            report[13] = 31;
            report[14] = 7;

            // Act
            var decoded = GigabyteWaterforceXDevice.TryDecodeStatus(report, out var status);

            // Assert
            Assert.IsTrue(decoded);

            Assert.AreEqual(1234, status.FanRPM);
            Assert.AreEqual(2100, status.PumpRPM);
            Assert.AreEqual(42, status.FanDutyPercent);
            Assert.AreEqual(65, status.PumpDutyPercent);
            Assert.AreEqual(31.7, status.CoolantCelsius, 0.001);

            Assert.IsFalse(GigabyteWaterforceXDevice.TryDecodeStatus(new byte[4], out _));

            report[0] = 0;

            Assert.IsFalse(GigabyteWaterforceXDevice.TryDecodeStatus(report, out _));
        }

        /// <summary>
        /// Encodes a flat target curve in the controller's four-point format.
        /// </summary>
        [TestMethod]
        public void CreateFanTargetReport_UsesFourIdenticalTargets()
        {
            // Arrange and act
            var report = GigabyteWaterforceXDevice.CreateFanTargetReport(1500);

            // Assert
            Assert.HasCount(16, report);

            Assert.AreEqual((byte)0x99, report[0]);
            Assert.AreEqual((byte)0xE6, report[1]);

            // Verify the target encoded at each firmware curve point.
            foreach (var index in new[] { 5, 8, 11, 14 })
            {
                Assert.AreEqual((byte)0x05, report[index]);
                Assert.AreEqual((byte)0xDC, report[index + 1]);
            }

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GigabyteWaterforceXDevice.CreateFanTargetReport(749));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GigabyteWaterforceXDevice.CreateFanTargetReport(2800));
        }

        /// <summary>
        /// Verifies that an input-only HID interface reports telemetry but exposes no writable controls.
        /// </summary>
        [TestMethod]
        public void InputOnlyInterfacePublishesStatusWithReadOnlyControls()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(outputReportLength: 0);
            var descriptor = HIDDeviceTestFactory.Create("waterforce", 0x1044, 0x7A4D);
            var options    = new CoolerHardwareProviderOptions { EnableFanControlWrites = true };

            connection.Enqueue(new byte[8], CreateStatus(36));

            using var device = new GigabyteWaterforceXDevice(descriptor, options, connection);

            // Act
            var initialized = device.Initialize();
            var fan         = device.FanControls.Single(control => control.ControlType == ControlType.Fan);
            var state       = (ICoolerDeviceFanControlState)device;
            var captured    = state.TryCaptureFanControlState(fan);
            var written     = device.TrySetManualFanDutyPercent(fan, 50);
            var automatic   = device.TrySetAutomaticFanControl(fan);

            // Assert
            Assert.IsTrue(initialized);

            Assert.IsFalse(captured);
            Assert.IsFalse(written);
            Assert.IsFalse(automatic);

            Assert.IsEmpty(connection.Writes);

            Assert.AreEqual(0, connection.RemainingSessions);
            Assert.AreEqual(36D, device.Sensors.Single(sensor => sensor.SensorType == SensorType.Temperature).Value);
        }

        /// <summary>
        /// Verifies that refresh renews only overrides that are active on the firmware.
        /// It also checks the fan's minimum target and the pump's duty-mode encoding.
        /// </summary>
        /// <param name="pumpDuty">The manual pump setting in percent.</param>
        /// <param name="firstModeByte">The first pump mode selector.</param>
        /// <param name="secondModeByte">The second pump mode selector.</param>
        [TestMethod]
        [DataRow(49, (byte)5, (byte)0)]
        [DataRow(50, (byte)6, (byte)4)]
        public void RefreshRenewsOnlyActiveFanAndPumpOverrides(int pumpDuty, byte firstModeByte, byte secondModeByte)
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection();
            var descriptor = HIDDeviceTestFactory.Create("waterforce", 0x1044, 0x7A4D);
            var options    = new CoolerHardwareProviderOptions { EnableFanControlWrites = true };

            connection.Enqueue(CreateStatus(30));
            connection.Enqueue(null);
            connection.Enqueue();
            connection.Enqueue();
            connection.Enqueue(CreateStatus(31));
            connection.Enqueue();
            connection.Enqueue();
            connection.Enqueue(CreateStatus(32));
            connection.Enqueue();
            connection.Enqueue(CreateStatus(33));

            using var device = new GigabyteWaterforceXDevice(descriptor, options, connection);
            Assert.IsTrue(device.Initialize());

            var fan   = device.FanControls.Single(control => control.ControlType == ControlType.Fan);
            var pump  = device.FanControls.Single(control => control.ControlType == ControlType.Pump);
            var state = (ICoolerDeviceFanControlState)device;

            byte[] expectedFan = { 0x99, 0xE6, 1, 1, 0, 0x02, 0xEE, 0x1E, 0x02, 0xEE, 0x32, 0x02, 0xEE, 0x41, 0x02, 0xEE };

            // Act
            var captured     = state.TryCaptureFanControlState(fan);
            var failedWrite  = device.TrySetManualFanDutyPercent(fan, 0);
            var priorFanMode = fan.CurrentMode;
            var fanWritten   = device.TrySetManualFanDutyPercent(fan, 0);
            var pumpWritten  = device.TrySetManualFanDutyPercent(pump, pumpDuty);
            var renewed      = device.Refresh();
            var automaticFan = device.TrySetAutomaticFanControl(fan);
            var renewedPump  = device.Refresh();
            var restored     = state.TryRestoreFanControlState();
            var refreshed    = device.Refresh();

            // Assert
            Assert.IsTrue(captured);
            Assert.IsFalse(failedWrite);

            Assert.AreEqual(FanControlMode.Automatic, priorFanMode);

            Assert.IsTrue(fanWritten);
            Assert.IsTrue(pumpWritten);
            Assert.IsTrue(renewed);
            Assert.IsTrue(automaticFan);
            Assert.IsTrue(renewedPump);
            Assert.IsTrue(restored);
            Assert.IsTrue(refreshed);

            Assert.AreEqual(FanControlMode.Automatic, fan.CurrentMode);
            Assert.AreEqual(FanControlMode.Automatic, pump.CurrentMode);

            var writes = connection.Writes;

            CollectionAssert.AreEqual(
                new byte[] { 0xDA, 0xE6, 0xE5, 0xE5, 0xB6, 0xDA, 0xE6, 0xE5, 0xE5, 0xB6, 0xDA, 0xE5, 0xE5, 0xB6, 0xDA },
                writes.Select(report => report[1]).ToArray());

            CollectionAssert.AreEqual(expectedFan, writes[1].Take(16).ToArray());
            CollectionAssert.AreEqual(expectedFan, writes[6].Take(16).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x99, 0xE5, 1, firstModeByte  }, writes[ 2].Take(4).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x99, 0xE5, 2, secondModeByte }, writes[ 3].Take(4).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x99, 0xE5, 1, firstModeByte  }, writes[ 7].Take(4).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x99, 0xE5, 2, secondModeByte }, writes[ 8].Take(4).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x99, 0xE5, 1, firstModeByte  }, writes[11].Take(4).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x99, 0xE5, 2, secondModeByte }, writes[12].Take(4).ToArray());

            Assert.AreEqual(0, connection.RemainingSessions);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a status report with measured speeds, duties and coolant temperature.
        /// </summary>
        /// <param name="coolant">The coolant temperature in degrees Celsius.</param>
        /// <returns>The simulated status report.</returns>
        private static byte[] CreateStatus(byte coolant)
        {
            return new byte[] { 0x99, 0xDA, 0xD2, 0x04, 0, 0x34, 0x08, 0, 42, 65, 0, 0, 0, coolant, 0 };
        }

        #endregion
    }
}
