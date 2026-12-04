// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Devices
{
    /// <summary>
    /// Verifies that native fan-control snapshots permit writes from firmware modes unknown to the common model.
    /// </summary>
    [TestClass]
    public sealed class CoolerHardwareNativeFanControlTests
    {
        #region Public

        /// <summary>
        /// Verifies that an unknown mode is not rejected when the device can restore its native configuration.
        /// </summary>
        [TestMethod]
        public void NativeSnapshot_AllowsWriteAndRestoresOnDispose()
        {
            // Arrange
            var device   = new NativeFanControlTestDevice();
            var hardware = new CoolerHardware(device);

            Assert.AreEqual(FanControlMode.Unknown, device.Control.CurrentMode);

            // Act
            var succeeded = hardware.TrySetManualFanDutyPercent(device.Control, 40);

            hardware.Dispose();

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(1, device.CaptureCount);
            Assert.AreEqual(1, device.ManualWriteCount);
            Assert.AreEqual(1, device.RestoreCount);
        }

        /// <summary>
        /// Verifies that a failed native snapshot still prevents writes to the device.
        /// </summary>
        [TestMethod]
        public void NativeSnapshotFailure_PreventsWrite()
        {
            // Arrange
            var device = new NativeFanControlTestDevice
            {
                CaptureAllowed = false,
            };

            using var hardware = new CoolerHardware(device);

            // Act
            var succeeded = hardware.TrySetManualFanDutyPercent(device.Control, 40);

            // Assert
            Assert.IsFalse(succeeded);
            Assert.AreEqual(1, device.CaptureCount);
            Assert.AreEqual(0, device.ManualWriteCount);
        }

        #endregion
    }
}
