// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.EmbeddedController.Access;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Access
{
    /// <summary>
    /// Exercises measurement decoding, raw-target rounding and exact-request caching.
    /// </summary>
    [TestClass]
    public sealed class LenovoLegionEcStateDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies rounding to the nearest raw table byte, including midpoint cases.
        /// </summary>
        /// <param name="maximumRaw">The maximum table value used as the 100% reference.</param>
        /// <param name="percent">The requested percentage.</param>
        /// <param name="expectedRaw">The expected rounded table byte.</param>
        [TestMethod]
        [DataRow((byte)47, (byte)33, (byte)16)]
        [DataRow((byte)47, (byte)50, (byte)24)]
        [DataRow((byte)47, (byte)1, (byte)0)]
        [DataRow((byte)47, (byte)0, (byte)0)]
        [DataRow((byte)47, (byte)100, (byte)47)]
        [DataRow((byte)100, (byte)1, (byte)1)]
        [DataRow((byte)1, (byte)50, (byte)1)]
        public void RawTargetsRoundPercentages(byte maximumRaw, byte percent, byte expectedRaw)
        {
            // Arrange: use the maximum, requested percentage and expected byte from the data row.
            // Act
            var succeeded = LenovoLegionEcStateDecoder.TryGetRawTarget(maximumRaw, percent, out var targetRaw);

            // Assert
            Assert.IsTrue(succeeded);
            Assert.AreEqual(expectedRaw, targetRaw);
        }

        /// <summary>
        /// Verifies rejection of missing maxima, excessive maxima or percentages above 100.
        /// </summary>
        /// <param name="maximumRaw">The maximum raw table value supplied to conversion.</param>
        /// <param name="percent">The requested percentage supplied to conversion.</param>
        [TestMethod]
        [DataRow((byte)0, (byte)0)]
        [DataRow((byte)0, (byte)50)]
        [DataRow((byte)101, (byte)50)]
        [DataRow(byte.MaxValue, (byte)50)]
        [DataRow((byte)47, (byte)101)]
        public void InvalidMaximumOrPercentageRejectsTarget(byte maximumRaw, byte percent)
        {
            // Arrange
            byte unavailableTarget = 0;

            // Act
            var succeeded = LenovoLegionEcStateDecoder.TryGetRawTarget(maximumRaw, percent, out var targetRaw);

            // Assert: rejected input leaves the output initialized to zero.
            Assert.IsFalse(succeeded);
            Assert.AreEqual(unavailableTarget, targetRaw);
        }

        /// <summary>
        /// Verifies RPM and Celsius endpoints. Out-of-range readings become null.
        /// </summary>
        [TestMethod]
        public void MeasurementsPreserveZeroAndMarkImplausibleValuesUnavailable()
        {
            // Arrange: combine valid zero readings with an excessive RPM value plus an unavailable temperature byte.
            var decoder = new LenovoLegionEcStateDecoder();
            var packet  = LenovoLegionEcPacket.Create(LenovoLegionEcOperation.Query);

            packet.Fan1Raw           = 0;
            packet.Fan2Raw           = 10001;
            packet.CpuTemperature    = 0;
            packet.GpuTemperature    = 125;
            packet.SensorTemperature = byte.MaxValue;

            // Act
            var state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual(0U, state.Fan1Rpm);

            Assert.IsNull(state.Fan2Rpm);

            Assert.AreEqual((byte)0, state.CpuTemperature);
            Assert.AreEqual((byte)125, state.GpuTemperature);

            Assert.IsNull(state.SystemTemperature);

            // Arrange: exercise the accepted RPM ceiling plus values above the RPM or Celsius limits.
            packet.Fan1Raw        = 10000;
            packet.Fan2Raw        = uint.MaxValue;
            packet.CpuTemperature = 126;

            // Act
            state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual(10000U, state.Fan1Rpm);

            Assert.IsNull(state.Fan2Rpm);
            Assert.IsNull(state.CpuTemperature);
        }

        /// <summary>
        /// Verifies null target percentages for invalid raw targets or missing maxima. Manual-mask bits remain intact.
        /// </summary>
        [TestMethod]
        public void UnknownTargetDoesNotInventZeroOrClearManualMode()
        {
            // Arrange: one channel has no maximum; the other target exceeds its original maximum.
            var decoder = new LenovoLegionEcStateDecoder();
            var packet  = LenovoLegionEcPacket.Create(LenovoLegionEcOperation.Query);

            packet.ManualMask     = 3;
            packet.Fan1TargetRaw  = 0;
            packet.Fan1MaximumRaw = 0;
            packet.Fan2TargetRaw  = 48;
            packet.Fan2MaximumRaw = 47;

            // Act
            var state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual(3U, state.ManualMask);

            Assert.IsNull(state.Fan1TargetPercent);
            Assert.IsNull(state.Fan2TargetPercent);
        }

        /// <summary>
        /// Verifies percentage decoding for active channels. Automatic channels have no target percentage.
        /// </summary>
        [TestMethod]
        public void ActiveRawTargetsDecodeToRoundedPercentages()
        {
            // Arrange: put only the first fan in manual mode.
            var decoder = new LenovoLegionEcStateDecoder();
            var packet  = LenovoLegionEcPacket.Create(LenovoLegionEcOperation.Query);

            packet.ManualMask     = 1;
            packet.Fan1TargetRaw  = 16;
            packet.Fan1MaximumRaw = 47;
            packet.Fan2TargetRaw  = 0;
            packet.Fan2MaximumRaw = 47;

            // Act
            var state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual((byte)34, state.Fan1TargetPercent);

            Assert.IsNull(state.Fan2TargetPercent);

            // Arrange: mark both channels manual with a real raw target of zero.
            packet.ManualMask    = 3;
            packet.Fan1TargetRaw = 0;

            // Act
            state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual((byte)0, state.Fan1TargetPercent);
            Assert.AreEqual((byte)0, state.Fan2TargetPercent);
        }

        /// <summary>
        /// Verifies exact cached percentages until a raw target or its original maximum changes.
        /// </summary>
        [TestMethod]
        public void ExactRequestedPercentageSurvivesMatchingRawRefresh()
        {
            // Arrange: cache requested percentages that differ from their rounded raw reconstructions.
            var decoder = new LenovoLegionEcStateDecoder();
            var packet  = LenovoLegionEcPacket.Create(LenovoLegionEcOperation.Query);

            packet.ManualMask     = 3;
            packet.Fan1TargetRaw  = 16;
            packet.Fan1MaximumRaw = 47;
            packet.Fan2TargetRaw  = 1;
            packet.Fan2MaximumRaw = 1;

            decoder.RememberTarget(0, 33, 16, 47);
            decoder.RememberTarget(1, 50, 1, 1);

            // Act
            var state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual((byte)33, state.Fan1TargetPercent);
            Assert.AreEqual((byte)50, state.Fan2TargetPercent);

            // Arrange: change one target byte plus the other channel's original maximum.
            packet.Fan1TargetRaw  = 15;
            packet.Fan2MaximumRaw = 2;

            // Act
            state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual((byte)32, state.Fan1TargetPercent);
            Assert.AreEqual((byte)50, state.Fan2TargetPercent);

            // Arrange: restore the original packet bytes; invalidated requests must stay discarded.
            packet.Fan1TargetRaw  = 16;
            packet.Fan2MaximumRaw = 1;

            // Act
            state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual((byte)34, state.Fan1TargetPercent);
            Assert.AreEqual((byte)100, state.Fan2TargetPercent);
        }

        /// <summary>
        /// Verifies per-fan cache removal, mask-based invalidation and clearing both cached requests.
        /// </summary>
        [TestMethod]
        public void RestorationAndAutomaticModeForgetSuccessfulRequests()
        {
            // Arrange: create two cached requests whose exact percentages differ from their raw reconstructions.
            var decoder = new LenovoLegionEcStateDecoder();
            var packet  = LenovoLegionEcPacket.Create(LenovoLegionEcOperation.Query);

            packet.ManualMask     = 3;
            packet.Fan1TargetRaw  = 16;
            packet.Fan1MaximumRaw = 47;
            packet.Fan2TargetRaw  = 16;
            packet.Fan2MaximumRaw = 47;

            decoder.RememberTarget(0, 33, 16, 47);
            decoder.RememberTarget(1, 33, 16, 47);

            // Act: remove the first cached request, then decode both channels.
            decoder.ForgetTarget(0);
            var state = decoder.Decode(packet);

            // Assert: the first target is reconstructed from the register. The second retains its cached request.
            Assert.AreEqual((byte)34, state.Fan1TargetPercent);
            Assert.AreEqual((byte)33, state.Fan2TargetPercent);

            // Arrange: use an automatic-state packet to trigger cache invalidation.
            packet.ManualMask = 0;

            // Act
            state = decoder.Decode(packet);

            // Assert
            Assert.IsNull(state.Fan1TargetPercent);
            Assert.IsNull(state.Fan2TargetPercent);

            // Arrange: return the manual-mask bits to check that discarded requests remain absent.
            packet.ManualMask = 3;

            // Act
            state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual((byte)34, state.Fan1TargetPercent);
            Assert.AreEqual((byte)34, state.Fan2TargetPercent);

            // Arrange: cache both requests again before testing the whole-cache reset.
            decoder.RememberTarget(0, 33, 16, 47);
            decoder.RememberTarget(1, 33, 16, 47);

            // Act: clear both cached requests before decoding the same raw targets.
            decoder.ForgetTargets();
            state = decoder.Decode(packet);

            // Assert
            Assert.AreEqual((byte)34, state.Fan1TargetPercent);
            Assert.AreEqual((byte)34, state.Fan2TargetPercent);
        }

        #endregion
    }
}
