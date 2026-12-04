// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Detection;

namespace BlackSharp.Hardware.GPU.Tests.Detection
{
    /// <summary>
    /// Verifies the behavior of GPU device database.
    /// </summary>
    [TestClass]
    public sealed class GPUDeviceDatabaseTests
    {
        #region Public

        /// <summary>
        /// Verifies that database contains modern GPU entries only.
        /// </summary>
        [TestMethod]
        public void DatabaseContainsModernGpuEntriesOnly()
        {
            // Act and assert
            Assert.IsTrue(GPUDeviceDatabase.Entries.Count > 6000);

            // Validate the identity and modern-device constraints of every GPU database entry.
            foreach (var entry in GPUDeviceDatabase.Entries)
            {
                Assert.IsTrue(
                    entry.VendorID == 0x10DE
                 || entry.VendorID == 0x1002
                 || entry.VendorID == 0x1022
                 || entry.VendorID == 0x8086,
                    "Unexpected legacy vendor entry: " + entry.VendorID.ToString("X4"));
            }
        }

        /// <summary>
        /// Verifies that find returns exact modern AMD and Intel entries.
        /// </summary>
        [TestMethod]
        public void Find_ReturnsExactModernAmdAndIntelEntries()
        {
            // Act
            var amdMatch = GPUDeviceDatabase.Find(0x1002, 0x744C);

            // Assert
            Assert.AreEqual(GPUDeviceDatabaseMatchKind.ExactDevice, amdMatch.MatchKind           );
            Assert.AreEqual((uint)49                              , amdMatch.Entry.ProviderFamily);

            var intelMatch = GPUDeviceDatabase.Find(0x8086, 0x9A49);

            Assert.AreEqual(GPUDeviceDatabaseMatchKind.ExactDevice, intelMatch.MatchKind           );
            Assert.AreEqual((uint)61                              , intelMatch.Entry.ProviderFamily);
        }

        /// <summary>
        /// Verifies that find does not return legacy vendor entries.
        /// </summary>
        [TestMethod]
        public void Find_DoesNotReturnLegacyVendorEntries()
        {
            // Act
            var match = GPUDeviceDatabase.Find(0x102B, 0x0525);

            // Assert
            Assert.AreEqual(GPUDeviceDatabaseMatchKind.None, match.MatchKind);

            Assert.IsNull(match.Entry);
        }

        #endregion
    }
}
