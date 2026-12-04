// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles;

namespace BlackSharp.Hardware.AuxiliaryControllers.Tests.MSI.Nuc126.Profiles
{
    /// <summary>
    /// Verifies the behavior of nuc 126 board profile registry.
    /// </summary>
    [TestClass]
    public sealed class Nuc126BoardProfileRegistryTests
    {
        #region Public

        /// <summary>
        /// Verifies that direct and shared device identifiers resolve effective product.
        /// </summary>
        [TestMethod]
        public void DirectAndSharedDeviceIdentifiersResolveEffectiveProduct()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var directProfile));
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryGetEffectiveProductID(0x1462, 0x7D75, directProfile, out var directProductID));

            Assert.AreEqual((ushort)0x7D75, directProductID);

            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7E85", out var sharedProfile));
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryGetEffectiveProductID(0x0DB0, 0x0076, sharedProfile, out var sharedProductID));

            Assert.AreEqual((ushort)0x7E85, sharedProductID);

            Assert.IsFalse(Nuc126BoardProfileRegistry.TryGetEffectiveProductID(0x0DB0, 0x0076, directProfile, out _));

            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7B17", out var remappedProfile));
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryGetEffectiveProductID(
                0x1462,
                0x1720,
                remappedProfile,
                out var remappedProductID));

            Assert.AreEqual((ushort)0x7B17, remappedProductID);
        }

        /// <summary>
        /// Verifies that MS7D38 uses its reference profile.
        /// </summary>
        [TestMethod]
        public void TryResolve_Ms7D38UsesItsReferenceProfile()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D38", out var profile));

            Assert.AreEqual("SensorLayout-010", profile.ProfileID);
            CollectionAssert.AreEqual(
                new[] { "+5V", "T_SEN_1", "M.2", "T2" },
                profile.SensorDefinitions.Select(definition => definition.Name).ToArray());
        }

        /// <summary>
        /// Verifies that MS7D75 uses three voltage definitions.
        /// </summary>
        [TestMethod]
        public void TryResolve_Ms7D75UsesThreeVoltageDefinitions()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var profile));

            Assert.AreEqual("SensorLayout-044", profile.ProfileID              );
            Assert.AreEqual(3                 , profile.SensorDefinitions.Count);
            CollectionAssert.AreEqual(
                new[] { "VDD MISC", "CPU +1.8V", "Chipset Core" },
                profile.SensorDefinitions.Select(definition => definition.Name).ToArray());
        }

        /// <summary>
        /// Verifies that registry contains every supported board code.
        /// </summary>
        [TestMethod]
        public void RegistryContainsEverySupportedBoardCode()
        {
            // Act and assert
            Assert.AreEqual(131, Nuc126BoardProfileRegistry.SupportedBoardCodes.Count);
            Assert.AreEqual(
                131,
                Nuc126BoardProfileRegistry.SupportedBoardCodes
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count());
        }

        /// <summary>
        /// Verifies that resolve uses board code with different manufacturer strings.
        /// </summary>
        [TestMethod]
        public void TryResolve_UsesBoardCodeWithDifferentManufacturerStrings()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve(
                "Micro-Star International Co., Ltd.",
                "MAG B650 TOMAHAWK WIFI (MS-7D75)",
                out var first));
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("OEM supplied value", "MS-7D75", out var second));
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve(string.Empty, "MS-7D75", out var third));

            Assert.AreEqual("MS-7D75", first.BoardCode );
            Assert.AreEqual("MS-7D75", second.BoardCode);
            Assert.AreEqual("MS-7D75", third.BoardCode );
        }

        /// <summary>
        /// Verifies that resolve rejects unsupported or missing board code.
        /// </summary>
        [TestMethod]
        public void TryResolve_RejectsUnsupportedOrMissingBoardCode()
        {
            // Act and assert
            Assert.IsFalse(Nuc126BoardProfileRegistry.TryResolve("MSI", "MS-0000", out _));
            Assert.IsFalse(Nuc126BoardProfileRegistry.TryResolve("MSI", string.Empty, out _));
        }

        /// <summary>
        /// Verifies that resolve requires model qualifiers for ambiguous board codes.
        /// </summary>
        [TestMethod]
        public void TryResolve_RequiresModelQualifiersForAmbiguousBoardCodes()
        {
            // Act and assert
            Assert.IsFalse(Nuc126BoardProfileRegistry.TryResolve("MSI", "MS-7D85", out _));

            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "MPG Z790 EDGE TI MAX WIFI (MS-7D85)", out var maxProfile));

            Assert.AreEqual("MS-7D85", maxProfile.BoardCode);

            Assert.IsFalse(Nuc126BoardProfileRegistry.TryResolve("MSI", "MS-7D86", out _));

            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve(
                "MSI",
                "MAG Z790 TOMAHAWK MAX WIFI (MS-7D86)",
                out var secondMaxProfile));

            Assert.AreEqual("MS-7D86", secondMaxProfile.BoardCode);

            Assert.IsFalse(Nuc126BoardProfileRegistry.TryResolve("MSI", "MS-7D89", out _));

            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "PRO Z790-A MAX WIFI (MS-7D89)", out var thirdMaxProfile));

            Assert.AreEqual("MS-7D89", thirdMaxProfile.BoardCode);

            Assert.IsFalse(Nuc126BoardProfileRegistry.TryResolve("MSI", "MS-7E06", out _));

            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "Z790 GAMING PLUS WIFI (MS-7E06)", out var gamingPlusProfile));

            Assert.AreEqual("MS-7E06", gamingPlusProfile.BoardCode);

            Assert.IsFalse(Nuc126BoardProfileRegistry.TryResolve("MSI", "MS-7E07", out _));

            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "B650M PROJECT ZERO MAX (MS-7E07)", out var fourthMaxProfile));

            Assert.AreEqual("MS-7E07", fourthMaxProfile.BoardCode);
        }

        /// <summary>
        /// Verifies that MS7D85 profile publishes godlike voltage and temperature candidates.
        /// </summary>
        [TestMethod]
        public void TryResolve_Ms7D85Profile()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "MEG Z790 GODLIKE MAX (MS-7D85)", out var profile));

            Assert.AreEqual("SensorLayout-013", profile.ProfileID              );
            Assert.AreEqual(26                , profile.SensorDefinitions.Count);
            CollectionAssert.AreEqual(
                Enumerable.Range(0, 9)
                    .Select(index => "T" + index)
                    .Concat(Enumerable.Range(0, 17).Select(index => index == 6 ? "CPU E-Core L2" : "V" + index))
                    .ToArray(),
                profile.SensorDefinitions.Select(definition => definition.Name).ToArray());
        }

        /// <summary>
        /// Verifies that unnamed descriptors use generated protocol names.
        /// </summary>
        [TestMethod]
        public void TryResolve_UnnamedDescriptorsUseGeneratedProtocolNames()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7C73", out var profile));

            CollectionAssert.AreEqual(
                new[] { "V0", "V1", "CPU_IO 2", "T0", "T1", "T2" },
                profile.SensorDefinitions.Select(definition => definition.Name).ToArray());
        }

        /// <summary>
        /// Verifies product-family profile resolution when the board has no exact entry.
        /// </summary>
        [TestMethod]
        public void TryResolve_ProductFamilyFallback()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "MPG X870E TEST BOARD (MS-7E87)", out var x870EProfile));
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "MAG X870 TEST BOARD (MS-7E90)", out var x870Profile));
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "PRO B650 TEST BOARD (MS-7E37)", out var b650Profile));

            Assert.AreEqual("SensorLayout-049", x870EProfile.ProfileID);
            Assert.AreEqual("SensorLayout-051", x870Profile.ProfileID );
            Assert.AreEqual("SensorLayout-045", b650Profile.ProfileID );
        }

        /// <summary>
        /// Verifies that an unknown board code remains unresolved.
        /// </summary>
        [TestMethod]
        public void TryResolve_BoardCodeWithoutExactOrFamilyProfileRemainsUnresolved()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "MS-7E87", out var profile));

            Assert.AreEqual(string.Empty, profile.ProfileID              );
            Assert.AreEqual(0           , profile.SensorDefinitions.Count);
        }

        /// <summary>
        /// Verifies that MS7E49 uses its exact profile before product family fallback.
        /// </summary>
        [TestMethod]
        public void TryResolve_Ms7E49UsesItsExactProfileBeforeProductFamilyFallback()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "X870E TEST BOARD (MS-7E49)", out var profile));

            Assert.AreEqual("SensorLayout-048", profile.ProfileID);
            CollectionAssert.AreEqual(
                new[] { "Chipset Core", "CPU +1.8V", "VDD MISC", "T1", "T2" },
                profile.SensorDefinitions.Select(definition => definition.Name).ToArray());
        }

        #endregion
    }
}
