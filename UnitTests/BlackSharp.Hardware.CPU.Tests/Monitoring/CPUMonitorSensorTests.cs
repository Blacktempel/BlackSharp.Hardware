// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.CPU.Access;
using BlackSharp.Hardware.CPU.Detection;
using BlackSharp.Hardware.CPU.Models;
using BlackSharp.Hardware.CPU.Monitoring;
using BlackSharp.Hardware.CPU.Provider;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.CPU.Tests.Monitoring
{
    /// <summary>
    /// Verifies the behavior of CPU monitor sensor.
    /// </summary>
    [TestClass]
    public sealed class CPUMonitorSensorTests
    {
        #region Fields

        /// <summary>
        /// Represents two logical processors in a single simulated package.
        /// </summary>
        private static readonly IReadOnlyList<CPULogicalProcessorTarget> s_targets =
            Array.AsReadOnly(new[]
            {
                new CPULogicalProcessorTarget(0, 0),
                new CPULogicalProcessorTarget(0, 1),
            });

        #endregion

        #region Public

        /// <summary>
        /// Verifies that the Intel PMU sample is reported as a rate and never fabricated when unavailable.
        /// </summary>
        [TestMethod]
        public void IntelLastLevelCacheMissesRequireCompleteValidSample()
        {
            // Arrange
            var access = new TestCPUAccess { CacheMissesPerSample = 75 };
            var hardware = CreateIntelTemperatureHardware(access);

            // Act and assert
            hardware.Refresh();

            var measuredProcessors = access.CacheMissMeasurementAttempts;

            Assert.IsGreaterThan(0, measuredProcessors);
            AssertSensor(hardware, "Last-level cache misses", measuredProcessors * 75000);

            hardware.Refresh();

            Assert.AreEqual(measuredProcessors, access.CacheMissMeasurementAttempts);

            var unavailable = CreateIntelTemperatureHardware(new TestCPUAccess());
            unavailable.Refresh();

            AssertNoSensor(unavailable, "Last-level cache misses");
        }

        /// <summary>
        /// Retries a transient PMU failure after sampling the remaining logical processors.
        /// </summary>
        [TestMethod]
        public void IntelLastLevelCacheMissesRetryTransientFailure()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                CacheMissesPerSample    = 75,
                CacheMissFailureAttempt = 2,
            };

            var hardware = CreateIntelTemperatureHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsGreaterThan(2, access.CacheMissMeasurementAttempts);
            AssertSensor(hardware, "Last-level cache misses", (access.CacheMissMeasurementAttempts - 1) * 75000);
        }

        /// <summary>
        /// Verifies that AMD thermal-control range adjustment is applied to the combined tctl tdie sensor.
        /// </summary>
        [TestMethod]
        public void AmdThermalControlWithRangeAdjustmentExposesCorrectedCombinedSensor()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                ThermalControlValue = EncodeAmdThermalControl(129.5) | 0x00030000u,
            };

            var hardware = CreateAmdTemperatureHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            AssertSensor(hardware, "CPU (Tctl/Tdie)", 80.5);

            AssertNoSensor(hardware, "CPU (Tctl)"             );
            AssertNoSensor(hardware, "CPU (Tdie)"             );
            AssertNoSensor(hardware, "CPU Package"            );
            AssertNoSensor(hardware, "CPU Package Temperature");
        }

        /// <summary>
        /// Verifies that legacy AMD bus and configured core clocks preserve the measured fractional reference.
        /// </summary>
        [TestMethod]
        public void AmdLegacyClockUsesMeasuredReferenceWithoutRounding()
        {
            // Arrange
            var access = new TestCPUAccess { AmdSignature = 0x00100F52 };
            const ulong calibrationCofVid = 0x20; // Multiplier 24.

            access.AmdBusClockSamples.Enqueue(new CPUClockMeasurementPacket
            {
                CounterEnd         = 9_606_000,
                ElapsedNanoseconds = 2_000_000,
                ReferenceStart     = calibrationCofVid,
                ReferenceEnd       = calibrationCofVid,
            });

            access.AmdBusClockSamples.Enqueue(new CPUClockMeasurementPacket
            {
                CounterEnd         = 9_620_160,
                ElapsedNanoseconds = 2_000_000,
                ReferenceStart     = calibrationCofVid,
                ReferenceEnd       = calibrationCofVid,
            });

            access.AmdBusClockSamples.Enqueue(new CPUClockMeasurementPacket
            {
                CounterEnd         = 9_636_000,
                ElapsedNanoseconds = 2_000_000,
                ReferenceStart     = calibrationCofVid,
                ReferenceEnd       = calibrationCofVid,
            });

            access.MsrValues[AmdLegacyClockDecoder.CofVidStatusRegister] = 0x60; // Multiplier 12.

            var hardware = CreateAmdClockHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(AmdLegacyClockDecoder.CalibrationSampleCount, access.AmdBusClockDurations.Count);

            Assert.IsTrue(access.AmdBusClockDurations.All(duration => duration == AmdLegacyClockDecoder.CalibrationDurationMicroseconds));

            AssertSensor(hardware, "Bus Clock"   , 200_420_000);
            AssertSensor(hardware, "Core 0 Clock", 2_405_040_000);
            AssertSensor(hardware, "Core 0 Ratio", 12);
        }

        /// <summary>
        /// Verifies that Family 10h discards a counter reset and resumes measuring from the new baseline.
        /// </summary>
        [TestMethod]
        public void AmdFamily10EffectiveClockRecoversAfterACounterReset()
        {
            // Arrange
            var access = new TestCPUAccess { AmdSignature = 0x00100FA0, TimestampCyclesPerMillisecond = 3_200_000 };

            access.MsrValues[0xC0010015] = 1UL << 24;
            access.MsrValues[0x10]       = 4_000_000_000;
            access.MsrValues[0xE7]       = 2_000_000_000;
            access.MsrValues[0xE8]       = 2_000_000_000;
            access.MsrValues[AmdLegacyClockDecoder.CofVidStatusRegister] = 0x10;

            var hardware = CreateAmdClockHardware(access);
            hardware.Refresh();

            // Act
            access.MsrValues[0x10] += 3_200_000_000;
            access.MsrValues[0xE7] = 100;
            access.MsrValues[0xE8] = 100;

            hardware.Refresh();

            // Assert
            AssertNoSensor(hardware, "Core 0 Effective Clock");
            AssertNoSensor(hardware, "Average Effective Clock");

            AssertSensor(hardware, "Core 0 Clock", 3_200_000_000);

            // Act
            access.MsrValues[0x10] += 3_200_000_000;
            access.MsrValues[0xE7] += 1_600_000_000;
            access.MsrValues[0xE8] += 1_600_000_000;

            hardware.Refresh();

            // Assert
            AssertSensor(hardware, "Core 0 Effective Clock", 1_600_000_000);
        }

        /// <summary>
        /// Verifies that Family 10h requires the core P0 TSC reference for effective clocks.
        /// </summary>
        [TestMethod]
        public void AmdFamily10EffectiveClockRequiresTheCoreTscReference()
        {
            // Arrange
            var access = new TestCPUAccess { AmdSignature = 0x00100FA0, TimestampCyclesPerMillisecond = 3_200_000 };

            access.MsrValues[0xC0010015] = 0;
            access.MsrValues[0x10]       = 4_000_000_000;
            access.MsrValues[0xE7]       = 2_000_000_000;
            access.MsrValues[0xE8]       = 2_000_000_000;
            access.MsrValues[AmdLegacyClockDecoder.CofVidStatusRegister] = 0x10;

            var hardware = CreateAmdClockHardware(access);
            hardware.Refresh();

            // Act
            access.MsrValues[0x10] += 3_200_000_000;
            access.MsrValues[0xE7] += 1_600_000_000;
            access.MsrValues[0xE8] += 1_600_000_000;

            hardware.Refresh();

            // Assert
            AssertNoSensor(hardware, "Core 0 Effective Clock");
            AssertNoSensor(hardware, "Average Active Cores");

            AssertSensor(hardware, "Core 0 Clock", 3_200_000_000);
        }

        /// <summary>
        /// Verifies that a Family 10h batch requests adjacent clock counters and discards an incoherent interval.
        /// </summary>
        [TestMethod]
        public void AmdFamily10EffectiveClockDiscardsIncoherentPairedCounters()
        {
            // Arrange
            var access = new TestCPUAccess { AmdSignature = 0x00100FA0, TimestampCyclesPerMillisecond = 3_200_000 };

            access.MsrValues[0xC0010015]                                = 1UL << 24;
            access.MsrValues[0x10]                                      = 4_000_000_000;
            access.MsrValues[0xE8]                                      = 2_000_000_000;
            access.MsrValues[0xE7]                                      = 2_000_000_000;
            access.MsrValues[AmdLegacyClockDecoder.CofVidStatusRegister] = 0x10;

            var hardware = CreateAmdClockHardware(access);
            hardware.Refresh();

            // Act
            access.MsrValues[0x10] += 3_200_000_000;
            access.MsrValues[0xE8] += 3_200_000_000;
            access.MsrValues[0xE7] +=   320_000_000;

            hardware.Refresh();

            // Assert
            var expectedBatch = new uint[] { 0x10, 0xE8, 0xE7, AmdLegacyClockDecoder.CofVidStatusRegister, 0xC0010015 };

            CollectionAssert.AreEqual(expectedBatch, access.LastMsrBatch);

            AssertNoSensor(hardware, "Core 0 Effective Clock");
            AssertNoSensor(hardware, "Average Effective Clock");

            AssertSensor(hardware, "Core 0 Clock", 3_200_000_000);

            // Act
            access.MsrValues[0x10] += 3_200_000_000;
            access.MsrValues[0xE8] += 1_600_000_000;
            access.MsrValues[0xE7] += 1_600_000_000;

            hardware.Refresh();

            // Assert
            AssertSensor(hardware, "Core 0 Effective Clock", 1_600_000_000);
        }

        /// <summary>
        /// Verifies that the Family 10h driver measurement preserves idle cores and excludes incomplete package samples.
        /// </summary>
        [TestMethod]
        public void AmdFamily10DriverEffectiveClockUsesCompleteNonHaltedCycleIntervals()
        {
            // Arrange
            const ulong counterPeriod = 1UL << 48;
            var access = new TestCPUAccess { AmdSignature = 0x00100FA0 };

            access.MsrValues[AmdLegacyClockDecoder.CofVidStatusRegister] = 0x10;

            access.AmdFamily10ClockSamples.Enqueue(new CPUClockMeasurementPacket());
            access.AmdFamily10ClockSamples.Enqueue(new CPUClockMeasurementPacket());

            var hardware = CreateAmdClockHardware(access, useDriverEffectiveClock: true, coreCount: 2);

            // Assert
            CollectionAssert.AreEqual(new[] { AmdLegacyClockDecoder.CofVidStatusRegister }, access.LastMsrBatch);

            Assert.AreEqual(0u, access.AmdFamily10ClockDurationMicroseconds);

            Assert.IsEmpty(access.AmdFamily10ClockSamples);

            AssertNoSensor(hardware, "Core 0 Effective Clock");
            AssertNoSensor(hardware, "Average Effective Clock");

            // Act
            access.AmdFamily10ClockSamples.Enqueue(new CPUClockMeasurementPacket
            {
                CounterStart       = counterPeriod - 800_000_000,
                CounterEnd         = 800_000_000,
                ElapsedNanoseconds = 1_000_000_000,
            });

            access.AmdFamily10ClockSamples.Enqueue(new CPUClockMeasurementPacket
            {
                CounterStart       = 100,
                CounterEnd         = 100,
                ElapsedNanoseconds = 1_000_000_000,
            });

            hardware.Refresh();

            // Assert
            AssertSensor(hardware, "Core 0 Clock", 3_200_000_000);
            AssertSensor(hardware, "Core 0 Effective Clock", 1_600_000_000);
            AssertSensor(hardware, "Core 1 Effective Clock", 0);
            AssertSensor(hardware, "Average Effective Clock", 800_000_000);

            AssertNoSensor(hardware, "Average Active Cores");

            // Act
            access.AmdFamily10ClockSamples.Enqueue(new CPUClockMeasurementPacket
            {
                CounterEnd         = 14_000_000,
                ElapsedNanoseconds = 1_000_000_000,
            });

            access.AmdFamily10ClockSamples.Enqueue(null);

            hardware.Refresh();

            // Assert
            AssertSensor(hardware, "Core 0 Effective Clock", 14_000_000);

            AssertNoSensor(hardware, "Core 1 Effective Clock");
            AssertNoSensor(hardware, "Average Effective Clock");
        }

        /// <summary>
        /// Verifies that a changing calibration sample does not create a bus sensor and that COFVID still reports the nominally scaled core clock.
        /// </summary>
        [TestMethod]
        public void AmdLegacyClockDoesNotLabelNominalFallbackAsMeasuredBus()
        {
            // Arrange
            var access = new TestCPUAccess { AmdSignature = 0x00100F52 };

            // This stable sample cannot establish the clock on its own.
            access.AmdBusClockSamples.Enqueue(new CPUClockMeasurementPacket
            {
                CounterEnd         = 9_620_160,
                ElapsedNanoseconds = 2_000_000,
                ReferenceStart     = 0x20,
                ReferenceEnd       = 0x20,
            });

            access.AmdBusClockSamples.Enqueue(new CPUClockMeasurementPacket
            {
                CounterEnd         = 9_620_160,
                ElapsedNanoseconds = 2_000_000,
                ReferenceStart     = 0x20,
                ReferenceEnd       = 0x60,
            });

            access.MsrValues[AmdLegacyClockDecoder.CofVidStatusRegister] = 0x60;

            var hardware = CreateAmdClockHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(AmdLegacyClockDecoder.CalibrationAttemptCount, access.AmdBusClockDurations.Count);

            AssertNoSensor(hardware, "Bus Clock");

            AssertSensor(hardware, "Core 0 Clock", 2_400_000_000);
            AssertSensor(hardware, "Core 0 Ratio", 12);
        }

        /// <summary>
        /// Verifies the combined AMD Tctl/Tdie sensor at zero thermal-control offset.
        /// </summary>
        [TestMethod]
        public void AmdThermalControlWithoutOffsetExposesReferenceCombinedTctlTdieSensor()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                ThermalControlValue = EncodeAmdThermalControl(64.0),
            };

            var hardware = CreateAmdTemperatureHardware(access, 0, 2);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.IsGreaterThan(0, access.AmdSmnRequests.Count);

            Assert.IsTrue(access.AmdSmnRequests.All(request => request == new SmnRequest(2u, 0x00059800u)));

            AssertSensor(hardware, "CPU (Tctl/Tdie)", 64.0);

            AssertNoSensor(hardware, "CPU (Tctl)"             );
            AssertNoSensor(hardware, "CPU (Tdie)"             );
            AssertNoSensor(hardware, "CPU Package"            );
            AssertNoSensor(hardware, "CPU Package Temperature");
        }

        /// <summary>
        /// Verifies that AMD empty thermal control does not expose zero degree tctl tdie sensor.
        /// </summary>
        [TestMethod]
        public void AmdEmptyThermalControlDoesNotExposeZeroDegreeTctlTdieSensor()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                ThermalControlValue = 0,
            };

            access.SetAmdPciConfig(0x00, 0x18, 0x03, 0x00A4, EncodeAmdThermalControl(50.0));

            var hardware = CreateAmdTemperatureHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(0, access.AmdPciConfigRequests.Count);
            AssertNoSensor(hardware, "CPU (Tctl/Tdie)");
            AssertNoSensor(hardware, "CPU (Tctl)"     );
            AssertNoSensor(hardware, "CPU (Tdie)"     );
        }

        /// <summary>
        /// Verifies that the specified legacy models read reported temperature through PCI function 3.
        /// </summary>
        /// <param name="signature">The CPUID signature reported by the test processor.</param>
        /// <param name="rangeSelection">The raw temperature-range control bits.</param>
        /// <param name="expectedTemperature">The decoded temperature in degrees Celsius.</param>
        [TestMethod]
        [DataRow(0x00100F52u, 0x00000000u, 83.0)]
        [DataRow(0x00600F12u, 0x00030000u, 34.0)]
        public void AmdLegacyThermalControlReadsMiscControlPciRegister(
            uint signature,
            uint rangeSelection,
            double expectedTemperature)
        {
            // Arrange
            var access = new TestCPUAccess
            {
                AmdSignature        = signature,
                ThermalControlValue = EncodeAmdThermalControl(61.0),
            };

            access.SetAmdPciConfig(0x00, 0x18, 0x03, 0x00A4, EncodeAmdThermalControl(83.0) | rangeSelection);

            var hardware = CreateAmdTemperatureHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(0, access.AmdSmnRequests.Count);

            AssertSensor(hardware, "CPU (Tctl/Tdie)", expectedTemperature);

            AssertNoSensor(hardware, "CPU (Tctl)");
            AssertNoSensor(hardware, "CPU (Tdie)");
        }

        /// <summary>
        /// Verifies that the specified Family 15h models exclusively use the indexed temperature register.
        /// </summary>
        /// <param name="signature">The CPUID signature reported by the test processor.</param>
        [TestMethod]
        [DataRow(0x00660F01u)]
        [DataRow(0x00670F00u)]
        public void AmdFamily15ThermalControlUsesTheIndexedTemperatureRegister(uint signature)
        {
            // Arrange
            var access = new TestCPUAccess
            {
                AmdSignature        = signature,
                ThermalControlValue = EncodeAmdThermalControl(61.0),
            };

            access.AmdSmnValues[0xD8200CA4] = EncodeAmdThermalControl(83.0);
            access.SetAmdPciConfig(0x00, 0x18, 0x03, 0x00A4, EncodeAmdThermalControl(71.0));

            var hardware = CreateAmdTemperatureHardware(access, amdHostBridgeIndex: 2);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(0, access.AmdPciConfigRequests.Count);

            Assert.IsGreaterThan(0, access.AmdSmnRequests.Count);

            Assert.IsTrue(access.AmdSmnRequests.All(request => request == new SmnRequest(0u, 0xD8200CA4u)));

            AssertSensor(hardware, "CPU (Tctl/Tdie)", 83.0);
        }

        /// <summary>
        /// Verifies that the selected Family 15h CPUs report no temperature if their indexed temperature register cannot be read.
        /// </summary>
        [TestMethod]
        public void AmdFamily15IndexedTemperatureFailureLeavesTheSensorUnavailable()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                AmdSignature        = 0x00660F01,
                ThermalControlValue = EncodeAmdThermalControl(61.0),
            };

            access.SetAmdPciConfig(0x00, 0x18, 0x03, 0x00A4, EncodeAmdThermalControl(71.0));

            var hardware = CreateAmdTemperatureHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(0, access.AmdPciConfigRequests.Count);

            Assert.IsGreaterThan(0, access.AmdSmnRequests.Count);

            Assert.IsTrue(access.AmdSmnRequests.All(request => request == new SmnRequest(0u, 0xD8200CA4u)));

            AssertNoSensor(hardware, "CPU (Tctl/Tdie)");
        }

        /// <summary>
        /// Verifies that the specified unknown AMD family does not probe temperature registers.
        /// </summary>
        [TestMethod]
        public void AmdUnknownThermalControlFamilyDoesNotProbeTemperatureRegisters()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                AmdSignature        = 0x00400F00,
                ThermalControlValue = EncodeAmdThermalControl(61.0),
            };

            access.SetAmdPciConfig(0x00, 0x18, 0x03, 0x00A4, EncodeAmdThermalControl(71.0));

            var hardware = CreateAmdTemperatureHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(0, access.AmdPciConfigRequests.Count);
            Assert.AreEqual(0, access.AmdSmnRequests.Count);

            AssertNoSensor(hardware, "CPU (Tctl/Tdie)");
        }

        /// <summary>
        /// Verifies that AMD family 15 power exposes reference CPU power sensor.
        /// </summary>
        [TestMethod]
        public void AmdFamily15PowerExposesReferenceCpuPowerSensor()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                AmdSignature = 0x00600F12,
            };

            access.SetAmdPciConfig(
                0x00,
                0x18,
                0x05,
                0x00E8,
                CPUValueTestData.EncodeAmdFamily15TdpRunningAverage(0x2000, 0));
            access.SetAmdPciConfig(0x00, 0x18, 0x04, 0x01B8, 40u << 16);
            access.SetAmdPciConfig(0x00, 0x18, 0x04, 0x015C, 0x80     );
            access.SetAmdPciConfig(0x00, 0x18, 0x04, 0x01C0, 50       );

            var hardware = CreateAmdFamily15PowerHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            AssertSensor(hardware, "CPU Power", 10.0);

            AssertNoSensor(hardware, "CPU Package Power");
            AssertNoSensor(hardware, "CPU Cores Power"  );
            AssertNoSensor(hardware, "Core 0 Power"     );
        }

        /// <summary>
        /// Verifies the reference names of directly reported AMD CCD sensors.
        /// </summary>
        [TestMethod]
        public void AmdDirectCcdSensorsUseReferenceNamesWithoutSyntheticAverageOrMaximum()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                ThermalControlValue = EncodeAmdThermalControl(64.0),
            };

            access.AmdSmnValues[0x00059800u + 0x154u] = EncodeAmdCcdTemperature(61.0);
            access.AmdSmnValues[0x00059800u + 0x158u] = EncodeAmdCcdTemperature(58.0);

            var hardware = CreateAmdTemperatureHardware(access, 2);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            AssertSensor(hardware, "CPU CCD1 (Tdie)", 61.0);
            AssertSensor(hardware, "CPU CCD2 (Tdie)", 58.0);

            AssertNoSensor(hardware, "CCD 1 Temperature"      );
            AssertNoSensor(hardware, "CCD 2 Temperature"      );
            AssertNoSensor(hardware, "Average CCD Temperature");
            AssertNoSensor(hardware, "Maximum CCD Temperature");
        }

        /// <summary>
        /// Verifies that Intel temperature sensors use reference visible names.
        /// </summary>
        [TestMethod]
        public void IntelTemperatureSensorsUseReferenceVisibleNames()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                TjMaxCelsius         = 100,
                CoreThermalStatus    = EncodeIntelThermalStatus(25),
                PackageThermalStatus = EncodeIntelThermalStatus(20),
            };

            var hardware = CreateIntelTemperatureHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            AssertSensor(hardware, "Core 0"                  , 75.0);
            AssertSensor(hardware, "Core 0 Distance to TjMAX", 25.0);
            AssertSensor(hardware, "Core Max"                , 75.0);
            AssertSensor(hardware, "CPU Package"             , 80.0);

            AssertNoSensor(hardware, "Core 0 Temperature"                        );
            AssertNoSensor(hardware, "Core 0 Distance to Temperature Target"     );
            AssertNoSensor(hardware, "Maximum Core Temperature"                  );
            AssertNoSensor(hardware, "CPU Package Temperature"                   );
            AssertNoSensor(hardware, "CPU Package Distance to Temperature Target");
        }

        /// <summary>
        /// Verifies a core batch shares performance status and updates voltage when a clock counter is unavailable.
        /// </summary>
        [TestMethod]
        public void IntelClockAndVoltageShareOnePerformanceStatusReadPerCore()
        {
            // Arrange
            const uint performanceStatusRegister = 0x00000198;

            var access = new TestCPUAccess
            {
                MaximumBasicLeaf = 0x16,
                NominalClockMHz  = 3000,
            };

            access.MsrValues[0x000000CE] = 30UL << 8;
            access.MsrValues[performanceStatusRegister] =
                (30UL << 8) | (8192UL << 32);

            var hardware = CreateHardware(
                access,
                CPUVendor.Intel,
                new CPUHardwareProviderOptions
                {
                    IncludeLoadSensors         = false,
                    IncludeDetailedLoadSensors = false,
                    IncludeClockSensors        = true,
                    IncludeRatioSensors        = true,
                    IncludeVoltageSensors      = true,
                    IncludePowerSensors        = false,
                    IncludeEnergySensors       = false,
                    IncludeResidencySensors    = false,
                    IncludeStatusSensors       = false,
                    IncludeAmdPmtSensors       = false,
                    IncludeTemperatureSensors  = false,
                    MaximumAmdCCDSensors       = 0,
                });

            access.MsrReadCounts.Clear();

            int batchCountBeforeRefresh = access.MsrBatchCount;

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(batchCountBeforeRefresh + 1, access.MsrBatchCount);
            Assert.AreEqual(1, access.MsrReadCounts[performanceStatusRegister]);

            Assert.IsTrue(hardware.Sensors.Any(sensor => sensor.SensorType == SensorType.Voltage && sensor.Value == 1.0));
        }

        /// <summary>
        /// Verifies that the enabled core metrics use separate counter deltas and suppress an unsupported idle state.
        /// </summary>
        [TestMethod]
        public void IntelClockAndResidencyUseIndependentCounterDeltas()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                MaximumBasicLeaf = 0x16,
                NominalClockMHz  = 3000,
            };

            access.CPUIDValues[new CPUIDKey(0x15, 0)] = new CPUIDRegisters(1, 125, 24_000_000, 0);
            access.MsrValues[0xCE]        = 30UL << 8;
            access.MsrValues[0x10]        = 4000;
            access.MsrValues[0xE8]        = 2000;
            access.MsrValues[0xE7]        = 1000;
            access.MsrValues[0x3FC]       = 250;
            access.MsrValues[0x3FD]       = 1000;

            var hardware = CreateHardware(
                access,
                CPUVendor.Intel,
                new CPUHardwareProviderOptions
                {
                    IncludeLoadSensors               = false,
                    IncludeDetailedLoadSensors       = false,
                    IncludeIntelLastLevelCacheMisses = false,
                    IncludeVoltageSensors            = false,
                    IncludePowerSensors              = false,
                    IncludeEnergySensors             = false,
                    IncludeStatusSensors             = false,
                    IncludeAmdPmtSensors             = false,
                    IncludeTemperatureSensors        = false,
                });

            hardware.Refresh();

            access.MsrValues[0x10]  += 1000;
            access.MsrValues[0xE8]  += 600;
            access.MsrValues[0xE7]  += 500;
            access.MsrValues[0x3FC] += 100;
            access.MsrValues[0x3FD] += 300;

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(3_600_000_000D, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/Core/0/Clock"         , StringComparison.Ordinal)).Value);
            Assert.AreEqual(36D           , hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/Core/0/Ratio"         , StringComparison.Ordinal)).Value);
            Assert.AreEqual(1_800_000_000D, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/Core/0/EffectiveClock", StringComparison.Ordinal)).Value);
            Assert.AreEqual(0.5D          , hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/ActiveCoreAverage"    , StringComparison.Ordinal)).Value);
            Assert.AreEqual(10D           , hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/Residency/C3"         , StringComparison.Ordinal)).Value);
            Assert.AreEqual(30D           , hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/Residency/C6"         , StringComparison.Ordinal)).Value);

            Assert.IsFalse(hardware.Sensors.Any(sensor => sensor.ID.EndsWith("/Residency/C7", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies that Intel rapl power sensors use reference visible names.
        /// </summary>
        [TestMethod]
        public void IntelRaplPowerSensorsUseReferenceVisibleNames()
        {
            // Arrange
            var access = new TestCPUAccess();

            access.MsrValues[0x00000606] = (16UL << 8) | 3UL;
            access.MsrValues[0x00000611] = 1000;
            access.MsrValues[0x00000639] = 2000;
            access.MsrValues[0x00000641] = 3000;
            access.MsrValues[0x00000619] = 4000;
            access.MsrValues[0x0000064D] = 5000;

            // Act
            var hardware = CreateIntelRaplHardware(access);

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            access.MsrValues[0x00000611] = 2000;
            access.MsrValues[0x00000639] = 3000;
            access.MsrValues[0x00000641] = 4000;
            access.MsrValues[0x00000619] = 5000;
            access.MsrValues[0x0000064D] = 6000;

            hardware.Refresh();

            Assert.IsTrue(hardware.LastRefreshSucceeded);

            AssertSensorExists(hardware, "CPU Package Power" );
            AssertSensorExists(hardware, "IA Cores Power"    );
            AssertSensorExists(hardware, "GT Cores Power"    );
            AssertSensorExists(hardware, "Total DRAM Power"  );
            AssertSensorExists(hardware, "Total System Power");

            AssertNoSensor(hardware, "CPU Cores Power"   );
            AssertNoSensor(hardware, "CPU Graphics Power");
            AssertNoSensor(hardware, "Memory Power"      );
            AssertNoSensor(hardware, "Platform Power"    );
        }

        /// <summary>
        /// Verifies Intel status sensor reference names and deduplicated logging.
        /// </summary>
        [TestMethod]
        public void IntelStatusSensorsUseReferenceVisibleNamesWithoutLoggedDuplicates()
        {
            // Arrange
            var access = new TestCPUAccess();

            access.MsrValues[0x0000019C] = 1UL | (1UL << 4) | (1UL << 10);
            access.MsrValues[0x000001B1] = 1UL | (1UL << 4) | (1UL << 10);

            var hardware = CreateIntelStatusHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            AssertSensor(hardware, "Core 0 Thermal Throttling"        , 1.0);
            AssertSensor(hardware, "Core 0 Critical Temperature"      , 1.0);
            AssertSensor(hardware, "Core 0 Power Limit Exceeded"      , 1.0);
            AssertSensor(hardware, "Package/Ring Thermal Throttling"  , 1.0);
            AssertSensor(hardware, "Package/Ring Critical Temperature", 1.0);
            AssertSensor(hardware, "Package/Ring Power Limit Exceeded", 1.0);

            AssertNoSensor(hardware, "Core 0 Power Limit"              );
            AssertNoSensor(hardware, "Core 0 Thermal Throttling Logged");
            AssertNoSensor(hardware, "Thermal Throttling"              );
            AssertNoSensor(hardware, "Thermal Throttling Logged"       );
            AssertNoSensor(hardware, "Critical Temperature"            );
            AssertNoSensor(hardware, "Critical Temperature Logged"     );
            AssertNoSensor(hardware, "Power Limit"                     );
            AssertNoSensor(hardware, "Power Limit Logged"              );
        }

        /// <summary>
        /// Verifies that AMD PMT sensors use reference visible names.
        /// </summary>
        [TestMethod]
        public void AmdPmtSensorsUseReferenceVisibleNames()
        {
            // Arrange
            var table = new byte[0x400];

            table.WriteSingleLittleEndian(0x14 , 61.5f );
            table.WriteSingleLittleEndian(0x1EC, 12.25f);
            table.WriteSingleLittleEndian(0x1FC, 48.5f );
            table.WriteSingleLittleEndian(0x20C, 4.2f  );
            table.WriteSingleLittleEndian(0xA4 , 7.75f );
            table.WriteSingleLittleEndian(0x104, 72.0f );
            table.WriteSingleLittleEndian(0x144, 5.1f  );

            var access = new TestCPUAccess
            {
                ThermalControlValue = EncodeAmdThermalControl(64.0),
                PmtTableVersion     = 0x00190001,
                PmtTable            = table,
            };

            var hardware = CreateAmdPmtHardware(access);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            AssertSensor(hardware, "CPU SoC"               , 61.5 );
            AssertSensor(hardware, "L3 Cache 1 Power"      , 12.25);
            AssertSensor(hardware, "L3 Cache 1"            , 48.5 );
            AssertSensor(hardware, "L3 Cache 1 Clock"      , 4200000000.0, 1000.0);
            AssertSensor(hardware, "Core 0 Power (AMD PMT)", 7.75);
            AssertSensor(hardware, "Core0"                 , 72.0);
            AssertSensor(hardware, "Core 0 Clock (AMD PMT)", 5100000000.0, 1000.0);

            AssertNoSensor(hardware, "CPU SoC 1 Temperature" );
            AssertNoSensor(hardware, "CPU L3 1 Temperature"  );
            AssertNoSensor(hardware, "CPU L3 1 Power"        );
            AssertNoSensor(hardware, "CPU L3 1 Clock"        );
            AssertNoSensor(hardware, "CPU Core 1 Temperature");
            AssertNoSensor(hardware, "CPU Core 1 Power"      );
            AssertNoSensor(hardware, "CPU Core 1 Clock"      );
        }

        /// <summary>
        /// Verifies that version-specific Ryzen SMU fields become CPU sensors with the correct units.
        /// </summary>
        [TestMethod]
        public void AmdPmtRyzenSmuScalarsArePublished()
        {
            var table = new byte[0x8BC];

            table.WriteSingleLittleEndian(  3 * sizeof(float),  120.0f);
            table.WriteSingleLittleEndian( 11 * sizeof(float),   63.0f);
            table.WriteSingleLittleEndian( 48 * sizeof(float),   84.0f);
            table.WriteSingleLittleEndian( 70 * sizeof(float), 2000.0f);
            table.WriteSingleLittleEndian(539 * sizeof(float),   52.0f);

            var access = new TestCPUAccess
            {
                PmtTableVersion = 0x00540004,
                PmtTable        = table,
            };

            var hardware = CreateAmdPmtHardware(access);

            hardware.Refresh();

            AssertSensor(hardware, "PPT Power"                   , 120.0);
            AssertSensor(hardware, "CPU Package Temperature"     , 63.0);
            AssertSensor(hardware, "TDC Current"                 , 84.0);
            AssertSensor(hardware, "Infinity Fabric Clock (FCLK)", 2_000_000_000.0, 1000.0);
            AssertSensor(hardware, "L3 Cache 1"                  , 52.0);
        }

        /// <summary>
        /// Verifies that Granite Ridge publishes the measured PPT separately from its limit.
        /// </summary>
        /// <param name="includeVoltageSensors">Whether the voltage option is enabled.</param>
        [TestMethod]
        [DataRow(true )]
        [DataRow(false)]
        public void GraniteRidgePmtPublishesPackageTelemetry(bool includeVoltageSensors)
        {
            // Arrange
            var table = new byte[0x994];

            table.WriteSingleLittleEndian(  2 * sizeof(float), 200.0f );
            table.WriteSingleLittleEndian(  3 * sizeof(float), 190.0f );
            table.WriteSingleLittleEndian( 11 * sizeof(float),  74.0f );
            table.WriteSingleLittleEndian( 26 * sizeof(float), 192.0f );
            table.WriteSingleLittleEndian(277 * sizeof(float), 196.5f );
            table.WriteSingleLittleEndian(317 * sizeof(float),   1.25f);
            table.WriteSingleLittleEndian(595 * sizeof(float),  63.0f );
            table.WriteSingleLittleEndian(596 * sizeof(float),  65.0f );

            var access = new TestCPUAccess
            {
                AmdSignature    = 0x00B40F40,
                PmtTableVersion = 0x00620205,
                PmtTable        = table,
            };

            var hardware = CreateAmdPmtHardware(access, includeVoltageSensors);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(196.5, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/SMU/PPT.Power"          , StringComparison.Ordinal)).Value);
            Assert.AreEqual(200.0, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/SMU/PPT.Limit"          , StringComparison.Ordinal)).Value);
            Assert.AreEqual( 74.0, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/SMU/Package.Temperature", StringComparison.Ordinal)).Value);

            Assert.IsFalse(hardware.Sensors.Any(sensor => sensor.ID.EndsWith("/PMT/SoC/0/Temperature", StringComparison.Ordinal)));

            AssertSensor(hardware, "L3 Cache 1", 63.0);
            AssertSensor(hardware, "L3 Cache 2", 65.0);

            var voltage = hardware.Sensors.SingleOrDefault(sensor => sensor.ID.EndsWith("/PMT/Core/0/Voltage", StringComparison.Ordinal));

            if (includeVoltageSensors)
            {
                Assert.IsNotNull(voltage);
                Assert.AreEqual(1.25, voltage.Value);
            }
            else
            {
                Assert.IsNull(voltage);
            }
        }

        /// <summary>
        /// Verifies that PMT version 0x00621202 publishes its PPT measurements.
        /// The test also checks core telemetry and L3 temperatures from the same table.
        /// </summary>
        [TestMethod]
        public void Pmt621202PublishesVersionSpecificTelemetry()
        {
            // Arrange
            var table = new byte[0x994];

            table.WriteSingleLittleEndian(  0 * sizeof(float),  200.0f );
            table.WriteSingleLittleEndian(  1 * sizeof(float),  125.5f );
            table.WriteSingleLittleEndian(  2 * sizeof(float),  215.0f );
            table.WriteSingleLittleEndian(  3 * sizeof(float),  110.0f );
            table.WriteSingleLittleEndian( 26 * sizeof(float),  135.0f );
            table.WriteSingleLittleEndian(277 * sizeof(float),  196.5f );
            table.WriteSingleLittleEndian(301 * sizeof(float),    7.5f );
            table.WriteSingleLittleEndian(317 * sizeof(float),    1.25f);
            table.WriteSingleLittleEndian(333 * sizeof(float),   72.0f );
            table.WriteSingleLittleEndian(349 * sizeof(float),    5.0f );
            table.WriteSingleLittleEndian(595 * sizeof(float),   63.0f );
            table.WriteSingleLittleEndian(596 * sizeof(float),   65.0f );

            var access = new TestCPUAccess
            {
                AmdSignature    = 0x00B40F40,
                PmtTableVersion = 0x00621202,
                PmtTable        = table,
            };

            var hardware = CreateAmdPmtHardware(access, true);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(  200.0, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/SMU/PPT.Limit"     , StringComparison.Ordinal)).Value);
            Assert.AreEqual(  125.5, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/SMU/PPT.Power"     , StringComparison.Ordinal)).Value);
            Assert.AreEqual(  215.0, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/SMU/PPT.Fast.Limit", StringComparison.Ordinal)).Value);
            Assert.AreEqual(  110.0, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/SMU/PPT.Slow.Power", StringComparison.Ordinal)).Value);
            Assert.AreEqual(  135.0, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/SMU/PPT.Fast.Power", StringComparison.Ordinal)).Value);

            Assert.AreEqual(            7.5 , hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/Core/0/Power"      , StringComparison.Ordinal)).Value);
            Assert.AreEqual(            1.25, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/Core/0/Voltage"    , StringComparison.Ordinal)).Value);
            Assert.AreEqual(           72.0 , hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/Core/0/Temperature", StringComparison.Ordinal)).Value);
            Assert.AreEqual(5_000_000_000.0 , hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/PMT/Core/0/Clock"      , StringComparison.Ordinal)).Value);

            AssertSensor(hardware, "L3 Cache 1", 63.0);
            AssertSensor(hardware, "L3 Cache 2", 65.0);
        }

        /// <summary>
        /// Verifies the complete default Intel and AMD sensor models against a deterministic register source.
        /// </summary>
        [TestMethod]
        public void CompleteVendorModelsExerciseAllEnabledSensorFamilies()
        {
            // Act and assert
            foreach (var vendor in new[] { CPUVendor.Intel, CPUVendor.Amd })
            {
                var access = new TestCPUAccess
                {
                    MaximumBasicLeaf     = 0x16,
                    NominalClockMHz      = 4000,
                    TjMaxCelsius         = 100,
                    CoreThermalStatus    = EncodeIntelThermalStatus(25),
                    PackageThermalStatus = EncodeIntelThermalStatus(20),
                    ThermalControlValue  = EncodeAmdThermalControl(65),
                };

                // Supply fixture MSR values for the optional sensor paths in one refresh.
                foreach (var register in new uint[]
                {
                    0x000000E8, 0x000000E7, 0x00000198, 0x0000019C, 0x000001A2,
                    0x000001B1, 0x000000CE, 0x00000606, 0x00000610, 0x00000611,
                    0x00000619, 0x00000639, 0x00000641, 0x0000064D, 0x0000064F,
                    0x000003FC, 0x000003FD, 0x000003FE, 0xC0010299, 0xC001029A,
                    0xC001029B,
                })
                {
                    access.MsrValues[register] = (1UL << 31) | (25UL << 16) | 100;
                }

                access.MsrValues[0x00000606]              = 0;
                access.MsrValues[0xC0010299]              = 0;
                access.AmdSmnValues[0x00059800u + 0x154u] = EncodeAmdCcdTemperature(60);
                access.AmdSmnValues[0x00059800u + 0x158u] = EncodeAmdCcdTemperature(61);

                var hardware = CreateHardware(
                    access,
                    vendor,
                    new CPUHardwareProviderOptions
                    {
                        MaximumAmdCCDSensors = 2,
                    });

                hardware.Refresh();
                hardware.Refresh();

                Assert.IsTrue(hardware.Sensors.Count > 0);

                _ = hardware.ID;
                _ = hardware.Name;
                _ = hardware.HardwareType;
                _ = hardware.Manufacturer;
                _ = hardware.Model;
                _ = hardware.SerialNumber;
                _ = hardware.Information;
                _ = hardware.Controls;
                _ = hardware.SubHardware;
                _ = hardware.Identity;
                _ = hardware.LastRefreshSucceeded;
                _ = hardware.LastRefreshUtc;

                foreach (var sensor in hardware.Sensors)
                {
                    _ = sensor.ID;
                    _ = sensor.Name;
                    _ = sensor.SensorType;
                    _ = sensor.Unit;
                    _ = sensor.Value;
                }
            }
        }

        /// <summary>
        /// Verifies rich Intel, AMD and unknown CPUID topologies through the complete detector.
        /// </summary>
        [TestMethod]
        public void DetectorDecodesExtendedLegacyFeatureAndCacheTopologies()
        {
            // Act and assert
            foreach (var vendor in new[] { CPUVendor.Intel, CPUVendor.Amd, CPUVendor.Unknown })
            {
                var access = new TestCPUAccess
                {
                    Vendor              = vendor,
                    MaximumBasicLeaf    = vendor == CPUVendor.Unknown ? 4u : 0x1Fu,
                    MaximumExtendedLeaf = vendor == CPUVendor.Unknown ? 0u : 0x8000001Fu,
                };
                var signature = vendor == CPUVendor.Amd ? 0x00A20F10u : 0x000906E0u;

                access.CPUIDValues[new CPUIDKey(1, 0)]          = new CPUIDRegisters(signature, 0x00020000, uint.MaxValue, uint.MaxValue);
                access.CPUIDValues[new CPUIDKey(7, 0)]          = new CPUIDRegisters(1, uint.MaxValue, uint.MaxValue, uint.MaxValue);
                access.CPUIDValues[new CPUIDKey(7, 1)]          = new CPUIDRegisters(uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue);
                access.CPUIDValues[new CPUIDKey(0x80000001, 0)] = new CPUIDRegisters(0, 0, uint.MaxValue, uint.MaxValue);
                access.CPUIDValues[new CPUIDKey(0x80000007, 0)] = new CPUIDRegisters(0, 0, 0, uint.MaxValue);
                access.CPUIDValues[new CPUIDKey(0x8000001F, 0)] = new CPUIDRegisters(uint.MaxValue, 0, 0, 0);
                access.CPUIDValues[new CPUIDKey(0x1A, 0)]       = new CPUIDRegisters(0x40000000, 0, 0, 0);

                if (vendor == CPUVendor.Intel)
                {
                    for (uint level = 0; level < 5; ++level)
                    {
                        access.CPUIDValues[new CPUIDKey(0x1F, level)] = new CPUIDRegisters(
                            level + 1,
                            1,
                            (level + 1) << 8,
                            0x1F);
                    }

                    access.CPUIDValues[new CPUIDKey(0x1F, 5)] = default;
                }
                else if (vendor == CPUVendor.Amd)
                {
                    access.CPUIDValues[new CPUIDKey(0x8000001E, 0)] = new CPUIDRegisters(0x0F, 0x00000103, 2, 0);
                    access.CPUIDValues[new CPUIDKey(0x80000008, 0)] = new CPUIDRegisters(0, 0, 0x00004003, 0);
                }

                uint cacheLeaf = vendor == CPUVendor.Amd ? 0x8000001Du : 4u;

                for (uint cache = 0; cache < 4; ++cache)
                {
                    access.CPUIDValues[new CPUIDKey(cacheLeaf, cache)] = new CPUIDRegisters(
                        (cache + 1) | ((cache + 1) << 5) | (1u << 14),
                        63u | (3u << 22),
                        63,
                        0);
                }

                access.CPUIDValues[new CPUIDKey(cacheLeaf, 4)] = default;
                access.MsrValues[0x17]             = 3UL << 50;

                var identities = CPUDetector.Detect(access, s_targets, null);

                Assert.IsTrue(identities.Count > 0);

                foreach (var identity in identities)
                {
                    Assert.AreEqual(vendor, identity.Vendor);

                    Assert.IsFalse(string.IsNullOrWhiteSpace(identity.VendorID));

                    Assert.IsNotNull(identity.Brand);

                    Assert.AreEqual(signature, identity.Signature);

                    Assert.IsTrue(identity.Family >= 0);
                    Assert.IsTrue(identity.Model >= 0);
                    Assert.IsTrue(identity.Stepping >= 0);
                    Assert.IsTrue(identity.LogicalProcessorCount > 0);

                    Assert.IsNotNull(identity.Caches);
                    Assert.IsNotNull(identity.LogicalProcessors);

                    foreach (var cache in identity.Caches)
                    {
                        _ = cache.Level;
                        _ = cache.Type;
                        _ = cache.SizeBytes;
                        _ = cache.LineSize;
                        _ = cache.Ways;
                        _ = cache.Sets;
                        _ = cache.SharedLogicalProcessorCount;
                        _ = cache.RawCoreType;
                        _ = cache.CoreType;
                    }
                }
            }
        }

        /// <summary>
        /// Verifies brand text assembly and independent thermal-feature decoding.
        /// </summary>
        [TestMethod]
        public void DetectorDecodesBrandAndThermalCapabilitiesFromTheirOwnLeaves()
        {
            // Arrange
            var access = new TestCPUAccess
            {
                MaximumBasicLeaf    = 6,
                MaximumExtendedLeaf = 0x80000004,
            };

            access.CPUIDValues[new CPUIDKey(6, 0)] = new CPUIDRegisters(
                (1U << 0) | (1U << 1) | (1U << 6) | (1U << 7) | (1U << 19),
                0, (1U << 0) | (1U << 3), 0);

            var brand = Encoding.ASCII.GetBytes("  Test    CPU Model   24 Cores ".PadRight(48, '\0'));

            // Encode sixteen consecutive brand bytes in the four registers of each extended leaf.
            for (uint leaf = 0; leaf < 3; ++leaf)
            {
                var offset = (int)leaf * 16;

                access.CPUIDValues[new CPUIDKey(0x80000002U + leaf, 0)] = new CPUIDRegisters(
                    BitConverter.ToUInt32(brand, offset),
                    BitConverter.ToUInt32(brand, offset + 4),
                    BitConverter.ToUInt32(brand, offset + 8),
                    BitConverter.ToUInt32(brand, offset + 12));
            }

            // Act
            var identities = CPUDetector.Detect(access, s_targets, null);

            // Assert
            var identity = identities.Single();

            const CPUFeature expected = CPUFeature.DigitalThermalSensor | CPUFeature.TurboBoost | CPUFeature.PackageThermalManagement
                                      | CPUFeature.HardwarePStates | CPUFeature.HardwareFeedbackInterface
                                      | CPUFeature.AperfMperf | CPUFeature.EnergyPerformanceBias;

            Assert.AreEqual("Test CPU Model 24 Cores", identity.Brand);
            Assert.AreEqual(expected, identity.CommonFeatures & expected);
            Assert.AreEqual(CPUFeature.None, identity.Features & CPUFeature.Avx);
        }

        /// <summary>
        /// Verifies that AMD package IDs use the reported logical count when the firmware omits an APIC width.
        /// </summary>
        [TestMethod]
        [DataRow(7U, 6)]
        [DataRow(0U, 3)]
        public void DetectorDerivesAMDPackageWidthWhenTheAPICWidthIsNotReported(uint addressCount, int packageID)
        {
            // Arrange
            var access = new TestCPUAccess
            {
                Vendor              = CPUVendor.Amd,
                MaximumExtendedLeaf = 0x8000001E,
            };

            access.CPUIDValues[new CPUIDKey(1, 0)]          = new CPUIDRegisters(0x00800F12, 16U << 16, 0, 0);
            access.CPUIDValues[new CPUIDKey(0x80000008, 0)] = new CPUIDRegisters(0, 0, addressCount, 0);
            access.CPUIDValues[new CPUIDKey(0x8000001E, 0)] = new CPUIDRegisters(0x37, (1U << 8) | 2U, 5, 0);

            // Act
            var identities = CPUDetector.Detect(access, new[] { s_targets[0] }, null);

            // Assert
            var identity  = identities.Single();
            var processor = identity.LogicalProcessors.Single();

            Assert.AreEqual(packageID, identity.PackageID);
            Assert.AreEqual(2, processor.CoreID);
            Assert.AreEqual(1, processor.ThreadID);
            Assert.AreEqual(5, processor.NodeID);
        }

        /// <summary>
        /// Verifies load aggregation and Linux sysfs projection through deterministic platform boundaries.
        /// </summary>
        [TestMethod]
        public void MonitorAggregatesPerformanceCountersAndLinuxSysfsValues()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp.CPU.Monitor.Tests", Guid.NewGuid().ToString("N"));

            // Act and assert
            try
            {
                var hwmon   = Path.Combine(root, "class", "hwmon", "hwmon0");
                var cpufreq = Path.Combine(root, "devices", "system", "cpu", "cpu0", "cpufreq");

                Directory.CreateDirectory(hwmon);
                Directory.CreateDirectory(cpufreq);
                File.WriteAllText(Path.Combine(hwmon, "name"), "coretemp");
                File.WriteAllText(Path.Combine(hwmon, "temp1_label"), "Package id 0");
                File.WriteAllText(Path.Combine(hwmon, "temp1_input"), "51000");
                File.WriteAllText(Path.Combine(hwmon, "temp2_label"), "Core 0");
                File.WriteAllText(Path.Combine(hwmon, "temp2_input"), "47500");
                File.WriteAllText(Path.Combine(hwmon, "power1_input"), "65000000");
                File.WriteAllText(Path.Combine(hwmon, "energy1_input"), "12500000");
                File.WriteAllText(Path.Combine(cpufreq, "scaling_cur_freq"), "4200000");

                var access = new TestCPUAccess
                {
                    Vendor               = CPUVendor.Intel,
                    TjMaxCelsius         = 100,
                    CoreThermalStatus    = EncodeIntelThermalStatus(25),
                    PackageThermalStatus = EncodeIntelThermalStatus(20),
                };

                var identity = CPUDetector.Detect(access, s_targets, null).First();
                var options = new CPUHardwareProviderOptions
                {
                    LinuxSysfsRoot = root,
                };

                var monitor = new CPUMonitor(identity, access, options, new TestCPUPerformanceReader());

                Assert.IsTrue(monitor.Refresh());
                Assert.IsTrue(monitor.Refresh());

                var fallbackMonitor = new CPUMonitor(identity, access, options, new TestCPUPerformanceReader());

                Assert.IsTrue(fallbackMonitor.RefreshLinuxSysfsSensors());

                var energyOptions = new CPUHardwareProviderOptions
                {
                    LinuxSysfsRoot            = root,
                    IncludeTemperatureSensors = false,
                    IncludeClockSensors       = false,
                    IncludePowerSensors       = false,
                };

                var energyMonitor = new CPUMonitor(identity, access, energyOptions, new TestCPUPerformanceReader());

                // Act
                var suppliedEnergy = energyMonitor.RefreshLinuxSysfsSensors();
                var repeatedSample = energyMonitor.RefreshLinuxSysfsSensors();

                // Assert
                Assert.IsTrue(suppliedEnergy);
                Assert.IsFalse(repeatedSample);

                var failedMonitor = new CPUMonitor(identity, access, options, new TestCPUPerformanceReader { IsAvailable = false });

                Assert.IsFalse(failedMonitor.RefreshLoadSensors());

                Assert.ThrowsExactly<ArgumentNullException>(() => new CPUMonitor(identity, access, options, null));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that the driver-backed CPU adapter forwards every operation through its managed boundary.
        /// </summary>
        [TestMethod]
        public void DriverCPUAccessForwardsCompleteAccessContract()
        {
            // Arrange
            var backend = new ZeroNativeHardwareBackend();
            var device = new DriverDevice(backend);
            var access = new DriverCPUAccess(device);
            var target = new CPULogicalProcessorTarget(0, 0);

            // Act and assert
            Assert.IsTrue(access.TryExecuteCPUID(target, 0, 0, out _, out _));
            Assert.IsTrue(access.TryReadMSR(target, 0, out _, out _));
            Assert.IsTrue(access.TryWriteMSR(target, 0, 0, out _));
            Assert.IsTrue(access.TryMeasureClock(target, CPUClockMeasurementKind.TimestampCounter, 1000, out _, out _));
            Assert.IsTrue(access.TryReadAmdSMN(0, 0, out _, out _));
            Assert.IsTrue(access.TryWriteAmdSMN(0, 0, 0, out _));
            Assert.IsTrue(access.TryReadAmdPciConfig(0, 0, 0, 0, sizeof(uint), out _, out _));
            Assert.IsTrue(access.TryExecuteAmdSMUCommand(default, out _, out _));

            _ = access.TryGetAmdPMTConfiguration(0, out _, out _);

            var packet = default(CPUAmdPmtReadPacket);

            _ = access.TryReadAmdPMT(ref packet, out _, out _);

            _ = new CPUHardwareProvider(device);
            _ = new CPUHardwareProvider(device, new CPUHardwareProviderOptions());
            _ = new CPUHardwareProvider((ICPUAccess)access);

            Assert.ThrowsExactly<ArgumentNullException>(() => new CPUHardwareProvider((ICPUAccess)null));
            Assert.ThrowsExactly<ArgumentNullException>(() => new CPUHardwareProvider(access, null));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CPUHardwareProvider(
                access,
                new CPUHardwareProviderOptions { ClockMeasurementDurationMicroseconds = 999 }));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CPUHardwareProvider(
                access,
                new CPUHardwareProviderOptions { ClockMeasurementDurationMicroseconds = 100001 }));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CPUHardwareProvider(
                access,
                new CPUHardwareProviderOptions { MaximumAmdCCDSensors = -1 }));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CPUHardwareProvider(
                access,
                new CPUHardwareProviderOptions { MaximumAmdCCDSensors = 33 }));

            var failingAccess = new TestCPUAccess { FailCPUID = true };
            var provider      = new CPUHardwareProvider(
                failingAccess, new CPUHardwareProviderOptions { LinuxSysfsRoot = null }, s_targets, new TestCPUPerformanceReader());

            Assert.AreEqual(0, provider.DiscoverCPUHardware().Count);
            Assert.AreEqual(0, provider.DiscoverHardware().Count   );
            Assert.AreEqual(0, provider.Hardware.Count             );

            Assert.ThrowsExactly<ArgumentNullException>(() => new DriverCPUAccess(null));

            device.Dispose();
        }

        /// <summary>
        /// Verifies CPU detector guard and arithmetic paths that are independent from host topology.
        /// </summary>
        [TestMethod]
        public void DetectorHelpersHandleEmptyAdjustedAndOverflowInputs()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => CPUDetector.Detect(null));

            Assert.AreEqual(0, CPUDetector.ParseLinuxCpuList(null).Count);

            var legacyAccess = new TestCPUAccess
            {
                Vendor           = CPUVendor.Intel,
                MaximumBasicLeaf = 4,
            };

            legacyAccess.CPUIDValues[new CPUIDKey(1, 0)] = new CPUIDRegisters(0x000906E0, 0x00040000, 0, 0);
            legacyAccess.CPUIDValues[new CPUIDKey(4, 0)] = new CPUIDRegisters(3u << 26, 0, 0, 0);
            legacyAccess.CPUIDValues[new CPUIDKey(4, 1)] = default;

            Assert.IsTrue(CPUDetector.Detect(legacyAccess, s_targets, null).Count > 0);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates simulated AMD Family 10h hardware with clock and ratio sensors enabled.
        /// </summary>
        /// <param name="access">The simulated processor access.</param>
        /// <param name="useDriverEffectiveClock">Selects the non-halted cycle measurement.</param>
        /// <param name="coreCount">The number of simulated physical cores.</param>
        /// <returns>The hardware monitor for the simulated processor.</returns>
        private static CPUHardware CreateAmdClockHardware(TestCPUAccess access, bool useDriverEffectiveClock = false, int coreCount = 1)
        {
            var options = new CPUHardwareProviderOptions
            {
                IncludeLoadSensors         = false,
                IncludeDetailedLoadSensors = false,
                IncludeClockSensors        = true,
                IncludeRatioSensors        = true,
                IncludeVoltageSensors      = false,
                IncludePowerSensors        = false,
                IncludeEnergySensors       = false,
                IncludeResidencySensors    = false,
                IncludeStatusSensors       = false,
                IncludeAmdPmtSensors       = false,
                IncludeTemperatureSensors  = false,
                LinuxSysfsRoot             = null,
                SensorLifecycleOptions     = new SensorLifecycleOptions { MissingValueRemovalThreshold = 1 },
            };

            access.Vendor = CPUVendor.Amd;

            var processors = Enumerable.Range(0, coreCount)
                .Select(index => new CPULogicalProcessor(new CPULogicalProcessorTarget(0, (ushort)index),
                    index, (uint)index, 0, 0, 0, 0, 0, index, 0, 0, CPUFeature.None))
                .ToArray();

            var identity = new CPUIdentity(CPUVendor.Amd, "AuthenticAMD", "CPU", access.AmdSignature,
                0x10, (int)((access.AmdSignature >> 4) & 0xF), (int)(access.AmdSignature & 0xF), 0, -1, 0,
                null, CPUFeature.None, CPUFeature.None, null, Array.Empty<CPUCacheInfo>(), processors, 1, 0);

            var monitor = new CPUMonitor(identity, access, options, new TestCPUPerformanceReader(), useDriverEffectiveClock);
            var hardware = new CPUHardware(identity, monitor);

            hardware.Refresh();
            return hardware;
        }

        /// <summary>
        /// Creates AMD hardware with package and optional CCD temperature sensors enabled.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="maximumAmdCcdSensors">The maximum number of CCD temperature sensors.</param>
        /// <param name="amdHostBridgeIndex">The index used for Zen SMN requests.</param>
        /// <returns>A new AMD temperature hardware instance.</returns>
        private static CPUHardware CreateAmdTemperatureHardware(
            TestCPUAccess access,
            int maximumAmdCcdSensors = 0,
            uint amdHostBridgeIndex = 0)
        {
            return CreateHardware(
                access,
                CPUVendor.Amd,
                new CPUHardwareProviderOptions
                {
                    IncludeLoadSensors         = false,
                    IncludeDetailedLoadSensors = false,
                    IncludeClockSensors        = false,
                    IncludeRatioSensors        = false,
                    IncludeVoltageSensors      = false,
                    IncludePowerSensors        = false,
                    IncludeEnergySensors       = false,
                    IncludeResidencySensors    = false,
                    IncludeStatusSensors       = false,
                    IncludeAmdPmtSensors       = false,
                    IncludeTemperatureSensors  = true,
                    MaximumAmdCCDSensors       = maximumAmdCcdSensors,
                    AmdHostBridgeIndex         = amdHostBridgeIndex,
                });
        }

        /// <summary>
        /// Verifies that create AMD family 15 power hardware.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <returns>A new AMD family 15 power hardware instance.</returns>
        private static CPUHardware CreateAmdFamily15PowerHardware(TestCPUAccess access)
        {
            return CreateHardware(
                access,
                CPUVendor.Amd,
                new CPUHardwareProviderOptions
                {
                    IncludeLoadSensors         = false,
                    IncludeDetailedLoadSensors = false,
                    IncludeClockSensors        = false,
                    IncludeRatioSensors        = false,
                    IncludeVoltageSensors      = false,
                    IncludePowerSensors        = true,
                    IncludeEnergySensors       = false,
                    IncludeResidencySensors    = false,
                    IncludeStatusSensors       = false,
                    IncludeAmdPmtSensors       = false,
                    IncludeTemperatureSensors  = false,
                    MaximumAmdCCDSensors       = 0,
                });
        }

        /// <summary>
        /// Verifies that create Intel rapl hardware.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <returns>A new Intel rapl hardware instance.</returns>
        private static CPUHardware CreateIntelRaplHardware(TestCPUAccess access)
        {
            return CreateHardware(
                access,
                CPUVendor.Intel,
                new CPUHardwareProviderOptions
                {
                    IncludeLoadSensors         = false,
                    IncludeDetailedLoadSensors = false,
                    IncludeClockSensors        = false,
                    IncludeRatioSensors        = false,
                    IncludeVoltageSensors      = false,
                    IncludePowerSensors        = true,
                    IncludeEnergySensors       = true,
                    IncludeResidencySensors    = false,
                    IncludeStatusSensors       = false,
                    IncludeAmdPmtSensors       = false,
                    IncludeTemperatureSensors  = false,
                    MaximumAmdCCDSensors       = 0,
                });
        }

        /// <summary>
        /// Verifies that create Intel status hardware.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <returns>A new Intel status hardware instance.</returns>
        private static CPUHardware CreateIntelStatusHardware(TestCPUAccess access)
        {
            return CreateHardware(
                access,
                CPUVendor.Intel,
                new CPUHardwareProviderOptions
                {
                    IncludeLoadSensors         = false,
                    IncludeDetailedLoadSensors = false,
                    IncludeClockSensors        = false,
                    IncludeRatioSensors        = false,
                    IncludeVoltageSensors      = false,
                    IncludePowerSensors        = false,
                    IncludeEnergySensors       = false,
                    IncludeResidencySensors    = false,
                    IncludeStatusSensors       = true,
                    IncludeAmdPmtSensors       = false,
                    IncludeTemperatureSensors  = false,
                    MaximumAmdCCDSensors       = 0,
                });
        }

        /// <summary>
        /// Creates CPU hardware that reads PM tables from the supplied fixture.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="includeVoltageSensors">Whether to enable voltage sensors.</param>
        /// <returns>A new AMD PMT hardware instance.</returns>
        private static CPUHardware CreateAmdPmtHardware(TestCPUAccess access, bool includeVoltageSensors = false)
        {
            return CreateHardware(
                access,
                CPUVendor.Amd,
                new CPUHardwareProviderOptions
                {
                    IncludeLoadSensors         = false,
                    IncludeDetailedLoadSensors = false,
                    IncludeClockSensors        = true,
                    IncludeRatioSensors        = false,
                    IncludeVoltageSensors      = includeVoltageSensors,
                    IncludePowerSensors        = true,
                    IncludeEnergySensors       = false,
                    IncludeResidencySensors    = false,
                    IncludeStatusSensors       = false,
                    IncludeAmdPmtSensors       = true,
                    IncludeTemperatureSensors  = true,
                    MaximumAmdCCDSensors       = 0,
                    LinuxSysfsRoot             = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
                });
        }

        /// <summary>
        /// Verifies that create Intel temperature hardware.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <returns>A new Intel temperature hardware instance.</returns>
        private static CPUHardware CreateIntelTemperatureHardware(TestCPUAccess access)
        {
            return CreateHardware(
                access,
                CPUVendor.Intel,
                new CPUHardwareProviderOptions
                {
                    IncludeLoadSensors         = false,
                    IncludeDetailedLoadSensors = false,
                    IncludeClockSensors        = false,
                    IncludeRatioSensors        = false,
                    IncludeVoltageSensors      = false,
                    IncludePowerSensors        = false,
                    IncludeEnergySensors       = false,
                    IncludeResidencySensors    = false,
                    IncludeStatusSensors       = false,
                    IncludeAmdPmtSensors       = false,
                    IncludeTemperatureSensors  = true,
                    MaximumAmdCCDSensors       = 0,
                });
        }

        /// <summary>
        /// Verifies that create hardware.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>A new hardware instance.</returns>
        private static CPUHardware CreateHardware(TestCPUAccess access, CPUVendor vendor, CPUHardwareProviderOptions options)
        {
            access.Vendor = vendor;

            var isolatedOptions = options.Clone();
            isolatedOptions.LinuxSysfsRoot = null;

            var hardware = new CPUHardwareProvider(access, isolatedOptions, s_targets, new TestCPUPerformanceReader())
                .DiscoverCPUHardware().SingleOrDefault();

            Assert.IsNotNull(hardware, "CPU hardware was not discovered through the public provider.");

            return hardware;
        }

        /// <summary>
        /// Verifies that encode AMD thermal control.
        /// </summary>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <returns>The register value containing the AMD temperature bits.</returns>
        private static uint EncodeAmdThermalControl(double temperature)
        {
            return (uint)(temperature * 16777216.0) & 0xFFE00000u;
        }

        /// <summary>
        /// Verifies that encode AMD ccd temperature.
        /// </summary>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <returns>The encoded CCD temperature with the valid bit set.</returns>
        private static uint EncodeAmdCcdTemperature(double temperature)
        {
            return 0x800u | ((uint)((temperature + 49.0) * 8.0) & 0x7FFu);
        }

        /// <summary>
        /// Verifies that encode Intel thermal status.
        /// </summary>
        /// <param name="distanceToTjMax">The distance to tj max used by the operation.</param>
        /// <returns>The encoded distance to TjMax with the valid bit set.</returns>
        private static ulong EncodeIntelThermalStatus(int distanceToTjMax)
        {
            return (1UL << 31) | ((ulong)distanceToTjMax << 16);
        }

        /// <summary>
        /// Asserts sensor.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        /// <param name="tolerance">The tolerance used by the operation.</param>
        private static void AssertSensor(CPUHardware hardware, string name, double expectedValue, double tolerance = 0.13)
        {
            var sensor = hardware.Sensors.SingleOrDefault(item => string.Equals(item.Name, name, StringComparison.Ordinal));

            Assert.IsNotNull(sensor, name);

            Assert.AreEqual(expectedValue, sensor.Value.Value, tolerance, name);
        }

        /// <summary>
        /// Asserts sensor exists.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        private static void AssertSensorExists(CPUHardware hardware, string name)
        {
            Assert.IsTrue(hardware.Sensors.Any(item => string.Equals(item.Name, name, StringComparison.Ordinal)), name);
        }

        /// <summary>
        /// Asserts no sensor.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        private static void AssertNoSensor(CPUHardware hardware, string name)
        {
            Assert.IsFalse(hardware.Sensors.Any(item => string.Equals(item.Name, name, StringComparison.Ordinal)), name);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Identifies a scripted CPUID query.
        /// </summary>
        private readonly record struct CPUIDKey
        {
            #region Constructor

            /// <summary>
            /// Initializes a value that identifies a scripted CPUID query.
            /// </summary>
            /// <param name="leaf">The requested CPUID leaf.</param>
            /// <param name="subleaf">The requested CPUID subleaf.</param>
            public CPUIDKey(uint leaf, uint subleaf)
            {
                Leaf    = leaf;
                Subleaf = subleaf;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the requested CPUID leaf.
            /// </summary>
            public uint Leaf { get; }

            /// <summary>
            /// Gets the requested CPUID subleaf.
            /// </summary>
            public uint Subleaf { get; }

            #endregion
        }

        /// <summary>
        /// Identifies a recorded SMN read.
        /// </summary>
        private readonly record struct SmnRequest
        {
            #region Constructor

            /// <summary>
            /// Initializes a value that identifies a recorded SMN read.
            /// </summary>
            /// <param name="hostBridgeIndex">The host bridge index.</param>
            /// <param name="register">The register address.</param>
            public SmnRequest(uint hostBridgeIndex, uint register)
            {
                HostBridgeIndex = hostBridgeIndex;
                Register        = register;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the host bridge index.
            /// </summary>
            public uint HostBridgeIndex { get; }

            /// <summary>
            /// Gets the register address.
            /// </summary>
            public uint Register { get; }

            #endregion
        }

        /// <summary>
        /// Supplies advancing processor counters or a simulated read failure.
        /// </summary>
        private sealed class TestCPUPerformanceReader : ICPUPerformanceReader
        {
            #region Fields

            /// <summary>
            /// Stores the number of successful counter samples supplied by this reader.
            /// </summary>
            private uint _sampleNumber;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets whether counter reads succeed.
            /// </summary>
            public bool IsAvailable { get; set; } = true;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryRead(int processorCount, out CPUPerformanceSample[] samples)
            {
                if (!IsAvailable)
                {
                    samples = Array.Empty<CPUPerformanceSample>();

                    return false;
                }

                var sampleNumber = ++_sampleNumber;
                var sample       = new CPUPerformanceSample(
                    sampleNumber * 10L, sampleNumber * 20L, sampleNumber * 10L, sampleNumber * 2L, sampleNumber, sampleNumber);

                samples = Enumerable.Repeat(sample, processorCount).ToArray();

                return true;
            }

            #endregion
        }

        /// <summary>
        /// Provides the test CPU access implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class TestCPUAccess : ICPUAccess
        {
            #region Properties

            /// <summary>
            /// Gets or sets the vendor.
            /// </summary>
            public CPUVendor Vendor { get; set; } = CPUVendor.Intel;

            /// <summary>
            /// Gets or sets the AMD signature.
            /// </summary>
            public uint AmdSignature { get; set; } = 0x00A20F10;

            /// <summary>
            /// Gets or sets the thermal control value.
            /// </summary>
            public uint ThermalControlValue { get; set; }

            /// <summary>
            /// Gets or sets the tj max celsius.
            /// </summary>
            public int TjMaxCelsius { get; set; }

            /// <summary>
            /// Gets or sets the core thermal status.
            /// </summary>
            public ulong CoreThermalStatus { get; set; }

            /// <summary>
            /// Gets or sets the package thermal status.
            /// </summary>
            public ulong PackageThermalStatus { get; set; }

            /// <summary>
            /// Gets the AMD smn values.
            /// </summary>
            public Dictionary<uint, uint> AmdSmnValues { get; } = new Dictionary<uint, uint>();

            /// <summary>
            /// Gets the host bridge index and register from each AMD SMN read request.
            /// </summary>
            public List<SmnRequest> AmdSmnRequests { get; } = new();

            /// <summary>
            /// Gets the AMD PCI config values.
            /// </summary>
            public Dictionary<uint, uint> AmdPciConfigValues { get; } = new Dictionary<uint, uint>();

            /// <summary>
            /// Gets the encoded bus, device, function and offset from each AMD PCI configuration read request.
            /// </summary>
            public List<uint> AmdPciConfigRequests { get; } = new();

            /// <summary>
            /// Gets the MSR values.
            /// </summary>
            public Dictionary<uint, ulong> MsrValues { get; } = new Dictionary<uint, ulong>();

            /// <summary>
            /// Supplies one millisecond of timestamp cycles to the clock measurement mock.
            /// </summary>
            public ulong TimestampCyclesPerMillisecond { get; set; }

            /// <summary>
            /// Gets the MSR read counts.
            /// </summary>
            public Dictionary<uint, int> MsrReadCounts { get; } = new Dictionary<uint, int>();

            /// <summary>
            /// Gets the number of received MSR batches.
            /// </summary>
            public int MsrBatchCount { get; private set; }

            /// <summary>
            /// Gets the registers requested by the most recent MSR batch.
            /// </summary>
            public uint[] LastMsrBatch { get; private set; } = Array.Empty<uint>();

            /// <summary>
            /// Gets or sets the maximum basic leaf.
            /// </summary>
            public uint MaximumBasicLeaf { get; set; } = 1;

            /// <summary>
            /// Gets or sets the maximum extended CPUID leaf override.
            /// </summary>
            public uint? MaximumExtendedLeaf { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether CPUID operations fail.
            /// </summary>
            public bool FailCPUID { get; set; }

            /// <summary>
            /// Gets deterministic CPUID values keyed by leaf and subleaf.
            /// </summary>
            public Dictionary<CPUIDKey, CPUIDRegisters> CPUIDValues { get; } = new();

            /// <summary>
            /// Gets or sets the nominal clock M hz.
            /// </summary>
            public uint NominalClockMHz { get; set; }

            /// <summary>
            /// Gets or sets the cache-miss count returned by a synthetic one-millisecond sample.
            /// </summary>
            public ulong? CacheMissesPerSample { get; set; }

            /// <summary>
            /// Gets or sets the one-based PMU attempt that should fail once.
            /// </summary>
            public int CacheMissFailureAttempt { get; set; }

            /// <summary>
            /// Gets the number of cache-miss sampling requests.
            /// </summary>
            public int CacheMissMeasurementAttempts { get; private set; }

            /// <summary>
            /// Gets the pending AMD reference clock measurement packets.
            /// </summary>
            public Queue<CPUClockMeasurementPacket> AmdBusClockSamples { get; } = new();

            /// <summary>
            /// Gets the requested duration of each AMD reference clock measurement.
            /// </summary>
            public List<uint> AmdBusClockDurations { get; } = new();

            /// <summary>
            /// Gets the queued Family 10h cycle intervals; a null packet represents a failed measurement.
            /// </summary>
            public Queue<CPUClockMeasurementPacket?> AmdFamily10ClockSamples { get; } = new();

            /// <summary>
            /// Gets the duration requested for the last Family 10h effective clock measurement.
            /// </summary>
            public uint AmdFamily10ClockDurationMicroseconds { get; private set; }

            /// <summary>
            /// Gets or sets the PMT table version.
            /// </summary>
            public uint PmtTableVersion { get; set; }

            /// <summary>
            /// Gets or sets the PMT table associated with this instance.
            /// </summary>
            public byte[] PmtTable { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryExecuteCPUID(CPULogicalProcessorTarget target, uint leaf, uint subleaf, out CPUIDRegisters registers, out DriverIoctlFailure? failure)
            {
                failure = null;

                if (FailCPUID)
                {
                    registers = default;

                    return false;
                }

                if (CPUIDValues.TryGetValue(new CPUIDKey(leaf, subleaf), out registers))
                {
                    return true;
                }

                switch (leaf)
                {
                    case 0:
                    {
                        registers = Vendor switch
                        {
                            CPUVendor.Amd => new CPUIDRegisters(MaximumBasicLeaf, 0x68747541, 0x444D4163, 0x69746E65),
                            CPUVendor.Intel => new CPUIDRegisters(MaximumBasicLeaf, 0x756E6547, 0x6C65746E, 0x49656E69),
                            _ => new CPUIDRegisters(MaximumBasicLeaf, 0x6B6E6F4E, 0x65746F56, 0x726F646E),
                        };

                        return true;
                    }
                    case 1:
                    {
                        registers = Vendor == CPUVendor.Amd
                            ? new CPUIDRegisters(AmdSignature, 0, 0, 0)
                            : new CPUIDRegisters(0x000906E0, 0, 0, 0);

                        return true;
                    }
                    case 0x80000000:
                    {
                        registers = new CPUIDRegisters(
                            MaximumExtendedLeaf ?? (Vendor == CPUVendor.Amd ? 0x80000008u : 0u),
                            0,
                            0,
                            0);

                        return true;
                    }
                    case 0x80000008:
                    {
                        if (Vendor == CPUVendor.Amd)
                        {
                            registers = new CPUIDRegisters(0, 0, 0, 0);

                            return true;
                        }
                    } break;
                    case 0x16:
                    {
                        if (Vendor == CPUVendor.Intel && NominalClockMHz != 0)
                        {
                            registers = new CPUIDRegisters(NominalClockMHz, NominalClockMHz, 100, 0);

                            return true;
                        }
                    } break;
                }

                registers = default;

                return false;
            }

            /// <inheritdoc/>
            public bool TryReadMSR(CPULogicalProcessorTarget target, uint register, out ulong value, out DriverIoctlFailure? failure)
            {
                failure = null;

                MsrReadCounts[register] =
                    MsrReadCounts.TryGetValue(register, out var count)
                        ? count + 1
                        : 1;

                if (register == 0x000001A2 && TjMaxCelsius != 0)
                {
                    value = (ulong)TjMaxCelsius << 16;

                    return true;
                }

                if (register == 0x0000019C && CoreThermalStatus != 0)
                {
                    value = CoreThermalStatus;

                    return true;
                }

                if (register == 0x000001B1 && PackageThermalStatus != 0)
                {
                    value = PackageThermalStatus;

                    return true;
                }

                if (MsrValues.TryGetValue(register, out value))
                {
                    return true;
                }

                value = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryReadMSRs(CPULogicalProcessorTarget target, ReadOnlySpan<uint> registers, Span<CPUMsrReadResult> results, out DriverIoctlFailure? failure)
            {
                ++MsrBatchCount;

                LastMsrBatch = registers.ToArray();

                failure = null;

                // Resolve each requested register against the same test values as the individual read path.
                for (int index = 0; index < registers.Length; ++index)
                {
                    var register = registers[index];

                    var succeeded = TryReadMSR(target, register, out var value, out _);
                    results[index] = new CPUMsrReadResult(register, succeeded ? 0 : 1, value);
                }

                return true;
            }

            /// <inheritdoc/>
            public bool TryWriteMSR(CPULogicalProcessorTarget target, uint register, ulong value, out DriverIoctlFailure? failure)
            {
                failure = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryMeasureClock(CPULogicalProcessorTarget target, CPUClockMeasurementKind kind, uint durationMicroseconds, out CPUClockMeasurementPacket measurement, out DriverIoctlFailure? failure)
            {
                measurement = default;
                failure     = null;

                if (kind == CPUClockMeasurementKind.TimestampCounter && TimestampCyclesPerMillisecond != 0)
                {
                    measurement = new CPUClockMeasurementPacket
                    {
                        TimestampEnd       = TimestampCyclesPerMillisecond,
                        ElapsedNanoseconds = 1_000_000,
                    };

                    return true;
                }

                if (kind == CPUClockMeasurementKind.AmdLegacyBusCalibration)
                {
                    AmdBusClockDurations.Add(durationMicroseconds);

                    if (AmdBusClockSamples.Count == 0)
                    {
                        return false;
                    }

                    measurement = AmdBusClockSamples.Dequeue();

                    return true;
                }

                if (kind == CPUClockMeasurementKind.AmdFamily10EffectiveClock)
                {
                    AmdFamily10ClockDurationMicroseconds = durationMicroseconds;
                    if (AmdFamily10ClockSamples.Count == 0
                     || AmdFamily10ClockSamples.Dequeue() is not CPUClockMeasurementPacket packet)
                    {
                        return false;
                    }

                    measurement = packet;
                    return true;
                }

                if (kind == CPUClockMeasurementKind.IntelLastLevelCacheMisses)
                {
                    ++CacheMissMeasurementAttempts;

                    if (CacheMissMeasurementAttempts == CacheMissFailureAttempt)
                    {
                        return false;
                    }

                    if (CacheMissesPerSample.HasValue)
                    {
                        measurement = new CPUClockMeasurementPacket
                        {
                            CounterEnd = CacheMissesPerSample.Value,
                            ElapsedNanoseconds = 1000000,
                        };

                        return true;
                    }
                }

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetAmdPMTConfiguration(uint hostBridgeIndex, out CPUAmdPmtConfigurationPacket packet, out DriverIoctlFailure? failure)
            {
                failure = null;

                if (PmtTable != null)
                {
                    packet = CPUAmdPmtConfigurationPacket.Create(hostBridgeIndex);

                    return true;
                }

                packet = default;

                return false;
            }

            /// <inheritdoc/>
            public bool TryReadAmdPMT(ref CPUAmdPmtReadPacket packet, out byte[] table, out DriverIoctlFailure? failure)
            {
                failure = null;

                if (PmtTable != null)
                {
                    packet.TableVersion = PmtTableVersion;
                    packet.TableLength  = (uint)PmtTable.Length;
                    table               = PmtTable;

                    return true;
                }

                table = Array.Empty<byte>();

                return false;
            }

            /// <inheritdoc/>
            public bool TryReadAmdSMN(uint hostBridgeIndex, uint register, out uint value, out DriverIoctlFailure? failure)
            {
                failure = null;

                AmdSmnRequests.Add(new SmnRequest(hostBridgeIndex, register));

                if (AmdSmnValues.TryGetValue(register, out value))
                {
                    return true;
                }

                if (register == 0x00059800)
                {
                    value = ThermalControlValue;

                    return true;
                }

                value = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryReadAmdPciConfig(byte bus, byte device, byte function, ushort offset, byte width, out uint value, out DriverIoctlFailure? failure)
            {
                failure = null;

                var key = GetAmdPciConfigKey(bus, device, function, offset);
                AmdPciConfigRequests.Add(key);

                if (width == sizeof(uint) && AmdPciConfigValues.TryGetValue(key, out value))
                {
                    return true;
                }

                value = 0;

                return false;
            }

            /// <summary>
            /// Verifies that set AMD PCI config.
            /// </summary>
            /// <param name="bus">The bus used by the operation.</param>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="function">The function used by the operation.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <param name="value">The value to use for set AMD PCI config.</param>
            public void SetAmdPciConfig(byte bus, byte device, byte function, ushort offset, uint value)
            {
                AmdPciConfigValues[GetAmdPciConfigKey(bus, device, function, offset)] = value;
            }

            /// <inheritdoc/>
            public bool TryWriteAmdSMN(uint hostBridgeIndex, uint register, uint value, out DriverIoctlFailure? failure)
            {
                failure = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryExecuteAmdSMUCommand(CPUAmdSmuPacket packet, out CPUAmdSmuPacket result, out DriverIoctlFailure? failure)
            {
                result  = packet;
                failure = null;

                return true;
            }

            #endregion

            #region Private

            /// <summary>
            /// Verifies that get AMD PCI config key.
            /// </summary>
            /// <param name="bus">The bus used by the operation.</param>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="function">The function used by the operation.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <returns>The requested AMD PCI config key.</returns>
            private static uint GetAmdPciConfigKey(byte bus, byte device, byte function, ushort offset)
            {
                return ((uint)bus << 24) |
                    ((uint)device << 19) |
                    ((uint)function << 16) |
                    offset;
            }

            #endregion
        }

        /// <summary>
        /// Provides a deterministic native backend that returns zero-initialized response packets.
        /// </summary>
        private sealed class ZeroNativeHardwareBackend : NativeHardwareBackend
        {
            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            /// <inheritdoc/>
            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                for (int index = 0; index < outputBufferSize; ++index)
                {
                    Marshal.WriteByte(outputBuffer, index, 0);
                }

                bytesReturned = outputBufferSize;
                errorCode     = 0;

                return true;
            }

            #endregion
        }

        #endregion
    }
}
