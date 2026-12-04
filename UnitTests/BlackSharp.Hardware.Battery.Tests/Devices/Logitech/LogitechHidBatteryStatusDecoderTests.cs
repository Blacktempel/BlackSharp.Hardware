// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Devices.Logitech;
using BlackSharp.Hardware.Battery.Interop;

namespace BlackSharp.Hardware.Battery.Tests.Devices.Logitech
{
    /// <summary>
    /// Verifies percentage validity and charging states.
    /// </summary>
    [TestClass]
    public sealed class LogitechHidBatteryStatusDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies the two voltage-feature flag layouts distinguish charging, completion, faults and absence.
        /// </summary>
        /// <param name="flags">The protocol charge-state flags.</param>
        /// <param name="adc">Whether ADC Measurement framing is used.</param>
        /// <param name="valid">Whether an attached, fault-free battery is expected.</param>
        /// <param name="charging">Whether active charging is expected.</param>
        /// <param name="full">Whether charge completion is expected.</param>
        [TestMethod]
        [DataRow(0x00, false, true, false, false)]
        [DataRow(0x80, false, true, true, false)]
        [DataRow(0x90, false, true, true, false)]
        [DataRow(0x81, false, true, false, true)]
        [DataRow(0x82, false, true, false, false)]
        [DataRow(0x83, false, false, false, false)]
        [DataRow(0x10, false, true, false, false)]
        [DataRow(0x00, true, false, false, false)]
        [DataRow(0x01, true, true, false, false)]
        [DataRow(0x03, true, true, true, false)]
        [DataRow(0x05, true, true, false, true)]
        [DataRow(0x09, true, false, false, false)]
        public void VoltageFlagsDistinguishFullChargingFaultAndAbsence(int flags, bool adc, bool valid, bool charging, bool full)
        {
            // Arrange
            byte value = (byte)flags;

            // Act
            var succeeded = LogitechHidBatteryStatusDecoder.TryDecodeVoltageFlags(value, adc, out var powerState, out var fullyCharged);

            // Assert
            Assert.AreEqual(valid, succeeded);
            Assert.AreEqual(charging, (powerState & BatteryNativeMethods.BatteryPowerCharging) != 0);
            Assert.AreEqual(full, fullyCharged);
        }

        /// <summary>
        /// Verifies Unified Battery accepts real boundary percentages and maps every supported power state.
        /// </summary>
        /// <param name="percentage">The reported state of charge.</param>
        /// <param name="chargingStatus">The Unified Battery charging-state byte.</param>
        /// <param name="expectedPowerState">The expected native power-state flags.</param>
        [TestMethod]
        [DataRow(0, 0, BatteryNativeMethods.BatteryPowerDischarging)]
        [DataRow(63, 1, BatteryNativeMethods.BatteryPowerOnLine | BatteryNativeMethods.BatteryPowerCharging)]
        [DataRow(75, 2, BatteryNativeMethods.BatteryPowerOnLine | BatteryNativeMethods.BatteryPowerCharging)]
        [DataRow(100, 3, BatteryNativeMethods.BatteryPowerOnLine)]
        [DataRow(42, 4, 0u)]
        public void UnifiedBatteryDecodesPercentagesAndPowerStates(int percentage, int chargingStatus, uint expectedPowerState)
        {
            // Arrange
            var report = new byte[] { 0x11, 1, 6, 0x18, (byte)percentage, 4, (byte)chargingStatus, 0 };

            // Act
            var succeeded = LogitechHidBatteryStatusDecoder.TryDecodeUnifiedBattery(report, report.Length, true,
                out var chargeLevel, out var powerState);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual((double)percentage, chargeLevel);
            Assert.AreEqual(expectedPowerState, powerState);
        }

        /// <summary>
        /// Verifies legacy zero values remain unknown except when a full-charge status explicitly supplies the level.
        /// </summary>
        /// <param name="chargingStatus">The legacy battery-status byte.</param>
        /// <param name="charging">Whether the status represents active charging.</param>
        [TestMethod]
        [DataRow(0, false)]
        [DataRow(1, true)]
        [DataRow(2, true)]
        [DataRow(3, false)]
        [DataRow(4, true)]
        [DataRow(5, false)]
        [DataRow(6, false)]
        [DataRow(7, false)]
        public void LegacyBatteryDistinguishesUnknownFullAndCharging(int chargingStatus, bool charging)
        {
            // Arrange
            var report = new byte[] { 0x10, 1, 6, 0x08, 0, 0, (byte)chargingStatus };

            // Act
            var succeeded = LogitechHidBatteryStatusDecoder.TryDecodeLevelStatus(report, report.Length,
                out var chargeLevel, out var powerState);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(charging, (powerState & BatteryNativeMethods.BatteryPowerCharging) != 0);

            if (chargingStatus == 3)
            {
                Assert.AreEqual(100.0, chargeLevel);
            }
            else
            {
                Assert.IsNull(chargeLevel);
            }
        }

        /// <summary>
        /// Verifies that a critical battery state is still reported when the device lacks percentage reporting.
        /// </summary>
        [TestMethod]
        public void UnifiedBatteryRequiresPercentageCapability()
        {
            // Arrange
            var report = new byte[] { 0x11, 1, 6, 0x18, 255, 1, 0, 0 };

            // Act
            var succeeded = LogitechHidBatteryStatusDecoder.TryDecodeUnifiedBattery(report, report.Length, false,
                out var chargeLevel, out var powerState);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.IsNull(chargeLevel);

            Assert.AreNotEqual(0u, powerState & BatteryNativeMethods.BatteryPowerCritical);
        }

        /// <summary>
        /// Verifies malformed and out-of-range replies are rejected as sensor readings.
        /// </summary>
        [TestMethod]
        public void DecodersRejectMalformedAndInvalidReadings()
        {
            // Arrange
            var invalidPercentage = new byte[] { 0x11, 1, 6, 0x18, 101, 0, 0, 0 };
            var invalidStatus     = new byte[] { 0x11, 1, 6, 0x18, 50, 0, 255, 0 };

            // Act and assert
            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeUnifiedBattery(null, 8, true, out _, out _));
            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeUnifiedBattery(invalidPercentage, 8, true, out _, out _));
            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeUnifiedBattery(invalidStatus, 8, true, out _, out _));
            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeUnifiedBattery(invalidPercentage, 7, true, out _, out _));
            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeUnifiedBattery(invalidPercentage, 9, true, out _, out _));

            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeLevelStatus(null, 7, out _, out _));
            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeLevelStatus(invalidPercentage, 8, out _, out _));
            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeLevelStatus(invalidStatus, 8, out _, out _));
            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeLevelStatus(invalidPercentage, 6, out _, out _));
            Assert.IsFalse(LogitechHidBatteryStatusDecoder.TryDecodeLevelStatus(invalidPercentage, 9, out _, out _));
        }

        #endregion
    }
}
