// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Chipset.Detection;
using BlackSharp.Hardware.Chipset.Models;

namespace BlackSharp.Hardware.Chipset.Tests.Detection
{
    /// <summary>
    /// Verifies the behavior of AMD PMT clock layout database.
    /// </summary>
    [TestClass]
    public sealed class AmdPmtClockLayoutDatabaseTests
    {
        #region Public

        /// <summary>
        /// Verifies that PMT layouts expose fabric and controller clock offsets.
        /// </summary>
        [TestMethod]
        public void PMTLayoutsExposeFabricAndControllerClockOffsets()
        {
            // Act and assert
            AssertLayout(0x370005, 0x8C0, 0x5E8, 0x5EC, -1   );
            AssertLayout(0x450004, 0xAA4, 0x6A4, 0x6A8, -1   );
            AssertLayout(0x4C0008, 0xAF0, 0x370, 0x374, 0x378);
            AssertLayout(0x4C0009, 0xB00, 0x37C, 0x380, 0x384);
            AssertLayout(0x540105, 0x6B4, 0x1A4, 0x1A8, -1   );
            AssertLayout(0x620105, 0x724, 0x1C4, 0x1C8, -1   );
            AssertLayout(0x620205, 0x994, 0x11C, 0x12C, 0x13C);
            AssertLayout(0x621102, 0x724, 0x1A0, 0x1A4, -1   );
            AssertLayout(0x621202, 0x994, 0x1C4, 0x1C8, -1   );
        }

        /// <summary>
        /// Verifies that PMT layouts use reference offsets for known branch groups.
        /// </summary>
        [TestMethod]
        public void PMTLayoutsUseReferenceOffsetsForKnownBranchGroups()
        {
            // Act and assert
            AssertLayout(0x240003, 0x18AC, 0xC0 , 0xC8 , -1);
            AssertLayout(0x2D0008, 0x1AB0, 0xD0 , 0xD8 , -1);
            AssertLayout(0x540208, 0x8D0 , 0x1A8, 0x1AC, -1);
            AssertLayout(0x5C0002, 0x1E3C, 0x16C, 0x174, -1);
            AssertLayout(0x5C0003, 0x1E48, 0x174, 0x17C, -1);
            AssertLayout(0x5C0402, 0x974 , 0x16C, 0x174, -1);
            AssertLayout(0x5C0403, 0x980 , 0x174, 0x17C, -1);
            AssertLayout(0x730204, 0xB1C , 0x1E8, 0x1F0, -1);
            AssertLayout(0x731004, 0x2D74, 0x1E8, 0x1F0, -1);
        }

        /// <summary>
        /// Verifies that PMT layouts expose memory clock offsets for known live clock tables.
        /// </summary>
        [TestMethod]
        public void PMTLayoutsExposeMemoryClockOffsetsForKnownLiveClockTables()
        {
            // Act and assert
            AssertLayout(0x4C0003, 0xB18, 0x37C, 0x380, 0x384);
            AssertLayout(0x4C0004, 0xB1C, 0x37C, 0x380, 0x384);
            AssertLayout(0x4C0005, 0xAF8, 0x37C, 0x380, 0x384);
            AssertLayout(0x4C0006, 0xAFC, 0x37C, 0x380, 0x384);
            AssertLayout(0x4C0007, 0xB00, 0x380, 0x384, 0x388);
            AssertLayout(0x4C0008, 0xAF0, 0x370, 0x374, 0x378);
            AssertLayout(0x4C0009, 0xB00, 0x37C, 0x380, 0x384);
        }

        /// <summary>
        /// Verifies that PMT layout clock offsets are either missing or inside table.
        /// </summary>
        [TestMethod]
        public void PMTLayoutClockOffsetsAreEitherMissingOrInsideTable()
        {
            // Act and assert
            foreach (var layout in AmdPmtClockLayoutDatabase.GetLayouts())
            {
                AssertClockOffset(layout, layout.InfinityFabricClockOffset  );
                AssertClockOffset(layout, layout.MemoryControllerClockOffset);
                AssertClockOffset(layout, layout.MemoryClockOffset          );
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts the resolved PMT clock layout.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="tableLength">The table length used by the operation.</param>
        /// <param name="infinityFabricClockOffset">The infinity fabric clock offset used by the operation.</param>
        /// <param name="memoryControllerClockOffset">The memory controller clock offset used by the operation.</param>
        /// <param name="memoryClockOffset">The memory clock offset used by the operation.</param>
        private static void AssertLayout(
            uint version,
            int tableLength,
            int infinityFabricClockOffset,
            int memoryControllerClockOffset,
            int memoryClockOffset)
        {
            Assert.IsTrue(AmdPmtClockLayoutDatabase.TryGet(version, out var layout));

            Assert.AreEqual(version                    , layout.Version                    );
            Assert.AreEqual(tableLength                , layout.TableLength                );
            Assert.AreEqual(infinityFabricClockOffset  , layout.InfinityFabricClockOffset  );
            Assert.AreEqual(memoryControllerClockOffset, layout.MemoryControllerClockOffset);
            Assert.AreEqual(memoryClockOffset          , layout.MemoryClockOffset          );
        }

        /// <summary>
        /// Asserts the decoded clock offset.
        /// </summary>
        /// <param name="layout">The layout used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        private static void AssertClockOffset(AmdPmtClockLayoutInfo layout, int offset)
        {
            if (offset < 0)
            {
                Assert.AreEqual(-1, offset);

                return;
            }

            Assert.AreEqual(0, offset % sizeof(float));

            Assert.IsTrue(offset <= layout.TableLength - sizeof(float));
        }

        #endregion
    }
}
