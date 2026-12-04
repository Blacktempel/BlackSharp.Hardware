// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.PowerMonitor.Interop;
using BlackSharp.Hardware.PowerMonitor.Models;
using BlackSharp.Hardware.PowerMonitor.Provider;

namespace BlackSharp.Hardware.PowerMonitor.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of power monitor model.
    /// </summary>
    [TestClass]
    public sealed class PowerMonitorModelTests
    {
        #region Public

        /// <summary>
        /// Verifies that fan control exposes modes only when writes are enabled.
        /// </summary>
        [TestMethod]
        public void FanControlExposesModesOnlyWhenWritesAreEnabled()
        {
            // Arrange
            var restricted = CreateFanControl(true);

            // Act
            var writable = CreateFanControl(false);

            // Assert
            Assert.IsFalse(restricted.CanWrite);

            Assert.AreEqual(0, restricted.SupportedModes.Count);

            Assert.IsTrue(writable.CanWrite);

            CollectionAssert.AreEqual(
                new[] { FanControlMode.ManualDuty, FanControlMode.Automatic },
                writable.SupportedModes.ToArray());
            Assert.AreEqual(ControlType.Fan, writable.ControlType);

            Assert.IsFalse(writable.CanSetCurvePoints);
            Assert.IsFalse(writable.CanSetConfiguration);
        }

        /// <summary>
        /// Verifies that fan control constructor normalizes null text fields.
        /// </summary>
        [TestMethod]
        public void FanControlConstructorNormalizesNullTextFields()
        {
            // Arrange
            var control = new PowerMonitorFanControlChannel(
                "PowerMonitor/Control/Fan",
                "Fan",
                null,
                true,
                false,
                false,
                null);

            // Act and assert
            Assert.AreEqual(string.Empty, control.SensorID       );
            Assert.AreEqual(string.Empty, control.WriteSafetyNote);

            Assert.IsTrue(control.CanSetManualDuty);

            Assert.IsFalse(control.CanSetAutomaticMode);
        }

        /// <summary>
        /// Verifies that hardware constructor rejects null device.
        /// </summary>
        [TestMethod]
        public void HardwareConstructorRejectsNullDevice()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new PowerMonitorHardware(null));
        }

        /// <summary>
        /// Verifies that identifier hash is stable and case insensitive.
        /// </summary>
        [TestMethod]
        public void IdentifierHashIsStableAndCaseInsensitive()
        {
            // Arrange
            var first = PowerMonitorIdentifier.Create("ThermalGrizzlyWireViewPro2Serial", @"USB\VID_0483&PID_5740");

            // Act
            var second = PowerMonitorIdentifier.Create("ThermalGrizzlyWireViewPro2Serial", @"usb\vid_0483&pid_5740");

            // Assert
            Assert.AreEqual(first, second);

            StringAssert.StartsWith(first, "PowerMonitor/ThermalGrizzlyWireViewPro2Serial/");
        }

        /// <summary>
        /// Verifies that provider options clone copies all flags.
        /// </summary>
        [TestMethod]
        public void ProviderOptionsCloneCopiesAllFlags()
        {
            // Arrange
            var options = new PowerMonitorHardwareProviderOptions
            {
                IncludeHIDDevices      = false,
                IncludeSerialDevices   = false,
                EnableFanControlWrites = true,
                IOTimeoutMilliseconds  = 3210,
            };

            // Act
            var clone = options.Clone();

            // Assert
            Assert.AreNotSame(options, clone);

            Assert.IsFalse(clone.IncludeHIDDevices);
            Assert.IsFalse(clone.IncludeSerialDevices);

            Assert.IsTrue(clone.EnableFanControlWrites);

            Assert.AreEqual(3210, clone.IOTimeoutMilliseconds);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create fan control.
        /// </summary>
        /// <param name="isWriteRestricted">The is write restricted used by the operation.</param>
        /// <returns>A new fan control instance.</returns>
        private static PowerMonitorFanControlChannel CreateFanControl(bool isWriteRestricted)
        {
            return new PowerMonitorFanControlChannel(
                "PowerMonitor/Control/Fan",
                "Fan Control",
                "PowerMonitor/Sensor/Fan",
                true,
                true,
                isWriteRestricted,
                "test");
        }

        #endregion
    }
}
