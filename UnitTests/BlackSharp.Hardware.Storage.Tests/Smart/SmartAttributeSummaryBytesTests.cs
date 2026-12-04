// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Tests.Smart
{
    /// <summary>
    /// Verifies byte-accurate SMART counters with synthetic attributes only.
    /// </summary>
    [TestClass]
    public sealed class SmartAttributeSummaryBytesTests
    {
        #region Public

        /// <summary>
        /// Converts NVMe data units to an exact byte count.
        /// </summary>
        [TestMethod]
        public void NvmeDataUnitsAreReportedInBytes()
        {
            // Arrange
            var device = CreateDevice(SmartAttributeProfile.NVMe,
                CreateAttribute(0xE5, 1), CreateAttribute(0xE6, 3));

            // Act
            ulong? reads  = device.HostReads;
            ulong? writes = device.HostWrites;
            ulong? nand   = device.NandWrites;

            // Assert
            Assert.AreEqual(512_000UL, reads);
            Assert.AreEqual(1_536_000UL, writes);
            Assert.IsNull(nand);
        }

        /// <summary>
        /// Keeps sector and MiB counters below one gigabyte.
        /// </summary>
        [TestMethod]
        public void SectorAndMiBUnitsKeepSubGigabyteValues()
        {
            // Arrange
            var samsung = CreateDevice(SmartAttributeProfile.Samsung,
                CreateAttribute(0xF2, 1), CreateAttribute(0xF1, 3));
            var intel = CreateDevice(SmartAttributeProfile.Intel,
                CreateAttribute(0xF2, 1), CreateAttribute(0xE1, 1), CreateAttribute(0xF9, 2));

            // Act
            ulong? samsungReads  = samsung.HostReads;
            ulong? samsungWrites = samsung.HostWrites;
            ulong? intelReads    = intel.HostReads;
            ulong? intelWrites   = intel.HostWrites;
            ulong? intelNand     = intel.NandWrites;

            // Assert
            Assert.AreEqual(512UL, samsungReads);
            Assert.AreEqual(1_536UL, samsungWrites);
            Assert.AreEqual(33_554_432UL, intelReads);
            Assert.AreEqual(33_554_432UL, intelWrites);
            Assert.AreEqual(2_000_000_000UL, intelNand);
        }

        /// <summary>
        /// Uses the decimal byte scale for vendor gigabyte counters.
        /// </summary>
        [TestMethod]
        public void VendorGigabytesAndErasedBytesUseDecimalScale()
        {
            // Arrange
            var wdc = CreateDevice(SmartAttributeProfile.WDC, CreateAttribute(0xF2, 2), CreateAttribute(0xF1, 3));
            var sandForce = CreateDevice(SmartAttributeProfile.SandForce, CreateAttribute(0x64, 4));

            // Act
            ulong? reads  = wdc.HostReads;
            ulong? writes = wdc.HostWrites;
            ulong? erased = sandForce.BytesErased;

            // Assert
            Assert.AreEqual(2_000_000_000UL, reads);
            Assert.AreEqual(3_000_000_000UL, writes);
            Assert.AreEqual(4_000_000_000UL, erased);
        }

        /// <summary>
        /// Applies configured MiB sizes to vendor-specific counters.
        /// </summary>
        [TestMethod]
        public void ConfiguredMiBUnitsUseTheirExactByteScale()
        {
            // Arrange
            var corsair = CreateDevice(SmartAttributeProfile.Corsair, CreateAttribute(0xF2, 1));
            corsair.ProductName = "Voyager GTX";

            var wdc = CreateDevice(SmartAttributeProfile.WDC, CreateAttribute(0xF1, 1));
            wdc.ProductName = "SA530";

            // Act
            ulong? reads  = corsair.HostReads;
            ulong? writes = wdc.HostWrites;

            // Assert
            Assert.AreEqual(1_048_576UL, reads);
            Assert.AreEqual(16_777_216UL, writes);
        }

        /// <summary>
        /// Converts vendor NAND units to their exact byte counts.
        /// </summary>
        [TestMethod]
        public void NandVendorUnitsAreReportedInBytes()
        {
            // Arrange
            var ocz        = CreateDevice(SmartAttributeProfile.OczVector, CreateAttribute(0xF9, 1));
            var micron     = CreateDevice(SmartAttributeProfile.Micron, CreateAttribute(0xF5, 1));
            var micronMu03 = CreateDevice(SmartAttributeProfile.MicronMU03, CreateAttribute(0xF5, 1));

            // Act
            ulong? oczWrites      = ocz.NandWrites;
            ulong? micronWrites   = micron.NandWrites;
            ulong? micronMuWrites = micronMu03.NandWrites;

            // Assert
            Assert.AreEqual(16_384UL, oczWrites);
            Assert.AreEqual(8_192UL, micronWrites);
            Assert.AreEqual(33_554_432UL, micronMuWrites);
        }

        /// <summary>
        /// Leaves counters unavailable when their byte count exceeds UInt64.
        /// </summary>
        [TestMethod]
        public void ValuesThatCannotFitInUInt64ReturnNull()
        {
            // Arrange
            var nvme    = CreateDevice(SmartAttributeProfile.NVMe, CreateAttribute(0xE5, ulong.MaxValue));
            var samsung = CreateDevice(SmartAttributeProfile.Samsung, CreateAttribute(0xF1, ulong.MaxValue));
            var wdc     = CreateDevice(SmartAttributeProfile.WDC, CreateAttribute(0xF2, ulong.MaxValue));

            // Act
            ulong? nvmeReads     = nvme.HostReads;
            ulong? samsungWrites = samsung.HostWrites;
            ulong? wdcReads      = wdc.HostReads;

            // Assert
            Assert.IsNull(nvmeReads);
            Assert.IsNull(samsungWrites);
            Assert.IsNull(wdcReads);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a synthetic device with the requested SMART profile and attributes.
        /// </summary>
        /// <param name="profile">The profile used to interpret the counters.</param>
        /// <param name="attributes">The synthetic SMART attributes.</param>
        /// <returns>The device under test.</returns>
        private static StorageDevice CreateDevice(SmartAttributeProfile profile, params SmartAttributeEntry[] attributes)
        {
            return new StorageDevice
            {
                SmartAttributeProfile = profile,
                SmartAttributes       = new List<SmartAttributeEntry>(attributes)
            };
        }

        /// <summary>
        /// Creates one synthetic SMART attribute.
        /// </summary>
        /// <param name="id">The attribute identifier.</param>
        /// <param name="rawValue">The raw counter value.</param>
        /// <returns>The attribute under test.</returns>
        private static SmartAttributeEntry CreateAttribute(byte id, ulong rawValue)
        {
            return new SmartAttributeEntry { ID = id, RawValue = rawValue };
        }

        #endregion
    }
}
