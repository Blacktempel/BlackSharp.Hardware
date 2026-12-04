// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.PSU.Decoding;
using BlackSharp.Hardware.PSU.Models;
using BlackSharp.Hardware.PSU.Provider;

namespace BlackSharp.Hardware.PSU.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of PSU model.
    /// </summary>
    [TestClass]
    public sealed class PSUModelTests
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
            var control = new PSUFanControlChannel("PSU/Control/Fan", "Fan", null, true, false, false, 15, null);

            // Act and assert
            Assert.AreEqual(string.Empty, control.SensorID                   );
            Assert.AreEqual(string.Empty, control.WriteSafetyNote            );
            Assert.AreEqual(15          , control.ZeroRPMDutyThresholdPercent);

            Assert.IsTrue(control.CanSetManualDuty);

            Assert.IsFalse(control.CanSetAutomaticMode);
        }

        /// <summary>
        /// Verifies that provider options clone copies all flags and thresholds.
        /// </summary>
        [TestMethod]
        public void ProviderOptionsCloneCopiesAllFlagsAndThresholds()
        {
            // Arrange
            var options = new PSUHardwareProviderOptions
            {
                IncludeHIDDevices                           = false,
                IncludeUSBXpressDevices                     = false,
                IncludeSerialDevices                        = false,
                EnableFanControlWrites                      = true,
                CorsairHIDZeroRPMDutyThresholdPercent       = 22,
                CorsairUSBXpressZeroRPMDutyThresholdPercent = 11,
                IOTimeoutMilliseconds                       = 3333,
            };

            // Act
            var clone = options.Clone();

            // Assert
            Assert.AreNotSame(options, clone);

            Assert.IsFalse(clone.IncludeHIDDevices);
            Assert.IsFalse(clone.IncludeUSBXpressDevices);
            Assert.IsFalse(clone.IncludeSerialDevices);

            Assert.IsTrue(clone.EnableFanControlWrites);

            Assert.AreEqual(22  , clone.CorsairHIDZeroRPMDutyThresholdPercent      );
            Assert.AreEqual(11  , clone.CorsairUSBXpressZeroRPMDutyThresholdPercent);
            Assert.AreEqual(3333, clone.IOTimeoutMilliseconds                      );
        }

        /// <summary>
        /// Verifies that value decoder handles zero and signed extremes.
        /// </summary>
        [TestMethod]
        public void ValueDecoderHandlesZeroAndSignedExtremes()
        {
            // Act and assert
            Assert.AreEqual(0.0    , PSUValueDecoder.DecodeLinear11(0)                     , 0.0001);
            Assert.AreEqual(-1024.0, PSUValueDecoder.DecodeLinear11(0x0400)                , 0.0001);
            Assert.AreEqual(1023.0 , PSUValueDecoder.DecodeLinear11(0x03FF)                , 0.0001);
            Assert.AreEqual(1023.5 , PSUValueDecoder.DecodeUnsignedMantissaLinear11(0xFFFF), 0.0001);
        }

        /// <summary>
        /// Verifies that power estimator rejects non finite and non positive inputs.
        /// </summary>
        [TestMethod]
        public void PowerEstimatorRejectsNonFiniteAndNonPositiveInputs()
        {
            // Act and assert
            Assert.IsFalse(PSUPowerEstimator.TryCalculateEfficiency(0, 100, out var efficiency));

            Assert.AreEqual(0.0, efficiency);

            Assert.IsFalse(PSUPowerEstimator.TryCalculateEfficiency(100, double.PositiveInfinity, out efficiency));

            Assert.AreEqual(0.0, efficiency);

            Assert.IsFalse(PSUPowerEstimator.TryCalculateInputPowerFromEfficiency(100, 0, out var inputPower));

            Assert.AreEqual(0.0, inputPower);

            Assert.IsFalse(PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1000i",
                230,
                double.NaN,
                out inputPower,
                out efficiency));

            Assert.AreEqual(0.0, inputPower);
            Assert.AreEqual(0.0, efficiency);
        }

        /// <summary>
        /// Verifies that power estimator rejects loads beyond the measured profile.
        /// </summary>
        [TestMethod]
        public void PowerEstimatorRejectsLoadBeyondMeasuredProfile()
        {
            // Act
            var succeeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1000i",
                230.0,
                20000.0,
                out var estimatedInputPower,
                out var efficiencyPercent);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.AreEqual(0.0, estimatedInputPower);
            Assert.AreEqual(0.0, efficiencyPercent  );
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create fan control.
        /// </summary>
        /// <param name="isWriteRestricted">The is write restricted used by the operation.</param>
        /// <returns>A new fan control instance.</returns>
        private static PSUFanControlChannel CreateFanControl(bool isWriteRestricted)
        {
            return new PSUFanControlChannel(
                "PSU/Control/Fan",
                "Fan Control",
                "PSU/Sensor/Fan",
                true,
                true,
                isWriteRestricted,
                30,
                "test");
        }

        #endregion
    }
}
