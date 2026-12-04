// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Decoding;
using BlackSharp.Hardware.Memory.Enums;

namespace BlackSharp.Hardware.Memory.Tests.Decoding
{
    /// <summary>
    /// Verifies alternate JEDEC encodings and validation paths in the SPD decoders.
    /// </summary>
    [TestClass]
    public sealed class MemoryDecoderCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies null, short, and declared-length validation for every public decoder.
        /// </summary>
        [TestMethod]
        public void Decode_InvalidBuffers_AreRejected()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => DDR3SPDDecoder.Decode(null));
            Assert.ThrowsExactly<ArgumentException>(() => DDR3SPDDecoder.Decode(new byte[255]));
            Assert.ThrowsExactly<ArgumentNullException>(() => DDR4SPDDecoder.Decode(null));
            Assert.ThrowsExactly<ArgumentException>(() => DDR4SPDDecoder.Decode(new byte[511]));
            Assert.ThrowsExactly<ArgumentNullException>(() => DDR5SPDDecoder.Decode(null));
            Assert.ThrowsExactly<ArgumentException>(() => DDR5SPDDecoder.Decode(new byte[1023]));

            var SPD = new byte[1024];
            SPD[0] = 0x40;

            Assert.ThrowsExactly<ArgumentException>(() => DDR5SPDDecoder.Decode(SPD));
        }

        /// <summary>
        /// Verifies all public DDR5 length encodings and base-section plausibility checks.
        /// </summary>
        [TestMethod]
        public void DDR5LengthAndPlausibility_AllEncodings_AreHandled()
        {
            // Act and assert
            Assert.AreEqual(1024, DDR5SPDDecoder.DecodeSPDLength(null)               );
            Assert.AreEqual(1024, DDR5SPDDecoder.DecodeSPDLength(Array.Empty<byte>()));

            foreach (var item in new Dictionary<byte, int>
            {
                { 0x10, 256 },
                { 0x20, 512 },
                { 0x30, 1024 },
                { 0x40, 2048 },
            })
            {
                Assert.AreEqual(item.Value, DDR5SPDDecoder.DecodeSPDLength(new byte[] { item.Key }));
            }

            Assert.AreEqual(1024, DDR5SPDDecoder.DecodeSPDLength(new byte[2])   );
            Assert.AreEqual(1200, DDR5SPDDecoder.DecodeSPDLength(new byte[1200]));

            Assert.IsFalse(DDR5SPDDecoder.IsBaseSectionPlausible(null));
            Assert.IsFalse(DDR5SPDDecoder.IsBaseSectionPlausible(new byte[511]));

            var SPD = new byte[1024];

            Assert.IsFalse(DDR5SPDDecoder.IsBaseSectionPlausible(SPD));

            SPD[2] = 0x12;

            Assert.IsFalse(DDR5SPDDecoder.IsBaseSectionPlausible(SPD));

            SPD[0]   = 0x30;
            SPD[510] = 1;

            Assert.IsFalse(DDR5SPDDecoder.IsBaseSectionPlausible(SPD));

            var crc = SPDDecoderUtilities.CalculateCRC16(SPD, 0, 510);
            SPD[510] = (byte)crc;
            SPD[511] = (byte)(crc >> 8);

            Assert.IsTrue(DDR5SPDDecoder.IsBaseSectionPlausible(SPD));
        }

        /// <summary>
        /// Verifies the complete module-type lookup tables retained in diagnostic reports.
        /// </summary>
        [TestMethod]
        public void ModuleTypes_AllDefinedAndFallbackValues_AreDecoded()
        {
            // Act and assert
            foreach (var value in new byte[] { 1, 2, 3, 4, 5, 6, 8, 9, 11, 0x7F })
            {
                Assert.IsFalse(string.IsNullOrEmpty(DDR3SPDDecoder.DecodeModuleType(value)));
            }

            foreach (var value in new byte[] { 1, 2, 3, 4, 5, 6, 8, 9, 10, 11, 12, 13, 14, 0x7F })
            {
                Assert.IsFalse(string.IsNullOrEmpty(DDR4SPDDecoder.DecodeModuleType(value)));
            }

            foreach (var value in new byte[] { 1, 2, 3, 4, 5, 6, 7, 11, 0x7F })
            {
                Assert.IsFalse(string.IsNullOrEmpty(DDR5SPDDecoder.DecodeModuleType(value)));
            }
        }

        /// <summary>
        /// Checks for null capacity with an unsupported DDR3 density.
        /// Checks for non-null capacity with the supplied DDR3, DDR4 or DDR5 encodings.
        /// Checks that decoding the supplied DDR3 timing fields yields a minimum cycle time.
        /// </summary>
        [TestMethod]
        public void CapacityHelpers_AllLookupValues_AreHandled()
        {
            // Exercise the DDR4 and DDR5 lookup helpers for encodings 0 through 8.
            foreach (var value in Enumerable.Range(0, 9))
            {
                DDR4SPDDecoder.GetDies(value);
                DDR4SPDDecoder.GetCapacityPerDieGB(value);
                DDR4SPDDecoder.GetRanks(value);

                DDR5SPDDecoder.GetDies(value);
                DDR5SPDDecoder.GetDensityPerDieGB(value);
                DDR5SPDDecoder.GetRanks(value);
                DDR5SPDDecoder.GetRows(value);
            }

            var DDR3 = new byte[DDR3SPDDecoder.SPDLength];
            DDR3[4] = 7;

            // Act and assert
            Assert.IsNull(DDR3SPDDecoder.DecodeCapacityGB(DDR3));

            DDR3[4] = 1;
            DDR3[7] = 1;
            DDR3[8] = 1;

            Assert.IsNotNull(DDR3SPDDecoder.DecodeCapacityGB(DDR3));

            DDR3[1]  = 0x10;
            DDR3[2]  = 0x0B;
            DDR3[9]  = 0x11;
            DDR3[10] = 1;
            DDR3[11] = 8;
            DDR3[12] = 10;
            DDR3[14] = byte.MaxValue;
            DDR3[15] = 0x7F;

            Assert.IsNotNull(DDR3SPDDecoder.Decode(DDR3).SDRAMTimings.MinimumCycleTimeNanoseconds);

            // Arrange
            var DDR4 = new byte[DDR4SPDDecoder.SPDLength];
            DDR4[4]  = 2;
            DDR4[6]  = 0x00;
            DDR4[10] = 0x91;
            DDR4[12] = 0x50;
            DDR4[13] = 0x03;

            // Act and assert
            Assert.IsNotNull(DDR4SPDDecoder.DecodeCapacityGB(DDR4));

            var DDR5 = new byte[DDR5SPDDecoder.SPDLength];
            DDR5[4]   = 2;
            DDR5[8]   = 3;
            DDR5[233] = 4;
            DDR5[234] = 0x40;

            Assert.IsNotNull(DDR5SPDDecoder.DecodeCapacityGB(DDR5));

            DDR5[234] = 0x80;

            Assert.IsNotNull(DDR5SPDDecoder.DecodeCapacityGB(DDR5));
        }

        /// <summary>
        /// Verifies the calculated capacity for x4 and x8 DDR4 devices.
        /// Covers symmetric and asymmetric layouts with monolithic, multi-load or 3DS packages.
        /// </summary>
        /// <param name="densityCode">The primary die density code stored at SPD offset 4.</param>
        /// <param name="primaryPackage">The primary package encoding stored at SPD offset 6.</param>
        /// <param name="secondaryPackage">The secondary package encoding stored at SPD offset 10.</param>
        /// <param name="organization">The device width and rank layout encoding stored at SPD offset 12.</param>
        /// <param name="busWidth">The primary bus width and extension encoding stored at SPD offset 13.</param>
        /// <param name="expected">The expected usable capacity in GiB.</param>
        [TestMethod]
        [DataRow(0x06, 0x00, 0x00, 0x08, 0x0B, 64.0)]
        [DataRow(0x05, 0x00, 0x00, 0x09, 0x03, 16.0)]
        [DataRow(0x04, 0x91, 0x00, 0x08, 0x0B, 16.0)]
        [DataRow(0x03, 0xB2, 0x00, 0x09, 0x03, 16.0)]
        [DataRow(0x06, 0x00, 0x95, 0x50, 0x0B, 80.0)]
        [DataRow(0x03, 0x92, 0xA2, 0x48, 0x03, 20.0)]
        public void DDR4CapacityUsesBusWidthAndLogicalRanks(
            int densityCode, int primaryPackage, int secondaryPackage, int organization, int busWidth, double expected)
        {
            // Arrange
            var spd = new byte[DDR4SPDDecoder.SPDLength];
            spd[ 4] = (byte)densityCode;
            spd[ 6] = (byte)primaryPackage;
            spd[10] = (byte)secondaryPackage;
            spd[12] = (byte)organization;
            spd[13] = (byte)busWidth;

            // Act
            var capacity = DDR4SPDDecoder.DecodeCapacityGB(spd);

            // Assert
            Assert.AreEqual((double?)expected, capacity);
        }

        /// <summary>
        /// Verifies binary units for DDR3 module capacity and the two smallest DDR4 die densities.
        /// </summary>
        [TestMethod]
        public void CapacityHelpers_UseBinaryUnits()
        {
            // Arrange
            var ddr3 = new byte[DDR3SPDDecoder.SPDLength];
            ddr3[4] = 0x04; // 4 Gibit per die.
            ddr3[7] = 0x09; // Two ranks of x8 devices.
            ddr3[8] = 0x03; // 64-bit primary bus width.

            // Act and assert
            Assert.AreEqual((double?)8.0, DDR3SPDDecoder.DecodeCapacityGB(ddr3));
            Assert.AreEqual(0.25, DDR4SPDDecoder.GetCapacityPerDieGB(0));
            Assert.AreEqual(0.5, DDR4SPDDecoder.GetCapacityPerDieGB(1));
        }

        /// <summary>
        /// Verifies portable memory mappings, checksums, identifiers, and malformed ranges.
        /// </summary>
        [TestMethod]
        public void SPDUtilities_AllMappingsAndRanges_AreHandled()
        {
            // Act and assert
            foreach (var value in new byte[] { 0x0B, 0x0C, 0x0E, 0x0F, 0x10, 0x11, 0x12, 0x13, 0xFF })
            {
                Assert.IsFalse(string.IsNullOrEmpty(SPDDecoderUtilities.DecodeSPDMemoryType(value)));

                Assert.IsTrue(Enum.IsDefined(typeof(MemoryType), SPDDecoderUtilities.ToPortableMemoryType(value)));
            }

            Assert.AreEqual(string.Empty               , SPDDecoderUtilities.DecodeManufacturerID(null, 0)                        );
            Assert.AreEqual(string.Empty               , SPDDecoderUtilities.DecodeManufacturerName(new byte[1], 0)               );
            Assert.AreEqual(string.Empty               , SPDDecoderUtilities.DecodeManufacturingDate(new byte[1], 0)              );
            Assert.AreEqual(string.Empty               , SPDDecoderUtilities.DecodeManufacturingDate(new byte[2], 0)              );
            Assert.AreEqual("2012-W34"                 , SPDDecoderUtilities.DecodeManufacturingDate(new byte[] { 0x12, 0x34 }, 0));
            Assert.AreEqual("2170-W11"                 , SPDDecoderUtilities.DecodeManufacturingDate(new byte[] { 0xAA, 0x11 }, 0));
            Assert.AreEqual("JEP106(Bank 2, Code 0x4F)", SPDDecoderUtilities.DecodeManufacturerID(new byte[] { 0x81, 0x4F }, 0)   );
            Assert.AreEqual(0                          , SPDDecoderUtilities.ReadUInt16LittleEndian(null, 0)                      );
            Assert.AreEqual(0                          , SPDDecoderUtilities.CalculateCRC16(new byte[1], 0, 2)                    );
            Assert.AreNotEqual(0, SPDDecoderUtilities.CalculateCRC16(new byte[] { 1, 2, 3 }, 0, 3));
        }

        #endregion
    }
}
