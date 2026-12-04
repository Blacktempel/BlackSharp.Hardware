// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.CPU.Monitoring;

namespace BlackSharp.Hardware.CPU.Tests.Monitoring
{
    /// <summary>
    /// Verifies the behavior of CPU value decoder.
    /// </summary>
    [TestClass]
    public sealed class CPUValueDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies that Intel temperature requires valid bit.
        /// </summary>
        [TestMethod]
        public void DecodeIntelTemperature_RequiresValidBit()
        {
            // Act and assert
            Assert.IsNull(CPUValueDecoder.DecodeIntelTemperature(20UL << 16, 100));
        }

        /// <summary>
        /// Verifies that Intel temperature uses distance to target.
        /// </summary>
        [TestMethod]
        public void DecodeIntelTemperature_UsesDistanceToTarget()
        {
            // Arrange
            var value = (1UL << 31) | (25UL << 16);

            // Act and assert
            Assert.AreEqual(75.0, CPUValueDecoder.DecodeIntelTemperature(value, 100).Value, 0.0001);
        }

        /// <summary>
        /// Verifies that Intel distance to target requires valid bit.
        /// </summary>
        [TestMethod]
        public void DecodeIntelDistanceToTemperatureTarget_RequiresValidBit()
        {
            // Act and assert
            Assert.IsNull(CPUValueDecoder.DecodeIntelDistanceToTemperatureTarget(20UL << 16));

            Assert.AreEqual(20.0, CPUValueDecoder.DecodeIntelDistanceToTemperatureTarget((1UL << 31) | (20UL << 16)).Value, 0.0001);
        }

        /// <summary>
        /// Verifies that Intel voltage uses thirteen bit scale.
        /// </summary>
        [TestMethod]
        public void DecodeIntelVoltage_UsesThirteenBitScale()
        {
            // Arrange
            var value = 8192UL << 32;

            // Act and assert
            Assert.AreEqual(1.0, CPUValueDecoder.DecodeIntelVoltage(value).Value, 0.0001);
        }

        /// <summary>
        /// Verifies that AMD thermal control decodes temperature.
        /// </summary>
        [TestMethod]
        public void DecodeAmdTctl_AmdThermalControlDecodesTemperature()
        {
            // Arrange
            var raw = (uint)(75.0 * 16777216.0) & 0xFFE00000u;

            // Act and assert
            Assert.AreEqual(75.0, CPUValueDecoder.DecodeAmdTctl(raw).Value, 0.13);
        }

        /// <summary>
        /// Verifies that AMD thermal control rejects empty temperature field.
        /// </summary>
        [TestMethod]
        public void AmdThermalControlRejectsEmptyTemperatureField()
        {
            // Act and assert
            Assert.IsNull(CPUValueDecoder.DecodeAmdTctlRaw(0));
            Assert.IsNull(CPUValueDecoder.DecodeAmdTctl(0));
            Assert.IsNull(CPUValueDecoder.DecodeAmdTdie(0));
        }

        /// <summary>
        /// Verifies that AMD thermal control applies both documented range adjustments.
        /// </summary>
        [TestMethod]
        public void AmdThermalControlAppliesBothDocumentedRangeAdjustments()
        {
            // Arrange
            var raw = (uint)(129.5 * 16777216.0) & 0xFFE00000u;

            // Act and assert
            Assert.AreEqual(129.5, CPUValueDecoder.DecodeAmdTctlRaw(raw | 0x00030000u).Value, 0.13  );
            Assert.AreEqual(49.0 , CPUValueDecoder.DecodeAmdTctlOffset(raw | 0x00030000u)   , 0.0001);
            Assert.AreEqual(80.5 , CPUValueDecoder.DecodeAmdTdie(raw | 0x00030000u).Value   , 0.13  );
            Assert.AreEqual(80.5 , CPUValueDecoder.DecodeAmdTctl(raw | 0x00030000u).Value   , 0.13  );
            Assert.AreEqual(80.5 , CPUValueDecoder.DecodeAmdTctl(raw | 0x00080000u).Value   , 0.13  );
            Assert.AreEqual(80.5 , CPUValueDecoder.DecodeAmdTctl(raw | 0x000B0000u).Value   , 0.13  );
        }

        /// <summary>
        /// Verifies that AMD legacy thermal control applies family 15 offset.
        /// </summary>
        [TestMethod]
        public void DecodeAmdLegacyThermalControl_AppliesFamily15Offset()
        {
            // Arrange
            var raw = (uint)(83.0 * 16777216.0) & 0xFFE00000u;

            // Act and assert
            Assert.AreEqual(34.0, CPUValueDecoder.DecodeAmdLegacyThermalControl(raw | 0x00030000u, 0x15, 0x01).Value, 0.13);

            Assert.IsNull(CPUValueDecoder.DecodeAmdLegacyThermalControl(0, 0x15, 0x01));
        }

        /// <summary>
        /// Verifies how the selector controls direct temperature precision on early Family 15h models.
        /// </summary>
        /// <param name="family">The CPUID family.</param>
        /// <param name="model">The CPUID model.</param>
        /// <param name="flags">The register bits below the raw temperature field.</param>
        /// <param name="expected">The expected temperature in degrees Celsius.</param>
        [TestMethod]
        [DataRow(0x15, 0x01, 0x00000000u, 83.375)]
        [DataRow(0x15, 0x01, 0x00030000u, 34.0)]
        [DataRow(0x15, 0x10, 0x00030000u, 34.375)]
        [DataRow(0x15, 0x30, 0x00080000u, 83.375)]
        [DataRow(0x16, 0x00, 0x00080000u, 83.375)]
        public void DecodeAmdLegacyThermalControlUsesDirectSelector(int family, int model, uint flags, double expected)
        {
            // Arrange
            const uint raw = 667u << 21;

            // Act
            var temperature = CPUValueDecoder.DecodeAmdLegacyThermalControl(raw | flags, family, model);

            // Assert
            Assert.AreEqual(expected, temperature);
        }

        /// <summary>
        /// Verifies that Family 15h indirect temperature ignores reserved bit 19.
        /// </summary>
        [TestMethod]
        public void DecodeAmdLegacyThermalControlUsesIndirectTemperatureSource()
        {
            // Arrange
            const uint raw = 664u << 21;

            // Act
            var hardwareTemperature = CPUValueDecoder.DecodeAmdLegacyThermalControl(raw | 0x00080000u, 0x15, 0x60);
            var reservedSource      = CPUValueDecoder.DecodeAmdLegacyThermalControl(raw | 0x00010000u, 0x15, 0x70);
            var diagnosticSource    = CPUValueDecoder.DecodeAmdLegacyThermalControl(raw | 0x00030000u, 0x15, 0x70);

            // Assert
            Assert.AreEqual(83.0, hardwareTemperature);

            Assert.IsNull(reservedSource);
            Assert.IsNull(diagnosticSource);
        }

        /// <summary>
        /// Verifies that a low elapsed-time clock is valid when the active frequency is plausible.
        /// </summary>
        [TestMethod]
        public void AmdFamily10EffectiveClockPreservesShortActivePeriods()
        {
            // Arrange
            const double timestampFrequencyHz = 3_200_000_000;
            const double referenceClockHz     =   200_000_000;

            // Act
            var shortActivity = CPUValueDecoder.TryCalculateAmdFamily10EffectiveClock(
                2_000_000, 2_000_000, 3_200_000_000, timestampFrequencyHz, referenceClockHz, out var clock, out var activeFraction);

            var idle = CPUValueDecoder.TryCalculateAmdFamily10EffectiveClock(
                0, 0, 3_200_000_000, timestampFrequencyHz, referenceClockHz, out var idleClock, out var idleFraction);

            var invalid = CPUValueDecoder.TryCalculateAmdFamily10EffectiveClock(
                2_000_000, 1_600_000_000, 3_200_000_000, timestampFrequencyHz, referenceClockHz, out _, out _);

            // Assert
            Assert.IsTrue(shortActivity);

            Assert.AreEqual(2_000_000.0, clock);
            Assert.AreEqual(0.000625, activeFraction);

            Assert.IsTrue(idle);

            Assert.AreEqual(0.0, idleClock);
            Assert.AreEqual(0.0, idleFraction);

            Assert.IsFalse(invalid);
        }

        /// <summary>
        /// Verifies that AMD family 15 power uses node cac latest mode.
        /// </summary>
        [TestMethod]
        public void AmdFamily15PowerUsesNodeCacLatestMode()
        {
            // Act
            var  processorTdpRunningAverage =
                CPUValueTestData.EncodeAmdFamily15TdpRunningAverage(0x2000, 0);
            var  packagePowerLimit        = 40u << 16;
            uint runningAveragePowerLimit = 0x80u;
            uint nodeCacLatest            = 50u;

            // Assert
            Assert.AreEqual(
                10.0,
                CPUValueDecoder.DecodeAmdFamily15CpuPower(
                    processorTdpRunningAverage,
                    packagePowerLimit,
                    runningAveragePowerLimit,
                    nodeCacLatest).Value,
                0.0001);
        }

        /// <summary>
        /// Verifies that AMD family 15 power uses running average accumulator mode.
        /// </summary>
        [TestMethod]
        public void AmdFamily15PowerUsesRunningAverageAccumulatorMode()
        {
            // Act
            var  processorTdpRunningAverage =
                CPUValueTestData.EncodeAmdFamily15TdpRunningAverage(0x2000, 800);
            var  packagePowerLimit        = 300u << 16;
            uint runningAveragePowerLimit = 0u;
            var  runningAverageCapture    = (64u << 4) | 2u;

            // Assert
            Assert.AreEqual(
                61.5,
                CPUValueDecoder.DecodeAmdFamily15CpuPower(
                    processorTdpRunningAverage,
                    packagePowerLimit,
                    runningAveragePowerLimit,
                    runningAverageCapture).Value,
                0.0001);
        }

        /// <summary>
        /// Verifies that AMD CCD temperature requires validity bit.
        /// </summary>
        [TestMethod]
        public void DecodeAmdCCDTemperature_RequiresValidityBit()
        {
            // Act and assert
            Assert.IsNull(CPUValueDecoder.DecodeAmdCCDTemperature(400));

            Assert.AreEqual(1.0, CPUValueDecoder.DecodeAmdCCDTemperature(0x800u | 400u).Value, 0.0001);
        }

        /// <summary>
        /// Verifies that AMD CCD temperature rejects reserved raw value.
        /// </summary>
        [TestMethod]
        public void DecodeAmdCCDTemperature_RejectsReservedRawValue()
        {
            // Act and assert
            Assert.IsNull(CPUValueDecoder.DecodeAmdCCDTemperature(0xFFFu));
        }

        /// <summary>
        /// Verifies that energy unit uses register exponent.
        /// </summary>
        [TestMethod]
        public void DecodeEnergyUnit_UsesRegisterExponent()
        {
            // Act and assert
            Assert.AreEqual(0.0000152587890625, CPUValueDecoder.DecodeEnergyUnit(16UL << 8), 0.0000000001);
        }

        /// <summary>
        /// Verifies that power unit uses register exponent.
        /// </summary>
        [TestMethod]
        public void DecodePowerUnit_UsesRegisterExponent()
        {
            // Act and assert
            Assert.AreEqual(0.125, CPUValueDecoder.DecodePowerUnit(3), 0.0001);
        }

        /// <summary>
        /// Verifies that Intel power limits use independent fields.
        /// </summary>
        [TestMethod]
        public void DecodeIntelPowerLimit_IntelPowerLimitsUseIndependentFields()
        {
            // Arrange
            const double powerUnit = 0.125;
            var value              = 80UL | (160UL << 32);

            // Act and assert
            Assert.AreEqual(10.0, CPUValueDecoder.DecodeIntelPowerLimit(value, false, powerUnit), 0.0001);
            Assert.AreEqual(20.0, CPUValueDecoder.DecodeIntelPowerLimit(value, true, powerUnit) , 0.0001);
        }

        /// <summary>
        /// Verifies that effective clock uses APERF and timestamp delta.
        /// </summary>
        [TestMethod]
        public void CalculateEffectiveClock_UsesAperfAndTimestampDelta()
        {
            // Act and assert
            Assert.AreEqual(2000000000.0, CPUValueDecoder.CalculateEffectiveClock(2, 3, 3000000000.0).Value, 0.0001);

            Assert.IsNull(CPUValueDecoder.CalculateEffectiveClock(1, 0, 3000000000.0));
        }

        /// <summary>
        /// Verifies that energy delta wraps at thirty two bits.
        /// </summary>
        [TestMethod]
        public void CalculateWrappedDelta_EnergyDeltaWrapsAtThirtyTwoBits()
        {
            // Act and assert
            Assert.AreEqual(0x20u, CPUValueDecoder.CalculateWrappedDelta(0x10u, 0xFFFFFFF0u));
        }

        /// <summary>
        /// Verifies that accumulated energy increases by the counter delta.
        /// </summary>
        [TestMethod]
        public void CalculateAccumulatedEnergy_IncreasesByTheCounterDelta()
        {
            // Act and assert
            Assert.AreEqual(14.0, CPUValueDecoder.CalculateAccumulatedEnergy(10.0, 20, 12, 0.5), 0.0001);
        }

        /// <summary>
        /// Verifies that accumulated energy handles counter wraparound.
        /// </summary>
        [TestMethod]
        public void CalculateAccumulatedEnergy_HandlesCounterWraparound()
        {
            // Act and assert
            Assert.AreEqual(26.0, CPUValueDecoder.CalculateAccumulatedEnergy(10.0, 0x10u, 0xFFFFFFF0u, 0.5), 0.0001);
        }

        /// <summary>
        /// Verifies that power uses energy delta and elapsed time.
        /// </summary>
        [TestMethod]
        public void CalculatePower_UsesEnergyDeltaAndElapsedTime()
        {
            // Act and assert
            Assert.AreEqual(4.0, CPUValueDecoder.CalculatePower(20, 12, 0.5, 1).Value, 0.0001);
        }

        /// <summary>
        /// Verifies that residency uses counter and timestamp deltas.
        /// </summary>
        [TestMethod]
        public void CalculateResidency_UsesCounterAndTimestampDeltas()
        {
            // Act and assert
            Assert.AreEqual(50.0, CPUValueDecoder.CalculateResidency(150, 100, 200, 100).Value, 0.0001);

            Assert.IsNull(CPUValueDecoder.CalculateResidency(150, 100, 100, 100));
        }

        #endregion
    }
}
