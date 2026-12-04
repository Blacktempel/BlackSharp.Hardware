// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.CPU.Monitoring;

namespace BlackSharp.Hardware.CPU.Tests.Monitoring
{
    /// <summary>
    /// Verifies the legacy AMD clock encodings and reference clock arithmetic.
    /// </summary>
    [TestClass]
    public sealed class AmdLegacyClockDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies the core ratio for each supported AMD frequency and divider layout.
        /// </summary>
        /// <param name="family">The processor family.</param>
        /// <param name="cofVid">The encoded COFVID status register.</param>
        /// <param name="pll">The encoded main PLL value for Family 14h.</param>
        /// <param name="expected">The expected clock ratio.</param>
        [TestMethod]
        [DataRow(0x10, 0x20u, 0u, 24.0)]
        [DataRow(0x11, 0x20u, 0u, 20.0)]
        [DataRow(0x12, 0x81u, 0u, 16.0)]
        [DataRow(0x14, 0xF1u, 8u, 1.5)]
        [DataRow(0x15, 0x20u, 0u, 24.0)]
        [DataRow(0x16, 0x60u, 0u, 12.0)]
        public void CoreMultiplierUsesFamilyLayout(int family, uint cofVid, uint pll, double expected)
        {
            // Arrange
            uint? clockTimingControl = pll;

            // Act
            var multiplier = AmdLegacyClockDecoder.DecodeCoreMultiplier(family, cofVid, clockTimingControl);

            // Assert
            Assert.AreEqual(expected, multiplier);
        }

        /// <summary>
        /// Verifies that the invalid encodings and the unavailable PLL register do not produce a core ratio.
        /// </summary>
        [TestMethod]
        public void InvalidCoreMultiplierEncodingsAreUnavailable()
        {
            // Arrange
            const uint invalidFamily10FrequencyID = 0x30;
            const uint invalidFamily12Divisor     = 0x09;

            // Act
            var family10 = AmdLegacyClockDecoder.DecodeCoreMultiplier(0x10, invalidFamily10FrequencyID, null);
            var family12 = AmdLegacyClockDecoder.DecodeCoreMultiplier(0x12, invalidFamily12Divisor, null);
            var family14 = AmdLegacyClockDecoder.DecodeCoreMultiplier(0x14, 0, null);
            var family17 = AmdLegacyClockDecoder.DecodeCoreMultiplier(0x17, 0, null);

            // Assert
            Assert.IsNull(family10);
            Assert.IsNull(family12);
            Assert.IsNull(family14);
            Assert.IsNull(family17);
        }

        /// <summary>
        /// Verifies that counter wraparound preserves the fractional measured reference frequency.
        /// </summary>
        [TestMethod]
        public void ReferenceClockUsesUnroundedCycleDeltaAcrossWraparound()
        {
            // Arrange
            var measurement = new CPUClockMeasurementPacket
            {
                CounterStart       = (1UL << 48) - 1_000,
                CounterEnd         = 9_619_160,
                ReferenceStart     = 0x20,
                ReferenceEnd       = 0x20,
                ElapsedNanoseconds = 2_000_000,
            };

            // Act
            var clock = AmdLegacyClockDecoder.DecodeReferenceClockHz(0x10, measurement, null);

            // Assert
            Assert.IsTrue(clock.HasValue);

            Assert.AreEqual(200_420_000.0, clock.Value, 0.01);
        }

        /// <summary>
        /// Verifies that one sample or widely separated samples cannot establish a measured clock.
        /// </summary>
        [TestMethod]
        public void ReferenceClockRequiresTwoAgreeingSamples()
        {
            // Arrange
            double[] singleSample = { 200_420_000 };
            double[] separatedSamples = { 182_000_000, 200_420_000, 221_000_000 };

            // Act
            var singleClock    = AmdLegacyClockDecoder.GetMedianReferenceClockHz(singleSample    , singleSample.Length);
            var separatedClock = AmdLegacyClockDecoder.GetMedianReferenceClockHz(separatedSamples, separatedSamples.Length);

            // Assert
            Assert.IsNull(singleClock);
            Assert.IsNull(separatedClock);
        }

        /// <summary>
        /// Verifies that agreeing fractional samples establish a reference despite an outlier.
        /// </summary>
        [TestMethod]
        public void ReferenceClockUsesAgreeingSamplesAndRejectsOutlier()
        {
            // Arrange
            double[] samples = { 203_000_000, 200_400_000, 200_440_000 };

            // Act
            var clock = AmdLegacyClockDecoder.GetMedianReferenceClockHz(samples, samples.Length);

            // Assert
            Assert.AreEqual(200_420_000.0, clock);
        }

        #endregion
    }
}
