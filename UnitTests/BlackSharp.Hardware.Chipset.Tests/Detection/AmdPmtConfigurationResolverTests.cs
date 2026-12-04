// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Chipset.Detection;

namespace BlackSharp.Hardware.Chipset.Tests.Detection
{
    /// <summary>
    /// Verifies the behavior of AMD PMT configuration resolver.
    /// </summary>
    [TestClass]
    public sealed class AmdPmtConfigurationResolverTests
    {
        #region Public

        /// <summary>
        /// Verifies that every supported family model uses its exact message profile.
        /// </summary>
        [TestMethod]
        public void EverySupportedFamilyModelUsesItsExactMessageProfile()
        {
            // Act and assert
            AssertProfile(new[] { 0x1700, 0x1701, 0x1708 }                                                                                        , 14, 13, 10 , 0, 11, 0, 12 , 0);
            AssertProfile(new[] { 0x1710, 0x1711, 0x1718, 0x1720 }                                                                                , 0 , 12, 61 , 3, 10, 3, 11 , 3);
            AssertProfile(new[] { 0x1730, 0x1731, 0x1770, 0x1771, 0x1900, 0x1901, 0x1908, 0x1909, 0x1920, 0x1921 }                                , 0 , 8 , 5  , 0, 0 , 0, 6  , 0);
            AssertProfile(new[] { 0x1760, 0x1768, 0x1790 }                                                                                        , 0 , 6 , 101, 3, 0 , 0, 102, 0);
            AssertProfile(new[] { 0x17A0, 0x1940, 0x1941, 0x1944, 0x1950, 0x1951, 0x1958, 0x1970, 0x1974, 0x1975, 0x1978, 0x1A20, 0x1A21, 0x1A24 }, 0 , 6 , 101, 0, 0 , 0, 102, 0);
            AssertProfile(new[] { 0x1910, 0x1911, 0x1918, 0x1919, 0x1960, 0x1961, 0x19A0, 0x19A1, 0x1A40, 0x1A41, 0x1A44 }                        , 0 , 5 , 3  , 0, 0 , 0, 4  , 0);
        }

        /// <summary>
        /// Verifies that similar but unlisted models are not guessed.
        /// </summary>
        [TestMethod]
        public void TryGetMessageProfile_SimilarButUnlistedModelsAreNotGuessed()
        {
            // Arrange
            var unsupported = new[]
            {
                0x1702,
                0x1712,
                0x1721,
                0x1732,
                0x1761,
                0x1791,
                0x17A1,
                0x1912,
                0x1922,
                0x1942,
                0x1952,
                0x1962,
                0x1971,
                0x19A2,
                0x1A22,
                0x1A42,
            };

            // Act and assert
            foreach (var familyModel in unsupported)
            {
                Assert.IsFalse(
                    AmdPmtConfigurationResolver.TryGetMessageProfile(familyModel >> 8, familyModel & 0xFF, out _),
                    $"Family/model 0x{familyModel:X4}");
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts the resolved AMD PMT profile.
        /// </summary>
        /// <param name="familyModels">The family models used by the operation.</param>
        /// <param name="enableMessage">The enable message used by the operation.</param>
        /// <param name="versionMessage">The version message used by the operation.</param>
        /// <param name="transferMessage">The transfer message used by the operation.</param>
        /// <param name="transferArgument">The transfer argument used by the operation.</param>
        /// <param name="setMessage">The set message used by the operation.</param>
        /// <param name="setArgument">The set argument used by the operation.</param>
        /// <param name="addressMessage">The address message used by the operation.</param>
        /// <param name="addressArgument">The address argument used by the operation.</param>
        private static void AssertProfile(
            int[] familyModels,
            uint enableMessage,
            uint versionMessage,
            uint transferMessage,
            uint transferArgument,
            uint setMessage,
            uint setArgument,
            uint addressMessage,
            uint addressArgument)
        {
            // Verify every family-model alias resolves to the same expected PMT configuration.
            foreach (var familyModel in familyModels)
            {
                Assert.IsTrue(
                    AmdPmtConfigurationResolver.TryGetMessageProfile(familyModel >> 8, familyModel & 0xFF, out var profile),
                    $"Family/model 0x{familyModel:X4}");

                Assert.AreEqual(enableMessage   , profile.EnableMessage   , $"Family/model 0x{familyModel:X4}");
                Assert.AreEqual(versionMessage  , profile.VersionMessage  , $"Family/model 0x{familyModel:X4}");
                Assert.AreEqual(transferMessage , profile.TransferMessage , $"Family/model 0x{familyModel:X4}");
                Assert.AreEqual(transferArgument, profile.TransferArgument, $"Family/model 0x{familyModel:X4}");
                Assert.AreEqual(setMessage      , profile.SetMessage      , $"Family/model 0x{familyModel:X4}");
                Assert.AreEqual(setArgument     , profile.SetArgument     , $"Family/model 0x{familyModel:X4}");
                Assert.AreEqual(addressMessage  , profile.AddressMessage  , $"Family/model 0x{familyModel:X4}");
                Assert.AreEqual(addressArgument , profile.AddressArgument , $"Family/model 0x{familyModel:X4}");
            }
        }

        #endregion
    }
}
