// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Decoding;

namespace BlackSharp.Hardware.CPU.Monitoring
{
    /// <summary>
    /// Provides the CPU value decoder implementation used by the hardware monitoring system.
    /// </summary>
    public static class CPUValueDecoder
    {
        #region Fields

        /// <summary>
        /// Masks the temperature source selector in the Family 15h indirect temperature register.
        /// </summary>
        private const uint AmdIndirectTemperatureSelectionMask = 0x00030000;

        /// <summary>
        /// Defines the minimum Family 10h C0 multiplier: FID zero and DID four.
        /// </summary>
        private const double MinimumAmdFamily10CoreMultiplier = 0.5;

        /// <summary>
        /// Defines the maximum Family 10h C0 multiplier: FID 2Fh and DID zero.
        /// </summary>
        private const double MaximumAmdFamily10CoreMultiplier = 31.5;

        /// <summary>
        /// Allows small timing and reference clock differences at the Family 10h counter limits.
        /// </summary>
        private const double AmdFamily10CounterTolerance = 0.05;

        /// <summary>
        /// Masks the 48 bits implemented by the Family 10h performance counter.
        /// </summary>
        private const ulong AmdFamily10PerformanceCounterMask = (1UL << 48) - 1;

        #endregion

        #region Public

        /// <summary>
        /// Processes decode Intel temperature for the CPU value decoder component.
        /// </summary>
        /// <param name="thermalStatus">The thermal status used by the operation.</param>
        /// <param name="tjMaxCelsius">The tj max celsius used by the operation.</param>
        /// <returns>The value produced by decode Intel temperature.</returns>
        public static double? DecodeIntelTemperature(ulong thermalStatus, double tjMaxCelsius)
        {
            // Bit 31 marks the digital reading as valid; bits 22:16 are the distance below TjMax rather than an
            // absolute temperature.
            if ((thermalStatus & (1UL << 31)) == 0 || tjMaxCelsius <= 0)
            {
                return null;
            }

            var distance    = (thermalStatus >> 16) & 0x7F;
            var temperature = tjMaxCelsius - distance;

            return temperature >= -40 && temperature <= 150 ? temperature : (double?)null;
        }

        /// <summary>
        /// Processes decode Intel voltage for the CPU value decoder component.
        /// </summary>
        /// <param name="performanceStatus">The performance status used by the operation.</param>
        /// <returns>The value produced by decode Intel voltage.</returns>
        public static double? DecodeIntelVoltage(ulong performanceStatus)
        {
            var raw = (performanceStatus >> 32) & 0xFFFF;

            if (raw == 0)
            {
                return null;
            }

            var voltage = raw / 8192.0;

            return voltage > 0 && voltage < 3.0 ? voltage : (double?)null;
        }

        /// <summary>
        /// Processes decode AMD tctl for the CPU value decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode AMD tctl.</param>
        /// <returns>The value produced by decode AMD tctl.</returns>
        public static double? DecodeAmdTctl(uint value)
        {
            var temperature = DecodeAmdTctlRaw(value);

            if (!temperature.HasValue)
            {
                return null;
            }

            // RangeSel and TjSel extend the encoded temperature range. Their 49-degree adjustment belongs to the
            // reported Tctl value itself and is not a separate Tctl-to-Tdie offset.
            var tctl = temperature.Value - DecodeAmdTctlOffset(value);

            return tctl >= -40 && tctl <= 150 ? tctl : (double?)null;
        }

        /// <summary>
        /// Processes decode AMD tctl raw for the CPU value decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode AMD tctl raw.</param>
        /// <returns>The value produced by decode AMD tctl raw.</returns>
        public static double? DecodeAmdTctlRaw(uint value)
        {
            var raw = value & 0xFFE00000u;

            if (raw == 0)
            {
                return null;
            }

            return raw * (1.0 / 16777216.0);
        }

        /// <summary>
        /// Processes decode AMD tctl offset for the CPU value decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode AMD tctl offset.</param>
        /// <returns>The value produced by decode AMD tctl offset.</returns>
        public static double DecodeAmdTctlOffset(uint value)
        {
            return (value & 0x00030000u) == 0x00030000u || (value & 0x00080000u) != 0
                 ? 49.0
                 : 0.0;
        }

        /// <summary>
        /// Processes decode AMD tdie for the CPU value decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode AMD tdie.</param>
        /// <returns>The value produced by decode AMD tdie.</returns>
        public static double? DecodeAmdTdie(uint value)
        {
            return DecodeAmdTctl(value);
        }

        /// <summary>
        /// Decodes the temperature from an AMD legacy thermal control register.
        /// </summary>
        /// <param name="value">The raw thermal control register value.</param>
        /// <param name="family">The CPUID family.</param>
        /// <param name="model">The CPUID model.</param>
        /// <returns>The temperature in degrees Celsius, or <see langword="null"/> for an invalid reading.</returns>
        public static double? DecodeAmdLegacyThermalControl(uint value, int family, int model)
        {
            if (IsAmdFamily15IndirectTemperatureModel(family, model))
            {
                // A nonzero selector is reserved or returns a diagnostic input rather than the hardware temperature.
                if ((value & AmdIndirectTemperatureSelectionMask) != 0)
                {
                    return null;
                }

                var indirectTemperature = (value >> 21) / 8.0;

                return indirectTemperature <= 150 ? indirectTemperature : (double?)null;
            }

            var hasTemperatureOffset = (family is 0x15 or 0x16) && (value & 0x00030000u) == 0x00030000u;
            var raw = value >> 21;

            // Family 15h models 00h–0Fh use CurTmp[10:2] in the offset range.
            if (hasTemperatureOffset && family == 0x15 && model is >= 0x00 and <= 0x0F)
            {
                raw &= 0x7FCu;
            }

            if (raw == 0)
            {
                return null;
            }

            var temperature = raw / 8.0;

            if (hasTemperatureOffset)
            {
                temperature -= 49.0;
            }

            return temperature >= -40 && temperature <= 150 ? temperature : (double?)null;
        }

        /// <summary>
        /// Processes decode AMD family 15 CPU power for the CPU value decoder component.
        /// </summary>
        /// <param name="processorTdpRunningAverage">The processor TDP running average used by the operation.</param>
        /// <param name="packagePowerLimit">The package power limit used by the operation.</param>
        /// <param name="runningAveragePowerLimit">The running average power limit used by the operation.</param>
        /// <param name="runningAverageCapture">The running average capture used by the operation.</param>
        /// <returns>The value produced by decode AMD family 15 CPU power.</returns>
        public static double? DecodeAmdFamily15CpuPower(
            uint processorTdpRunningAverage,
            uint packagePowerLimit,
            uint runningAveragePowerLimit,
            uint runningAverageCapture)
        {
            // Family 15h exposes a scaling factor plus two alternative running-average encodings.
            // Decode the enable bit before applying the corresponding legacy formula.
            var tdpToWatt = DecodeAmdFamily15TdpToWatt(processorTdpRunningAverage);

            if (!tdpToWatt.HasValue)
            {
                return null;
            }

            var    basePower = (packagePowerLimit >> 16) & 0xFFFFu;
            double power;

            if ((runningAveragePowerLimit & 0x80u) != 0)
            {
                var nodeCacLatest = runningAverageCapture & 0xFFFu;

                power = basePower * tdpToWatt.Value + nodeCacLatest / 10.0;
            }
            else
            {
                var apmTdpLimit = (processorTdpRunningAverage >> 16) & 0x1FFFu;

                if (apmTdpLimit == 0)
                {
                    return null;
                }

                var runningAverageAccumulator = (int)((runningAverageCapture >> 4) & 0x1FFFFFu);

                if (runningAverageAccumulator == 0xFFFFF)
                {
                    return null;
                }

                if ((runningAverageCapture & (1u << 25)) != 0)
                {
                    runningAverageAccumulator = -runningAverageAccumulator;
                }

                var range      = (int)(runningAverageCapture & 0xFu) + 1;
                var currentTdp = basePower + runningAverageAccumulator / Math.Pow(2.0, range);

                power = (apmTdpLimit - currentTdp) * tdpToWatt.Value;
            }

            return power > 0 && power < 1000.0 ? power : (double?)null;
        }

        /// <summary>
        /// Processes decode AMD CCD temperature for the CPU value decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode AMD CCD temperature.</param>
        /// <returns>The value produced by decode AMD CCD temperature.</returns>
        public static double? DecodeAmdCCDTemperature(uint value)
        {
            // Bit 11 is the valid flag and 0x7FF is the hardware's unavailable sentinel, not a temperature sample.
            if ((value & 0x800u) == 0)
            {
                return null;
            }

            var raw = value & 0x7FFu;

            if (raw == 0x7FFu)
            {
                return null;
            }

            var temperature = raw * 0.125 - 49.0;

            return temperature >= -40 && temperature <= 150 ? temperature : (double?)null;
        }

        /// <summary>
        /// Processes decode energy unit for the CPU value decoder component.
        /// </summary>
        /// <param name="unitRegister">The unit register used by the operation.</param>
        /// <returns>The value produced by decode energy unit.</returns>
        public static double DecodeEnergyUnit(ulong unitRegister)
        {
            return RaplEnergyCounter.DecodeEnergyUnit(unitRegister);
        }

        /// <summary>
        /// Processes decode power unit for the CPU value decoder component.
        /// </summary>
        /// <param name="unitRegister">The unit register used by the operation.</param>
        /// <returns>The value produced by decode power unit.</returns>
        public static double DecodePowerUnit(ulong unitRegister)
        {
            var exponent = (int)(unitRegister & 0xF);

            return Math.Pow(0.5, exponent);
        }

        /// <summary>
        /// Processes decode Intel power limit for the CPU value decoder component.
        /// </summary>
        /// <param name="powerLimitRegister">The power limit register used by the operation.</param>
        /// <param name="secondaryLimit">The secondary limit used by the operation.</param>
        /// <param name="powerUnitWatts">The power unit watts used by the operation.</param>
        /// <returns>The value produced by decode Intel power limit.</returns>
        public static double DecodeIntelPowerLimit(ulong powerLimitRegister, bool secondaryLimit, double powerUnitWatts)
        {
            var shift = secondaryLimit ? 32 : 0;
            var raw   = (powerLimitRegister >> shift) & 0x7FFF;

            return raw * powerUnitWatts;
        }

        /// <summary>
        /// Processes decode Intel distance to temperature target for the CPU value decoder component.
        /// </summary>
        /// <param name="thermalStatus">The thermal status used by the operation.</param>
        /// <returns>The value produced by decode Intel distance to temperature target.</returns>
        public static double? DecodeIntelDistanceToTemperatureTarget(ulong thermalStatus)
        {
            if ((thermalStatus & (1UL << 31)) == 0)
            {
                return null;
            }

            return (thermalStatus >> 16) & 0x7F;
        }

        /// <summary>
        /// Calculates effective clock.
        /// </summary>
        /// <param name="aperfDelta">The APERF delta used by the operation.</param>
        /// <param name="timestampDelta">The timestamp delta used by the operation.</param>
        /// <param name="timestampFrequencyHz">The timestamp frequency hz used by the operation.</param>
        /// <returns>The calculated effective clock value.</returns>
        public static double? CalculateEffectiveClock(ulong aperfDelta, ulong timestampDelta, double timestampFrequencyHz)
        {
            if (timestampDelta == 0 || timestampFrequencyHz <= 0)
            {
                return null;
            }

            var result = aperfDelta * timestampFrequencyHz / timestampDelta;

            return result > 0 && result < 10000000000.0 ? result : (double?)null;
        }

        /// <summary>
        /// Calculates wrapped delta.
        /// </summary>
        /// <param name="current">The current used by the operation.</param>
        /// <param name="previous">The previous used by the operation.</param>
        /// <returns>The calculated wrapped delta value.</returns>
        public static uint CalculateWrappedDelta(uint current, uint previous)
        {
            return unchecked(current - previous);
        }

        /// <summary>
        /// Calculates accumulated energy.
        /// </summary>
        /// <param name="accumulatedEnergyJoules">The accumulated energy joules used by the operation.</param>
        /// <param name="current">The current used by the operation.</param>
        /// <param name="previous">The previous used by the operation.</param>
        /// <param name="energyUnitJoules">The energy unit joules used by the operation.</param>
        /// <returns>The calculated accumulated energy value.</returns>
        public static double CalculateAccumulatedEnergy(
            double accumulatedEnergyJoules,
            uint current,
            uint previous,
            double energyUnitJoules)
        {
            return accumulatedEnergyJoules + CalculateWrappedDelta(current, previous) * energyUnitJoules;
        }

        /// <summary>
        /// Calculates power.
        /// </summary>
        /// <param name="current">The current used by the operation.</param>
        /// <param name="previous">The previous used by the operation.</param>
        /// <param name="energyUnitJoules">The energy unit joules used by the operation.</param>
        /// <param name="elapsedSeconds">The elapsed seconds used by the operation.</param>
        /// <returns>The calculated power value.</returns>
        public static double? CalculatePower(uint current, uint previous, double energyUnitJoules, double elapsedSeconds)
        {
            if (energyUnitJoules <= 0 || elapsedSeconds <= 0)
            {
                return null;
            }

            return CalculateWrappedDelta(current, previous) * energyUnitJoules / elapsedSeconds;
        }

        /// <summary>
        /// Calculates residency.
        /// </summary>
        /// <param name="current">The current used by the operation.</param>
        /// <param name="previous">The previous used by the operation.</param>
        /// <param name="timestampCurrent">The timestamp current used by the operation.</param>
        /// <param name="timestampPrevious">The timestamp previous used by the operation.</param>
        /// <returns>The calculated residency value.</returns>
        public static double? CalculateResidency(ulong current, ulong previous, ulong timestampCurrent, ulong timestampPrevious)
        {
            // Unsigned subtraction intentionally preserves deltas across counter wraparound.
            var timestampDelta = unchecked(timestampCurrent - timestampPrevious);

            if (timestampDelta == 0)
            {
                return null;
            }

            var value = unchecked(current - previous) * 100.0 / timestampDelta;

            return value >= 0 && value <= 100.5 ? Math.Min(100.0, value) : (double?)null;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Calculates the elapsed-time Family 10h effective clock from a non-halted cycle interval.
        /// </summary>
        /// <param name="counterStart">The 48-bit cycle count at the start of the interval.</param>
        /// <param name="counterEnd">The 48-bit cycle count at the end of the interval.</param>
        /// <param name="elapsedNanoseconds">The elapsed nanoseconds, or zero if the counter was just started.</param>
        /// <param name="referenceClockHz">The reference clock used to bound the maximum core frequency.</param>
        /// <returns>The effective clock in hertz, or null if the measurement is invalid.</returns>
        internal static double? CalculateAmdFamily10NonHaltedEffectiveClock(
            ulong counterStart, ulong counterEnd, ulong elapsedNanoseconds, double referenceClockHz)
        {
            if (elapsedNanoseconds == 0 || referenceClockHz <= 0
             || (counterStart | counterEnd) > AmdFamily10PerformanceCounterMask)
            {
                return null;
            }

            // The hardware counter wraps at 48 bits; a valid interval can cross that boundary.
            var cycles           = unchecked(counterEnd - counterStart) & AmdFamily10PerformanceCounterMask;
            var effectiveClockHz = cycles * 1_000_000_000.0 / elapsedNanoseconds;
            var maximumClockHz   = referenceClockHz * MaximumAmdFamily10CoreMultiplier * (1.0 + AmdFamily10CounterTolerance);

            return effectiveClockHz <= maximumClockHz ? effectiveClockHz : null;
        }

        /// <summary>
        /// Calculates elapsed-time Family 10h clock and activity from coherent TSC and C0 cycle deltas.
        /// </summary>
        /// <param name="aperfDelta">The cycles counted at the actual frequency while active.</param>
        /// <param name="mperfDelta">The cycles counted at the P0 reference frequency while active.</param>
        /// <param name="timestampDelta">The elapsed cycles counted at the P0 reference frequency.</param>
        /// <param name="timestampFrequencyHz">The measured TSC frequency in hertz.</param>
        /// <param name="referenceClockHz">The reference clock used to bound possible C0 frequencies.</param>
        /// <param name="effectiveClockHz">Receives the elapsed-time average frequency in hertz.</param>
        /// <param name="activeFraction">Receives the active fraction on a scale from zero to one.</param>
        /// <returns>Whether the C0 cycle deltas are consistent with the elapsed time and frequency limits.</returns>
        internal static bool TryCalculateAmdFamily10EffectiveClock(
            ulong aperfDelta, ulong mperfDelta, ulong timestampDelta, double timestampFrequencyHz,
            double referenceClockHz, out double effectiveClockHz, out double activeFraction)
        {
            effectiveClockHz = 0;
            activeFraction   = 0;

            if (timestampDelta == 0 || timestampFrequencyHz <= 0 || referenceClockHz <= 0)
            {
                return false;
            }

            // Two unchanged C0 counters represent a fully idle interval.
            if (mperfDelta == 0)
            {
                return aperfDelta == 0;
            }

            var fraction    = mperfDelta / (double)timestampDelta;
            var activeClock = aperfDelta * timestampFrequencyHz / mperfDelta;

            if (fraction > 1.0 + AmdFamily10CounterTolerance
             || activeClock < referenceClockHz * MinimumAmdFamily10CoreMultiplier * (1.0 - AmdFamily10CounterTolerance)
             || activeClock > referenceClockHz * MaximumAmdFamily10CoreMultiplier * (1.0 + AmdFamily10CounterTolerance))
            {
                return false;
            }

            // Reject impossible C0 frequencies; a short active interval may still have a very low elapsed-time average.
            activeFraction   = Math.Min(fraction, 1.0);
            effectiveClockHz = aperfDelta * timestampFrequencyHz / timestampDelta;

            return true;
        }

        /// <summary>
        /// Identifies Family 15h models that expose reported temperature through the root complex's indexed PCI registers.
        /// </summary>
        /// <param name="family">The CPUID processor family.</param>
        /// <param name="model">The CPUID processor model.</param>
        /// <returns><see langword="true"/> for Family 15h models 60h through 7Fh; otherwise, <see langword="false"/>.</returns>
        internal static bool IsAmdFamily15IndirectTemperatureModel(int family, int model)
        {
            return family == 0x15 && model is >= 0x60 and <= 0x7F;
        }

        #endregion

        #region Private

        /// <summary>
        /// Decodes an AMD Family 15h TDP value to watts.
        /// </summary>
        /// <param name="processorTdpRunningAverage">The processor TDP running average used by the operation.</param>
        /// <returns>The decoded power value in watts.</returns>
        private static double? DecodeAmdFamily15TdpToWatt(uint processorTdpRunningAverage)
        {
            var raw = ((processorTdpRunningAverage >> 10) & 0x3Fu) |
                ((processorTdpRunningAverage & 0x3FFu) << 6);

            return raw == 0 ? (double?)null : raw / 65536.0;
        }

        #endregion
    }
}
