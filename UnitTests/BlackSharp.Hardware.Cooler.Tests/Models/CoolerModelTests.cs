// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;

namespace BlackSharp.Hardware.Cooler.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of cooler model.
    /// </summary>
    [TestClass]
    public sealed class CoolerModelTests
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

            Assert.AreEqual(0              , restricted.SupportedModes.Count);
            Assert.AreEqual("Control/Fan"  , restricted.ID                  );
            Assert.AreEqual("Fan Control"  , restricted.Name                );
            Assert.AreEqual("Fan"          , restricted.SensorID            );
            Assert.AreEqual(ControlType.Fan, restricted.ControlType         );
            Assert.AreEqual("test"         , restricted.WriteSafetyNote     );
            Assert.AreEqual(0              , restricted.MinimumDutyPercent  );

            Assert.IsTrue(restricted.IsWriteRestricted);

            Assert.IsFalse(restricted.CanSetCurvePoints);
            Assert.IsFalse(restricted.CanSetConfiguration);

            Assert.IsTrue(writable.CanWrite);

            CollectionAssert.AreEqual(
                new[] { FanControlMode.ManualDuty, FanControlMode.Automatic },
                writable.SupportedModes.ToArray());
        }

        /// <summary>
        /// Verifies that identifier hash is stable and case insensitive.
        /// </summary>
        [TestMethod]
        public void IdentifierHashIsStableAndCaseInsensitive()
        {
            // Arrange
            var first = HardwareIDUtilities.CreatePathID("Cooler", "MSICoreLiquid", @"\\?\hid#vid_0db0&pid_6a05");

            // Act
            var second = HardwareIDUtilities.CreatePathID("Cooler", "MSICoreLiquid", @"\\?\HID#VID_0DB0&PID_6A05");

            // Assert
            Assert.AreEqual(first, second);

            StringAssert.StartsWith(first, "Cooler/MSICoreLiquid/");
        }

        /// <summary>
        /// Verifies that provider options clone copies all flags.
        /// </summary>
        [TestMethod]
        public void ProviderOptionsCloneCopiesAllFlags()
        {
            // Arrange
            var options = new CoolerHardwareProviderOptions
            {
                IncludeHIDDevices               = false,
                IncludeSerialDevices            = false,
                IncludeAsetekDevices            = false,
                IncludeAquaComputerDevices      = false,
                IncludeCorsairDevices           = false,
                IncludeEKDevices                = false,
                IncludeGenericControllerDevices = false,
                IncludeMSICoreLiquidDevices     = false,
                IncludeNZXTDevices              = false,
                EnableFanControlWrites          = true,
                IOTimeoutMilliseconds           = 3210,
            };

            // Act
            var clone = options.Clone();

            // Assert
            Assert.AreNotSame(options, clone);

            Assert.IsFalse(clone.IncludeHIDDevices);
            Assert.IsFalse(clone.IncludeSerialDevices);
            Assert.IsFalse(clone.IncludeAsetekDevices);
            Assert.IsFalse(clone.IncludeAquaComputerDevices);
            Assert.IsFalse(clone.IncludeCorsairDevices);
            Assert.IsFalse(clone.IncludeEKDevices);
            Assert.IsFalse(clone.IncludeGenericControllerDevices);
            Assert.IsFalse(clone.IncludeMSICoreLiquidDevices);
            Assert.IsFalse(clone.IncludeNZXTDevices);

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
        private static CoolerFanControlChannel CreateFanControl(bool isWriteRestricted)
        {
            return new CoolerFanControlChannel(
                "Control/Fan",
                "Fan Control",
                "Fan",
                ControlType.Fan,
                true,
                true,
                isWriteRestricted,
                0,
                "test");
        }

        #endregion
    }
}
