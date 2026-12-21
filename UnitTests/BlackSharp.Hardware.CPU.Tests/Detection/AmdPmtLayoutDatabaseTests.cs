// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.CPU.Models;
using BlackSharp.Hardware.CPU.Monitoring;

namespace BlackSharp.Hardware.CPU.Tests.Detection
{
    /// <summary>
    /// Verifies AMD PMT table lengths, core counts and sensor-array offsets.
    /// </summary>
    [TestClass]
    public sealed class AmdPmtLayoutDatabaseTests
    {
        #region Public

        /// <summary>
        /// Verifies that core telemetry offsets match exact table versions.
        /// </summary>
        [TestMethod]
        public void CoreTelemetryOffsetsMatchExactTableVersions()
        {
            // Arrange
            var expected = new[]
            {
                new ExpectedLayout(0x621202, 16, 0x4B4, 0x534, 0x574),
                new ExpectedLayout(0x620205, 16, 0x4B4, 0x534, 0x574),
                new ExpectedLayout(0x620105, 8 , 0x4B4, 0x4F4, 0x514),
                new ExpectedLayout(0x5D0008, 12, 0x9D8, 0xA38, 0xA68),
                new ExpectedLayout(0x5C0303, 32, 0x558, 0x658, 0x6D8),
                new ExpectedLayout(0x5C0402, 16, 0x54C, 0x5CC, 0x60C),
                new ExpectedLayout(0x540004, 16, 0x494, 0x514, 0x554),
                new ExpectedLayout(0x540005, 16, 0x4A0, 0x520, 0x560),
                new ExpectedLayout(0x540104, 8 , 0x494, 0x4D4, 0x4F4),
                new ExpectedLayout(0x540105, 8 , 0x0  , 0x0  , 0x0  ),
                new ExpectedLayout(0x4C0006, 8 , 0x800, 0x840, 0x8A0),
                new ExpectedLayout(0x4C0007, 8 , 0x0  , 0x0  , 0x0  ),
                new ExpectedLayout(0x4C0009, 8 , 0x804, 0x844, 0x8A4),
                new ExpectedLayout(0x470004, 96, 0x4D4, 0x7D4, 0x954),
                new ExpectedLayout(0x450005, 8 , 0x36C, 0x3AC, 0x40C),
                new ExpectedLayout(0x400005, 8 , 0x320, 0x360, 0x3C0),
                new ExpectedLayout(0x380005, 64, 0x2B0, 0x4B0, 0x7B0),
                new ExpectedLayout(0x380505, 32, 0x2B0, 0x3B0, 0x530),
                new ExpectedLayout(0x380804, 16, 0x2A4, 0x324, 0x3E4),
                new ExpectedLayout(0x380805, 16, 0x2B0, 0x330, 0x3F0),
                new ExpectedLayout(0x380904, 8 , 0x2A4, 0x2E4, 0x344),
                new ExpectedLayout(0x380905, 8 , 0x2B0, 0x2F0, 0x350),
                new ExpectedLayout(0x370005, 8 , 0x31C, 0x35C, 0x3BC),
                new ExpectedLayout(0x2D0008, 64, 0x2B0, 0x4B0, 0x7B0),
                new ExpectedLayout(0x2D0208, 32, 0x2B0, 0x3B0, 0x530),
                new ExpectedLayout(0x240002, 64, 0x248, 0x448, 0x748),
                new ExpectedLayout(0x240003, 64, 0x24C, 0x44C, 0x74C),
                new ExpectedLayout(0x240502, 32, 0x248, 0x348, 0x4C8),
                new ExpectedLayout(0x240503, 32, 0x24C, 0x34C, 0x4CC),
                new ExpectedLayout(0x240802, 16, 0x248, 0x2C8, 0x388),
                new ExpectedLayout(0x240803, 16, 0x24C, 0x2CC, 0x38C),
                new ExpectedLayout(0x240902, 8 , 0x248, 0x288, 0x2E8),
                new ExpectedLayout(0x240903, 8 , 0x24C, 0x28C, 0x2EC),
                new ExpectedLayout(0x1E0004, 4 , 0x180, 0x1B0, 0x1E0),
                new ExpectedLayout(0x2B0000, 8 , 0xA0 , 0x100, 0x160),
                new ExpectedLayout(0x190001, 8 , 0xA4 , 0x104, 0x144),
            };

            // Act
            var layouts = AmdPmtDecoder.GetSupportedLayouts();

            // Assert
            Assert.AreEqual(expected.Length, layouts.Count);

            // Check the core count and telemetry offsets for each expected table version.
            foreach (var item in expected)
            {
                Assert.IsTrue(AmdPmtDecoder.TryGetLayout(item.Version, out var layout));

                Assert.AreEqual(item.CoreCount            , layout.CoreCount            , $"Version 0x{item.Version:X6}");
                Assert.AreEqual(item.CorePowerOffset      , layout.CorePowerOffset      , $"Version 0x{item.Version:X6}");
                Assert.AreEqual(item.CoreTemperatureOffset, layout.CoreTemperatureOffset, $"Version 0x{item.Version:X6}");
                Assert.AreEqual(item.CoreClockOffset      , layout.CoreClockOffset      , $"Version 0x{item.Version:X6}");
            }
        }

        /// <summary>
        /// Verifies that the selected PMT versions have zero offsets for core telemetry.
        /// </summary>
        [TestMethod]
        public void VersionsWithoutPublishedCoreTelemetryRemainDisabled()
        {
            // Act and assert
            Assert.IsTrue(AmdPmtDecoder.TryGetLayout(0x540105, out var firstLayout));

            Assert.AreEqual(0, firstLayout.CorePowerOffset      );
            Assert.AreEqual(0, firstLayout.CoreTemperatureOffset);
            Assert.AreEqual(0, firstLayout.CoreClockOffset      );

            Assert.IsTrue(AmdPmtDecoder.TryGetLayout(0x4C0007, out var secondLayout));

            Assert.AreEqual(0, secondLayout.CorePowerOffset      );
            Assert.AreEqual(0, secondLayout.CoreTemperatureOffset);
            Assert.AreEqual(0, secondLayout.CoreClockOffset      );
        }

        /// <summary>
        /// Verifies that every supported PMT version has the expected table length in bytes.
        /// </summary>
        [TestMethod]
        public void PublishedTableLengthsMatchTheTransferContract()
        {
            // Arrange
            var expected = new Dictionary<uint, int>
            {
                [0x621202] = 0x994,
                [0x620205] = 0x994,
                [0x620105] = 0x77C,
                [0x5D0008] = 0xD40,
                [0x5C0303] = 0xE00,
                [0x5C0402] = 0x974,
                [0x540004] = 0x8BC,
                [0x540005] = 0x8E0,
                [0x540104] = 0x6BC,
                [0x540105] = 0x6BC,
                [0x4C0006] = 0xB00,
                [0x4C0007] = 0xB00,
                [0x4C0009] = 0xB00,
                [0x470004] = 0x1D00,
                [0x450005] = 0x700,
                [0x400005] = 0x6C0,
                [0x380005] = 0x1AB0,
                [0x380505] = 0x1000,
                [0x380804] = 0x8A4,
                [0x380805] = 0x8F0,
                [0x380904] = 0x5A4,
                [0x380905] = 0x5D0,
                [0x370005] = 0x8C8,
                [0x2D0008] = 0x1AB0,
                [0x2D0208] = 0x1000,
                [0x240002] = 0x1A00,
                [0x240003] = 0x1A00,
                [0x240502] = 0x1000,
                [0x240503] = 0x1000,
                [0x240802] = 0x7E0,
                [0x240803] = 0x7E4,
                [0x240902] = 0x514,
                [0x240903] = 0x518,
                [0x1E0004] = 0x608,
                [0x2B0000] = 0x400,
                [0x190001] = 0x400,
            };

            // Act
            var layouts = AmdPmtDecoder.GetSupportedLayouts();

            // Assert
            Assert.AreEqual(expected.Count, layouts.Count);

            // Check the byte length for each supported table version.
            foreach (var layout in layouts)
            {
                Assert.IsTrue(expected.TryGetValue(layout.Version, out var tableLength), $"Version 0x{layout.Version:X6}");

                Assert.AreEqual(tableLength, layout.TableLength, $"Version 0x{layout.Version:X6}");
            }
        }

        /// <summary>
        /// Verifies that each populated sensor array ends within its declared PMT table length.
        /// </summary>
        [TestMethod]
        public void EveryPublishedArrayFitsInsideItsTable()
        {
            // Act and assert

            // Check each layout's populated arrays against its declared table length.
            foreach (var layout in AmdPmtDecoder.GetSupportedLayouts())
            {
                AssertArrayFits(layout, layout.SocTemperatureOffset , layout.SocTemperatureCount);
                AssertArrayFits(layout, layout.CcdTemperatureOffset , layout.CcdTemperatureCount);
                AssertArrayFits(layout, layout.L3PowerOffset        , layout.L3Count            );
                AssertArrayFits(layout, layout.L3TemperatureOffset  , layout.L3Count            );
                AssertArrayFits(layout, layout.L3ClockOffset        , layout.L3Count            );
                AssertArrayFits(layout, layout.CorePowerOffset      , layout.CoreCount          );
                AssertArrayFits(layout, layout.CoreTemperatureOffset, layout.CoreCount          );
                AssertArrayFits(layout, layout.CoreClockOffset      , layout.CoreCount          );
                AssertArrayFits(layout, layout.CoreVoltageOffset    , layout.CoreCount          );
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Checks positive array offsets and lengths against the layout's table size.
        /// </summary>
        /// <param name="layout">The PMT table metadata used to check the array's final byte position.</param>
        /// <param name="offset">The array's byte offset; zero skips the assertions.</param>
        /// <param name="count">The number of float entries; zero skips the assertions.</param>
        private static void AssertArrayFits(AmdPmtLayoutInfo layout, int offset, int count)
        {
            if (offset == 0 || count == 0)
            {
                return;
            }

            Assert.IsTrue(offset > 0                                          , $"Version 0x{layout.Version:X6}");
            Assert.IsTrue(count > 0                                           , $"Version 0x{layout.Version:X6}");
            Assert.IsTrue(offset + count * sizeof(float) <= layout.TableLength, $"Version 0x{layout.Version:X6}");
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores the expected core count with telemetry offsets for one PMT table version.
        /// </summary>
        sealed class ExpectedLayout
        {
            #region Constructor

            /// <summary>
            /// Stores the expected table version, core count and telemetry offsets.
            /// </summary>
            /// <param name="version">The PMT table version.</param>
            /// <param name="coreCount">The number of core entries in the table.</param>
            /// <param name="corePowerOffset">The core-power array's byte offset.</param>
            /// <param name="coreTemperatureOffset">The core-temperature array's byte offset.</param>
            /// <param name="coreClockOffset">The core-clock array's byte offset.</param>
            public ExpectedLayout(uint version, int coreCount, int corePowerOffset, int coreTemperatureOffset, int coreClockOffset)
            {
                Version               = version;
                CoreCount             = coreCount;
                CorePowerOffset       = corePowerOffset;
                CoreTemperatureOffset = coreTemperatureOffset;
                CoreClockOffset       = coreClockOffset;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the PMT table version.
            /// </summary>
            public uint Version { get; }

            /// <summary>
            /// Gets the expected number of core entries.
            /// </summary>
            public int CoreCount { get; }

            /// <summary>
            /// Gets the expected byte offset of the core-power array.
            /// </summary>
            public int CorePowerOffset { get; }

            /// <summary>
            /// Gets the expected byte offset of the core-temperature array.
            /// </summary>
            public int CoreTemperatureOffset { get; }

            /// <summary>
            /// Gets the expected byte offset of the core-clock array.
            /// </summary>
            public int CoreClockOffset { get; }

            #endregion
        }

        #endregion
    }
}
