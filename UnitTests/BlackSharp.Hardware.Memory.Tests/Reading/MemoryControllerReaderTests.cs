// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Reading;
using BlackSharp.Hardware.Memory.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Memory.Tests.Reading
{
    /// <summary>
    /// Verifies memory-controller register strategies and pure decoders with simulated access.
    /// </summary>
    [TestClass]
    public sealed class MemoryControllerReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies unavailable and unknown processor information produces an empty snapshot.
        /// </summary>
        [TestMethod]
        public void ReadUnavailableOrUnknownProcessorReturnsEmptySnapshot()
        {
            Assert.IsFalse(new MemoryControllerReader(new TestMemoryControllerAccess()).Read().HasAnyData);

            var unknown = new TestMemoryControllerAccess();
            unknown.CpuidValues[new TestMemoryControllerAccess.CpuidKey(0, 0)] = new MemoryCpuidRegisters(1, 1, 2, 3);
            unknown.CpuidValues[new TestMemoryControllerAccess.CpuidKey(1, 0)] = new MemoryCpuidRegisters(0x000906E9, 0, 0, 0);

            Assert.IsFalse(new MemoryControllerReader(unknown).Read().HasAnyData);
        }

        /// <summary>
        /// Verifies Intel timing-PCI, legacy-PCI, Skylake-X MCHBAR and generic MCHBAR strategies.
        /// </summary>
        [TestMethod]
        public void ReadIntelExercisesEveryClockStrategy()
        {
            var timing = CreateIntelAccess(0x00050650);
            timing.PciValues[new TestMemoryControllerAccess.PciRegisterKey(0, 0)]    = 0x2F998086;
            timing.PciValues[new TestMemoryControllerAccess.PciRegisterKey(0, 0x98)] = 0x00000114;

            var timingReader = new MemoryControllerReader(timing);
            var timingResult = timingReader.Read();

            Assert.IsTrue(timingResult.HasAnyData);
            Assert.AreEqual(timingResult.MemoryClockHz, timingReader.Read().MemoryClockHz);
            StringAssert.Contains(timingResult.Source, "Intel PCI");

            var legacyPci = CreateIntelAccess(0x00050650);
            legacyPci.PciValues[new TestMemoryControllerAccess.PciRegisterKey(0, 0)]    = 0x78218086;
            legacyPci.PciValues[new TestMemoryControllerAccess.PciRegisterKey(0, 0xA0)] = 0x00000114;

            var legacyPciResult = new MemoryControllerReader(legacyPci).Read();

            Assert.IsTrue(legacyPciResult.HasAnyData);
            StringAssert.Contains(legacyPciResult.Source, "0x7821");

            var skylakeMchbar = CreateIntelAccess(0x00050650);
            skylakeMchbar.MchbarValues[0x500C] = 1;
            skylakeMchbar.MchbarValues[0x5918] = 0x00000450;
            skylakeMchbar.MchbarValues[0x4088] = 0x80000000;

            var skylakeMchbarResult = new MemoryControllerReader(skylakeMchbar).Read();

            Assert.IsTrue(skylakeMchbarResult.HasAnyData);
            StringAssert.Contains(skylakeMchbarResult.Source, "MCHBAR");

            var generic = CreateIntelAccess(0x000906E9);
            generic.MchbarValues[0x5E04] = 0x60;

            var genericResult = new MemoryControllerReader(generic).Read();

            Assert.IsTrue(genericResult.HasAnyData);
            StringAssert.Contains(genericResult.Source, "0x5E04");
        }

        /// <summary>
        /// Verifies the physical DDR clock and transfer rate derived from the Comet Lake QCLK fields.
        /// </summary>
        /// <param name="signature">The simulated Comet Lake CPUID signature.</param>
        /// <param name="clockStatus">The simulated MCHBAR clock status value.</param>
        /// <param name="ratio">The expected physical DDR clock ratio.</param>
        /// <param name="referenceClockHz">The expected DDR reference frequency in hertz.</param>
        [TestMethod]
        [DataRow(0x000A0655u, 0x23000216u, 11.0, 400_000_000.0 / 3.0)]
        [DataRow(0x000A0660u, 0x23000498u, 12.0, 100_000_000.0)]
        public void ReadCometLakeUsesTheQclkRatioAndReference(
            uint signature,
            uint clockStatus,
            double ratio,
            double referenceClockHz)
        {
            // Arrange
            var access = CreateIntelAccess(signature);
            access.MchbarValues[0x5918] = clockStatus;

            // Act
            var snapshot = new MemoryControllerReader(access).Read();

            // Assert
            Assert.AreEqual(ratio, snapshot.MemoryClockRatio);
            Assert.AreEqual(referenceClockHz, snapshot.MemoryReferenceClockHz);
            Assert.AreEqual(ratio * referenceClockHz      , snapshot.MemoryClockHz);
            Assert.AreEqual(ratio * referenceClockHz * 2.0, snapshot.MemoryEffectiveClockHz);
            Assert.AreEqual(3_000_000_000.0, snapshot.UncoreClockHz);

            Assert.IsNull(snapshot.GearMode);
            Assert.IsNull(snapshot.MemoryControllerClockHz);
            Assert.IsNull(snapshot.MemoryControllerClockRatio);
            Assert.IsNull(snapshot.MemoryControllerReferenceClockHz);

            StringAssert.Contains(snapshot.Source, "MCHBAR 0x5918");
        }

        /// <summary>
        /// Verifies that Comet Lake still reports the uncore clock when an unavailable QCLK leaves the DDR clocks and gear mode unset.
        /// </summary>
        /// <param name="clockStatus">The invalid clock status, or <see langword="null"/> for a failed read.</param>
        [TestMethod]
        [DataRow(null)]
        [DataRow(0u)]
        [DataRow(uint.MaxValue)]
        public void ReadCometLakeDoesNotUseGenericClocksWhenQclkIsUnavailable(uint? clockStatus)
        {
            // Arrange
            var access = CreateIntelAccess(0x000A0655);
            access.MchbarValues[0x5E04] = 0x60;

            if (clockStatus.HasValue)
            {
                access.MchbarValues[0x5918] = clockStatus.Value;
            }

            // Act
            var snapshot = new MemoryControllerReader(access).Read();

            // Assert
            Assert.IsNull(snapshot.MemoryClockHz);
            Assert.IsNull(snapshot.MemoryEffectiveClockHz);
            Assert.IsNull(snapshot.GearMode);

            Assert.AreEqual(3_000_000_000.0, snapshot.UncoreClockHz);
        }

        /// <summary>
        /// Verifies AMD SMN and PMT clocks are combined into one controller snapshot.
        /// </summary>
        [TestMethod]
        public void ReadAMDCombinesSMNAndPMTClockSources()
        {
            var access = CreateAmdAccess();
            var table  = new byte[0x400];

            WriteSingle(table, 0x37C, 1.8f);
            WriteSingle(table, 0x380, 1.6f);
            WriteSingle(table, 0x384, 3.2f);

            access.AmdPmtConfiguration = new MemoryAmdPmtConfiguration
            {
                Bus      = 0,
                Device   = 0,
                Function = 0,
            };

            access.AmdPmtTable = new MemoryAmdPmtTable
            {
                Version = 0x4C0003,
                Data    = table,
            };

            var result = new MemoryControllerReader(access).Read();

            Assert.AreEqual(3_200_000_000.0, result.MemoryClockHz.GetValueOrDefault(), 128);
            Assert.AreEqual(1_600_000_000.0, result.MemoryControllerClockHz.GetValueOrDefault(), 128);
            Assert.AreEqual(1_800_000_000.0, result.InfinityFabricClockHz.GetValueOrDefault(), 128);

            StringAssert.Contains(result.Source, "AMD SMN");
            StringAssert.Contains(result.Source, "AMD PMT");
        }

        /// <summary>
        /// Verifies that the Granite Ridge PM table supplies the fabric, controller and memory clocks.
        /// </summary>
        [TestMethod]
        public void ReadAMDUsesGraniteRidgePmtClockOffsets()
        {
            // Arrange
            var access = CreateAmdAccess();
            var table  = new byte[0x994];

            access.CpuidValues[new TestMemoryControllerAccess.CpuidKey(1, 0)] = new MemoryCpuidRegisters(0x00B40F40, 0, 0, 0);

            WriteSingle(table, 0x11C, 2000.0f);
            WriteSingle(table, 0x12C, 1500.0f);
            WriteSingle(table, 0x13C, 3000.0f);

            // Give the old offsets distinct clock values to detect misplaced reads.
            WriteSingle(table, 0x1C4, 1800.0f);
            WriteSingle(table, 0x1C8, 1600.0f);

            access.AmdPmtConfiguration = new MemoryAmdPmtConfiguration();

            access.AmdPmtTable = new MemoryAmdPmtTable
            {
                Version = 0x620205,
                Data    = table,
            };

            // Act
            var snapshot = new MemoryControllerReader(access).Read();

            // Assert
            Assert.AreEqual(2_000_000_000.0, snapshot.InfinityFabricClockHz  );
            Assert.AreEqual(1_500_000_000.0, snapshot.MemoryControllerClockHz);
            Assert.AreEqual(3_000_000_000.0, snapshot.MemoryClockHz          );
            Assert.AreEqual(6_000_000_000.0, snapshot.MemoryEffectiveClockHz );

            StringAssert.Contains(snapshot.Source, "AMD PMT 0x620205");
        }

        /// <summary>
        /// Verifies all pure register decoders accept supported values and reject invalid boundaries.
        /// </summary>
        [TestMethod]
        public void RegisterDecodersCoverValidAndInvalidEncodings()
        {
            MemoryControllerReader.DecodeFamilyModel(0x00A60F10, out var family, out var model);

            Assert.AreEqual(0x19, family);
            Assert.AreEqual(0x61, model);

            Assert.IsTrue (MemoryControllerReader.TryDecodeAMDMemoryClockRatio(3200, out var ratio));
            Assert.AreEqual(32.0, ratio);
            Assert.IsTrue (MemoryControllerReader.TryDecodeAMDMemoryClockRatio(20, out _));
            Assert.IsTrue (MemoryControllerReader.TryDecodeSpecialAMDMemoryClockRatio(22 | (1u << 21), out _));
            Assert.IsFalse(MemoryControllerReader.TryDecodeSpecialAMDMemoryClockRatio(0, out _));
            Assert.IsFalse(MemoryControllerReader.TryDecodeAMDMemoryClockRatio(uint.MaxValue, out _));

            Assert.IsTrue (MemoryControllerReader.TryDecodeAMDMemoryReferenceClock(0x4D432710, out var reference));
            Assert.AreEqual(100_000_000.0, reference);
            Assert.IsFalse(MemoryControllerReader.TryDecodeAMDMemoryReferenceClock(0, out _));
            Assert.IsFalse(MemoryControllerReader.TryDecodeAMDMemoryReferenceClock(0x4D430001, out _));

            Assert.IsTrue (MemoryControllerReader.IsSkylakeXTimingMemoryClockDevice(0x2F99));
            Assert.IsFalse(MemoryControllerReader.IsSkylakeXTimingMemoryClockDevice(0));
            Assert.AreEqual(0x123u, MemoryControllerReader.PackPciAddress(1, 4, 3));

            Assert.IsTrue (MemoryControllerReader.TryDecodeSkylakeXPciMemoryClock(0x114, out _, out _));
            Assert.IsFalse(MemoryControllerReader.TryDecodeSkylakeXPciMemoryClock(0, out _, out _));
            Assert.IsTrue (MemoryControllerReader.TryDecodeSkylakeXTimingMemoryClock(0x114, 100_000_000, out _, out _));
            Assert.IsFalse(MemoryControllerReader.TryDecodeSkylakeXTimingMemoryClock(0, 100_000_000, out _, out _));
            Assert.IsFalse(MemoryControllerReader.TryDecodeSkylakeXTimingMemoryClock(0x114, 1, out _, out _));

            Assert.AreEqual(4, MemoryControllerReader.DecodeIndexedIntelGearMode(0x8000));
            Assert.AreEqual(2, MemoryControllerReader.DecodeIndexedIntelGearMode(0x80000000));
            Assert.AreEqual(1, MemoryControllerReader.DecodeIndexedIntelGearMode(0));
            Assert.AreEqual(20.0, MemoryControllerReader.DecodeIntelMemoryClockRatio(20, 2, 0x400));
            Assert.IsTrue (MemoryControllerReader.IsPlausibleMemoryClock(400_000_000));
            Assert.IsFalse(MemoryControllerReader.IsPlausibleMemoryClock(1));
            Assert.IsTrue (MemoryControllerReader.IsPlausibleAMDMemoryClockRatio(4));
            Assert.IsFalse(MemoryControllerReader.IsPlausibleAMDMemoryClockRatio(1));
            Assert.AreEqual(2.0, MemoryControllerReader.GetEffectiveMemoryClockHz(1).GetValueOrDefault());
            Assert.IsNull(MemoryControllerReader.GetEffectiveMemoryClockHz(null));
            Assert.AreEqual(20.0, MemoryControllerReader.ScaleAMDPMTClock(10, 200_000_000).GetValueOrDefault());
            Assert.AreEqual(10.0, MemoryControllerReader.ScaleAMDPMTClock(10, null).GetValueOrDefault());

            var data = new byte[4];
            WriteSingle(data, 0, 1.6f);

            Assert.IsTrue (MemoryControllerReader.TryReadAMDPMTClock(data, 0, out var clock));
            Assert.AreEqual(1_600_000_000.0, clock, 128);
            Assert.IsFalse(MemoryControllerReader.TryReadAMDPMTClock(data, 1, out _));
            Assert.IsFalse(MemoryControllerReader.TryReadAMDPMTClock(null, 0, out _));
            Assert.AreEqual("First; Second", MemoryControllerReader.AppendSource("First", "Second"));
            Assert.AreEqual("First", MemoryControllerReader.AppendSource("First", null));
            Assert.AreEqual("Second", MemoryControllerReader.AppendSource(null, "Second"));
        }

        #endregion

        #region Private

        private static TestMemoryControllerAccess CreateAmdAccess()
        {
            var access = new TestMemoryControllerAccess();
            access.CpuidValues[new TestMemoryControllerAccess.CpuidKey(0, 0)] = new MemoryCpuidRegisters(0x16, 0x68747541, 0x444D4163, 0x69746E65);
            access.CpuidValues[new TestMemoryControllerAccess.CpuidKey(1, 0)] = new MemoryCpuidRegisters(0x00A60F10, 0, 0, 0);
            access.AmdSmnValues[0x00050DF0] = 0;
            access.AmdSmnValues[0x00050D6C] = 8;
            access.AmdSmnValues[0x00050200] = 3200;
            access.AmdPciValues[new TestMemoryControllerAccess.AmdPciKey(0, 0, 0)] = 0x4D432710;

            return access;
        }

        private static TestMemoryControllerAccess CreateIntelAccess(uint signature)
        {
            var access = new TestMemoryControllerAccess();
            access.CpuidValues[new TestMemoryControllerAccess.CpuidKey(0, 0)]    = new MemoryCpuidRegisters(0x16, 0x756E6547, 0x6C65746E, 0x49656E69);
            access.CpuidValues[new TestMemoryControllerAccess.CpuidKey(1, 0)]    = new MemoryCpuidRegisters(signature, 0, 0, 0);
            access.CpuidValues[new TestMemoryControllerAccess.CpuidKey(0x16, 0)] = new MemoryCpuidRegisters(4000, 0, 0, 0);
            access.MsrValues[0xCE]        = 40ul << 8;
            access.MsrValues[0x621]       = 30ul << 8;
            access.ClockMeasurement       = new MemoryClockMeasurement(100, 4_000_000_100, 1_000_000_000);

            return access;
        }

        private static void WriteSingle(byte[] destination, int offset, float value)
        {
            var bytes = BitConverter.GetBytes(value);

            Buffer.BlockCopy(bytes, 0, destination, offset, bytes.Length);
        }

        #endregion
    }
}
