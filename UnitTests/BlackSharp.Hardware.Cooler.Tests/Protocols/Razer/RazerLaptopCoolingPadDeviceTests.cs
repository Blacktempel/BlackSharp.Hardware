// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Protocols.Razer;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Razer
{
    /// <summary>
    /// Validates the cooling pad's target-speed protocol using a simulated HID transport.
    /// </summary>
    [TestClass]
    public sealed class RazerLaptopCoolingPadDeviceTests
    {
        #region Public

        /// <summary>
        /// Accepts only the cooling pad's control interface.
        /// </summary>
        [TestMethod]
        public void IsSupported_RequiresCoolingPadIdentity()
        {
            // Arrange
            var pad   = HIDDeviceTestFactory.Create("cooling-pad", 0x1532, 0x0F43);
            var other = HIDDeviceTestFactory.Create("other"      , 0x1532, 0x0F3C);

            // Act and assert
            Assert.IsTrue(RazerLaptopCoolingPadDevice.IsSupported(pad));
            Assert.IsFalse(RazerLaptopCoolingPadDevice.IsSupported(other));
            Assert.IsFalse(RazerLaptopCoolingPadDevice.IsSupported(null));
        }

        /// <summary>
        /// Checks fan target encoding and decoding.
        /// </summary>
        [TestMethod]
        public void TargetReportsPreserveOffAndSupportedSpeedLimits()
        {
            // Arrange and act
            var off     = RazerLaptopCoolingPadDevice.CreateTargetReport(0);
            var minimum = RazerLaptopCoolingPadDevice.CreateTargetReport(500);
            var maximum = RazerLaptopCoolingPadDevice.CreateTargetReport(3200);

            // Assert
            Assert.HasCount(91, off);

            Assert.AreEqual((byte)0x18, off[89]);
            Assert.AreEqual((byte)0x0A, minimum[11]);
            Assert.AreEqual((byte)0x40, maximum[11]);

            Assert.IsTrue(RazerLaptopCoolingPadDevice.TryDecodeTargetReport(off, out var offRPM));

            Assert.AreEqual(0, offRPM);

            Assert.IsTrue(RazerLaptopCoolingPadDevice.TryDecodeTargetReport(minimum, out var minimumRPM));

            Assert.AreEqual(500, minimumRPM);

            Assert.IsTrue(RazerLaptopCoolingPadDevice.TryDecodeTargetReport(maximum, out var maximumRPM));

            Assert.AreEqual(3200, maximumRPM);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => RazerLaptopCoolingPadDevice.CreateTargetReport(450));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => RazerLaptopCoolingPadDevice.CreateTargetReport(3250));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => RazerLaptopCoolingPadDevice.CreateTargetReport(505));
        }

        /// <summary>
        /// Verifies rejection of a malformed fan-measurement feature report.
        /// </summary>
        [TestMethod]
        public void TargetReport_DoesNotTreatMalformedDataAsRPM()
        {
            // Arrange
            var report = RazerLaptopCoolingPadDevice.CreateTargetReport(1500);

            // Act and assert
            report[11] = 0xFF;

            Assert.IsFalse(RazerLaptopCoolingPadDevice.TryDecodeTargetReport(report, out _));
            Assert.IsFalse(RazerLaptopCoolingPadDevice.TryDecodeTargetReport(new byte[4], out _));
        }

        /// <summary>
        /// Verifies that a failed restoration keeps the original target available for a retry.
        /// </summary>
        [TestMethod]
        public void RestoresTheExactCapturedTargetAfterAnUnavailableConnection()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(91, 91);

            connection.Enqueue(RazerLaptopCoolingPadDevice.CreateTargetReport(1500));
            connection.Enqueue(RazerLaptopCoolingPadDevice.CreateTargetReport(1850));
            connection.Enqueue();
            connection.Enqueue(null);
            connection.Enqueue();

            using var device = new RazerLaptopCoolingPadDevice(
                HIDDeviceTestFactory.Create("cooling-pad", 0x1532, 0x0F43),
                new CoolerHardwareProviderOptions { EnableFanControlWrites = true },
                connection);

            Assert.IsTrue(device.Initialize());

            var control = device.FanControls.Single();
            var state   = (ICoolerDeviceFanControlState)device;

            // Act
            var captured      = state.TryCaptureFanControlState(control);
            var selectedOff   = device.TrySetManualFanDutyPercent(control, 0);
            var offDuty       = control.CurrentDutyPercent;
            var firstRestore  = state.TryRestoreFanControlState();
            var dutyAfterFail = control.CurrentDutyPercent;
            var retryRestore  = state.TryRestoreFanControlState();

            // Assert
            Assert.IsTrue(captured);
            Assert.IsTrue(selectedOff);

            Assert.AreEqual(0D, offDuty);
            Assert.IsFalse(firstRestore);

            Assert.AreEqual(0D, dutyAfterFail);
            Assert.IsTrue(retryRestore);

            Assert.AreEqual(50.5D, control.CurrentDutyPercent.GetValueOrDefault(), 0.000001D);
            Assert.AreEqual(FanControlMode.ManualDuty, control.CurrentMode);
            Assert.HasCount(2, connection.Writes);

            CollectionAssert.AreEqual(RazerLaptopCoolingPadDevice.CreateTargetReport(0), connection.Writes[0]);
            CollectionAssert.AreEqual(RazerLaptopCoolingPadDevice.CreateTargetReport(1850), connection.Writes[1]);
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        /// <summary>
        /// Verifies that fan controls require a readable target in the initialization report.
        /// </summary>
        [TestMethod]
        public void InitializationRequiresACompleteFeatureReport()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(91, 91);

            connection.Enqueue(new byte[16]);

            using var device = new RazerLaptopCoolingPadDevice(
                HIDDeviceTestFactory.Create("cooling-pad", 0x1532, 0x0F43),
                new CoolerHardwareProviderOptions { EnableFanControlWrites = true },
                connection);

            // Act
            var initialized = device.Initialize();

            // Assert
            Assert.IsFalse(initialized);

            Assert.IsEmpty(device.FanControls);
            Assert.IsEmpty(connection.Writes);
        }

        #endregion
    }
}
