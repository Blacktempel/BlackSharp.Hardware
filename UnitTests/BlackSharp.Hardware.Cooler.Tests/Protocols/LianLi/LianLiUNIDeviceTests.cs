// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Protocols.LianLi;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.LianLi
{
    /// <summary>
    /// Verifies UNI hub identity, RPM offsets and channel write framing.
    /// </summary>
    [TestClass]
    public sealed class LianLiUNIDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies UNI device filtering by HID identity.
        /// </summary>
        [TestMethod]
        public void IsSupported_RequiresKnownUNIIdentity()
        {
            // Arrange
            var uni   = HIDDeviceTestFactory.Create("uni"  , 0x0CF2, 0xA102);
            var other = HIDDeviceTestFactory.Create("other", 0x0CF2, 0xA200);

            // Act and assert
            Assert.IsTrue(LianLiUNIDevice.IsSupported(uni));
            Assert.IsFalse(LianLiUNIDevice.IsSupported(other));
            Assert.IsFalse(LianLiUNIDevice.IsSupported(null));
        }

        /// <summary>
        /// Uses the model-specific tachometer start offset.
        /// </summary>
        [TestMethod]
        public void TryDecodeSpeeds_HandlesFirstAndSecondGeneration()
        {
            // Arrange
            var first  = new byte[65];
            var second = new byte[65];

            first[0] = second[0] = 0xE0;
            first[1] = second[2] = 0x03;
            first[2] = second[3] = 0xE8;

            // Act and assert
            Assert.IsTrue(LianLiUNIDevice.TryDecodeSpeeds(first , 0xA102, out var firstSpeeds));
            Assert.IsTrue(LianLiUNIDevice.TryDecodeSpeeds(second, 0xA103, out var secondSpeeds));

            Assert.AreEqual(1000, firstSpeeds [0]);
            Assert.AreEqual(1000, secondSpeeds[0]);

            Assert.IsFalse(LianLiUNIDevice.TryDecodeSpeeds(new byte[3], 0xA102, out _));
        }

        /// <summary>
        /// Selects only the requested channel and caps duty values.
        /// </summary>
        [TestMethod]
        public void CreateReports_UseKnownVariantAndChannel()
        {
            // Act
            var mode = LianLiUNIDevice.CreateModeReport(0xA103, 2, true);
            var duty = LianLiUNIDevice.CreateDutyReport(0xA103, 2, 50);

            // Assert
            CollectionAssert.AreEqual(new byte[] { 0xE0, 0x10, 0x62, 0x44 }, mode);
            CollectionAssert.AreEqual(new byte[] { 0xE0, 0x22, 0x00, 0x36 }, duty);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LianLiUNIDevice.CreateDutyReport(0xA103, 4, 50));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LianLiUNIDevice.CreateDutyReport(0xA103, 0, 101));
        }

        /// <summary>
        /// Verifies that a failed duty write restores PWM synchronization on the same channel.
        /// </summary>
        [TestMethod]
        public void FailedManualDutyRestoresPWMAndLeavesTheChannelAvailableForRetry()
        {
            // Arrange
            var transport = new ScriptedCoolerHIDConnection();

            transport.Enqueue(new byte[] { 0xE0, 0, 0x03, 0xE8, 0x04, 0xB0, 0x05, 0x14, 0x05, 0x78 });
            transport.Enqueue();
            transport.Enqueue(null);
            transport.Enqueue();
            transport.Enqueue(new byte[] { 0xE0, 0, 0x04, 0x4C, 0x04, 0xB0, 0x05, 0x14, 0x05, 0x78 });
            transport.Enqueue();
            transport.Enqueue();
            transport.Enqueue();

            var descriptor = HIDDeviceTestFactory.Create("test-uni-hub", 0x0CF2, 0xA103, 64, 64);
            var options    = new CoolerHardwareProviderOptions { EnableFanControlWrites = true };

            using var device = new LianLiUNIDevice(descriptor, options, transport);

            // Act
            var initialized = device.Initialize();
            var control     = device.FanControls[2];
            var failed      = device.TrySetManualFanDutyPercent(control, 50);
            var failedMode  = control.CurrentMode;
            var refreshed   = device.Refresh();
            var changed     = device.TrySetManualFanDutyPercent(control, 50);
            var manualDuty  = control.CurrentDutyPercent;
            var automatic   = device.TrySetAutomaticFanControl(control);

            // Assert
            Assert.IsTrue(initialized);
            Assert.IsFalse(failed);

            Assert.AreEqual(FanControlMode.Automatic, failedMode);

            Assert.IsTrue(refreshed);
            Assert.AreEqual(1100D, device.Sensors[0].Value);

            Assert.IsTrue(changed);
            Assert.AreEqual(50D, manualDuty);

            Assert.IsTrue(automatic);
            Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);

            Assert.IsNull(control.CurrentDutyPercent);
            Assert.HasCount(5, transport.Writes);

            CollectionAssert.AreEqual(new byte[] { 0xE0, 0x10, 0x62, 0x40 }, transport.Writes[0].Take(4).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0xE0, 0x10, 0x62, 0x44 }, transport.Writes[1].Take(4).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0xE0, 0x22, 0x00, 0x36 }, transport.Writes[3].Take(4).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0xE0, 0x10, 0x62, 0x44 }, transport.Writes[4].Take(4).ToArray());

            Assert.AreEqual(0, transport.RemainingSessions);
        }

        /// <summary>
        /// Verifies legacy hubs use the correct PWM command variant and duty conversion for the recognised product.
        /// </summary>
        /// <param name="productID">The supported product identifier.</param>
        /// <param name="model">The expected controller model.</param>
        /// <param name="variant">The expected PWM selector byte.</param>
        /// <param name="zeroDuty">The vendor-specific encoding of zero duty.</param>
        /// <param name="midDuty">The vendor-specific encoding of 50 percent duty.</param>
        [TestMethod]
        [DataRow(0x7750, "UNI SL",          0x31, 40, 71)]
        [DataRow(0xA101, "UNI AL",          0x42, 40, 71)]
        [DataRow(0xA102, "UNI SL Infinity", 0x62, 10, 56)]
        [DataRow(0xA104, "UNI AL V2",       0x62,  7, 54)]
        public void ProductVariantsUseTheirOwnDutyEncoding(int productID, string model, int variant, int zeroDuty, int midDuty)
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection();
            var descriptor = HIDDeviceTestFactory.Create("fixture-uni", 0x0CF2, productID, 64, 64);

            using var device = new LianLiUNIDevice(descriptor, new CoolerHardwareProviderOptions(), connection);

            // Act
            var stopped = LianLiUNIDevice.CreateDutyReport(productID, 1, 0);
            var running = LianLiUNIDevice.CreateDutyReport(productID, 1, 50);
            var synced  = LianLiUNIDevice.CreateModeReport(productID, 1, true);

            // Assert
            Assert.AreEqual(model, device.Model);

            CollectionAssert.AreEqual(new byte[] { 0xE0, 0x21, 0, (byte)zeroDuty }, stopped);
            CollectionAssert.AreEqual(new byte[] { 0xE0, 0x21, 0, (byte)midDuty  }, running);
            CollectionAssert.AreEqual(new byte[] { 0xE0, 0x10, (byte)variant, 0x22 }, synced);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LianLiUNIDevice.CreateModeReport(0xA200, 1, true));
        }

        /// <summary>
        /// Verifies an implausible single tachometer value invalidates the report until a valid reading returns.
        /// </summary>
        [TestMethod]
        public void ACorruptTachometerClearsTheTelemetrySnapshot()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection();
            var valid      = new byte[] { 0xE0, 0, 0x03, 0xE8, 0, 0, 0x04, 0xB0, 0x05, 0xDC };
            var invalid    = (byte[])valid.Clone();

            invalid[8] = 0x27;
            invalid[9] = 0x11;

            connection.Enqueue(valid);
            connection.Enqueue(invalid);
            connection.Enqueue(valid);

            using var device = new LianLiUNIDevice(
                HIDDeviceTestFactory.Create("fixture-uni", 0x0CF2, 0xA103, 64, 64),
                new CoolerHardwareProviderOptions(), connection);

            Assert.IsTrue(device.Initialize());

            // Act
            var successAfterInvalidData = device.Refresh();
            var valuesCleared           = device.Sensors.All(sensor => sensor.Value == null);
            var recovered               = device.Refresh();

            // Assert
            Assert.IsFalse(successAfterInvalidData);
            Assert.IsTrue(valuesCleared);
            Assert.IsTrue(recovered);

            Assert.AreEqual(1500D, device.Sensors[3].Value);
            Assert.IsEmpty(connection.Writes);
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        #endregion
    }
}
