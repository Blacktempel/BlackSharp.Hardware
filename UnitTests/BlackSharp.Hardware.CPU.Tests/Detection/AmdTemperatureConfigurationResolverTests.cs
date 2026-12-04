// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.CPU.Detection;
using BlackSharp.Hardware.CPU.Monitoring;

namespace BlackSharp.Hardware.CPU.Tests.Detection
{
    /// <summary>
    /// Verifies the behavior of AMD temperature configuration resolver.
    /// </summary>
    [TestClass]
    public sealed class AmdTemperatureConfigurationResolverTests
    {
        #region Public

        /// <summary>
        /// Verifies that family seventeen uses the published model group layouts.
        /// </summary>
        [TestMethod]
        public void FamilySeventeenUsesThePublishedModelGroupLayouts()
        {
            // Act and assert
            AssertLayout(0x17, 0x00, 0x154, 8);
            AssertLayout(0x17, 0x30, 0x154, 8);
            AssertLayout(0x17, 0x50, 0x154, 8);
            AssertLayout(0x17, 0xA0, 0x300, 8);
            AssertLayout(0x17, 0xAF, 0x300, 8);
        }

        /// <summary>
        /// Verifies that family nineteen uses the published model group layouts.
        /// </summary>
        [TestMethod]
        public void FamilyNineteenUsesThePublishedModelGroupLayouts()
        {
            // Act and assert
            AssertLayout(0x19, 0x00, 0x154, 8 );
            AssertLayout(0x19, 0x10, 0x300, 12);
            AssertLayout(0x19, 0x1F, 0x300, 12);
            AssertLayout(0x19, 0x20, 0x154, 8 );
            AssertLayout(0x19, 0x40, 0x300, 8 );
            AssertLayout(0x19, 0x60, 0x308, 8 );
            AssertLayout(0x19, 0x70, 0x308, 8 );
            AssertLayout(0x19, 0xA0, 0x300, 8 );
            AssertLayout(0x19, 0xB0, 0x154, 8 );
        }

        /// <summary>
        /// Verifies that family twenty six uses the published model group layouts.
        /// </summary>
        [TestMethod]
        public void FamilyTwentySixUsesThePublishedModelGroupLayouts()
        {
            // Act and assert
            AssertLayout(0x1A, 0x00, 0x1F0, 16);
            AssertLayout(0x1A, 0x10, 0x1F0, 12);
            AssertLayout(0x1A, 0x44, 0x308, 8 );
            AssertLayout(0x1A, 0x70, 0x78 , 2 );
            AssertLayout(0x1A, 0x90, 0x154, 8 );
            AssertLayout(0x1A, 0xC0, 0x154, 8 );
        }

        /// <summary>
        /// Verifies that every published model group uses the expected direct register policy.
        /// </summary>
        [TestMethod]
        public void EveryPublishedModelGroupUsesTheExpectedDirectRegisterPolicy()
        {
            // Act and assert
            for (int group = 0; group < 16; ++group)
            {
                AssertFamilySeventeenModelGroup(group);

                AssertFamilyNineteenModelGroup(group);

                AssertFamilyTwentySixModelGroup(group);
            }
        }

        /// <summary>
        /// Verifies rejection of AMD family 26 models lacking direct CCD registers.
        /// </summary>
        [TestMethod]
        public void TryGetCcdTemperatureLayout_UnsupportedFamily26Models()
        {
            // Act and assert
            foreach (var model in new[] { 0x20, 0x30, 0x80, 0xE0 })
            {
                Assert.IsFalse(AmdTemperatureConfigurationResolver.TryGetCcdTemperatureLayout(0x1A, model, out _));
            }
        }

        /// <summary>
        /// Verifies that PMT ccd count limits direct register reads.
        /// </summary>
        [TestMethod]
        public void PmtCcdCountLimitsDirectRegisterReads()
        {
            // Act and assert
            Assert.IsTrue(AmdTemperatureConfigurationResolver.TryGetCcdTemperatureLayout(0x1A, 0x44, out var layout));
            Assert.IsTrue(AmdPmtDecoder.TryGetLayout(0x620105, out var pmtLayout));

            Assert.AreEqual(8, layout.SensorCount                                                                     );
            Assert.AreEqual(1, AmdTemperatureConfigurationResolver.GetCcdTemperatureSensorCount(layout, pmtLayout, 16));
        }

        /// <summary>
        /// Verifies that configured maximum limits direct register reads.
        /// </summary>
        [TestMethod]
        public void ConfiguredMaximumLimitsDirectRegisterReads()
        {
            // Act and assert
            Assert.IsTrue(AmdTemperatureConfigurationResolver.TryGetCcdTemperatureLayout(0x19, 0x10, out var layout));

            Assert.AreEqual(4, AmdTemperatureConfigurationResolver.GetCcdTemperatureSensorCount(layout, null, 4));
            Assert.AreEqual(0, AmdTemperatureConfigurationResolver.GetCcdTemperatureSensorCount(layout, null, 0));
            Assert.AreEqual(0, AmdTemperatureConfigurationResolver.GetCcdTemperatureSensorCount(null, null, 8)  );
        }

        /// <summary>
        /// Verifies that unknown families do not expose ccd registers.
        /// </summary>
        [TestMethod]
        public void TryGetCcdTemperatureLayout_UnknownFamiliesDoNotExposeCcdRegisters()
        {
            // Act and assert
            Assert.IsFalse(AmdTemperatureConfigurationResolver.TryGetCcdTemperatureLayout(0x16, 0x00, out _));
            Assert.IsFalse(AmdTemperatureConfigurationResolver.TryGetCcdTemperatureLayout(0x1B, 0x00, out _));
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts family seventeen model group.
        /// </summary>
        /// <param name="group">The processor group containing the target processor.</param>
        private static void AssertFamilySeventeenModelGroup(int group)
        {
            AssertLayout(0x17, group << 4, group == 0xA ? 0x300u : 0x154u, 8);
        }

        /// <summary>
        /// Asserts family nineteen model group.
        /// </summary>
        /// <param name="group">The processor group containing the target processor.</param>
        private static void AssertFamilyNineteenModelGroup(int group)
        {
            if (group == 0x1)
            {
                AssertLayout(0x19, group << 4, 0x300, 12);

                return;
            }

            if (group == 0x4 || group == 0xA)
            {
                AssertLayout(0x19, group << 4, 0x300, 8);

                return;
            }

            if (group == 0x6 || group == 0x7)
            {
                AssertLayout(0x19, group << 4, 0x308, 8);

                return;
            }

            AssertLayout(0x19, group << 4, 0x154, 8);
        }

        /// <summary>
        /// Asserts family twenty six model group.
        /// </summary>
        /// <param name="group">The processor group containing the target processor.</param>
        private static void AssertFamilyTwentySixModelGroup(int group)
        {
            if (group == 0x2 || group == 0x3 || group == 0x8 || group == 0xE)
            {
                Assert.IsFalse(AmdTemperatureConfigurationResolver.TryGetCcdTemperatureLayout(0x1A, group << 4, out _));

                return;
            }

            if (group == 0x0)
            {
                AssertLayout(0x1A, group << 4, 0x1F0, 16);

                return;
            }

            if (group == 0x1)
            {
                AssertLayout(0x1A, group << 4, 0x1F0, 12);

                return;
            }

            if (group == 0x4)
            {
                AssertLayout(0x1A, group << 4, 0x308, 8);

                return;
            }

            if (group == 0x7)
            {
                AssertLayout(0x1A, group << 4, 0x78, 2);

                return;
            }

            AssertLayout(0x1A, group << 4, 0x154, 8);
        }

        /// <summary>
        /// Asserts layout.
        /// </summary>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="expectedOffset">The expected offset used by the operation.</param>
        /// <param name="expectedCount">The expected count used by the operation.</param>
        private static void AssertLayout(int family, int model, uint expectedOffset, int expectedCount)
        {
            Assert.IsTrue(AmdTemperatureConfigurationResolver.TryGetCcdTemperatureLayout(family, model, out var layout));

            Assert.AreEqual(expectedOffset, layout.RegisterOffset);
            Assert.AreEqual(expectedCount , layout.SensorCount   );
            Assert.AreEqual(sizeof(uint)  , layout.RegisterStride);
        }

        #endregion
    }
}
