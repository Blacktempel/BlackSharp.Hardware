// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Tests.Smart
{
    /// <summary>
    /// Verifies the behavior of SMART attribute profile resolver.
    /// </summary>
    [TestClass]
    public sealed class SmartAttributeProfileResolverTests
    {
        #region Fields

        /// <summary>
        /// Indexes the explicit profile cases by name.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, ResolverCase> s_explicitCases =
            ExplicitProfileCases().ToDictionary(testCase => testCase.Name, StringComparer.Ordinal);

        /// <summary>
        /// Indexes the automatic detection cases by name.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, ResolverCase> s_automaticCases =
            AutomaticDetectionCases().ToDictionary(testCase => testCase.Name, StringComparer.Ordinal);

        /// <summary>
        /// Indexes the boundary and precedence cases by name.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, ResolverCase> s_boundaryCases =
            BoundaryAndPrecedenceCases().ToDictionary(testCase => testCase.Name, StringComparer.Ordinal);

        #endregion

        #region Public

        /// <summary>
        /// Verifies that resolve returns unknown for null.
        /// </summary>
        [TestMethod]
        public void Resolve_ReturnsUnknownForNull()
        {
            // Act and assert
            Assert.AreEqual(SmartAttributeProfile.Unknown, SmartAttributeProfileResolver.Resolve(null));
        }

        /// <summary>
        /// Verifies that the resolver preserves each explicit profile.
        /// </summary>
        /// <param name="caseName">The name of the explicit profile case.</param>
        [TestMethod]
        [DynamicData(nameof(GetExplicitProfileCases))]
        public void Resolve_PreservesEveryExplicitProfile(string caseName)
        {
            // Act and assert
            AssertResolvedProfile(s_explicitCases[caseName]);
        }

        /// <summary>
        /// Verifies the profile selected for each automatic detection case.
        /// </summary>
        /// <param name="caseName">The name of the automatic detection case.</param>
        [TestMethod]
        [DynamicData(nameof(GetAutomaticDetectionCases))]
        public void Resolve_CoversEveryAutomaticDetectionVariant(string caseName)
        {
            // Act and assert
            AssertResolvedProfile(s_automaticCases[caseName]);
        }

        /// <summary>
        /// Verifies the selected profile at rule boundaries and when rules overlap.
        /// </summary>
        /// <param name="caseName">The name of the boundary or precedence case.</param>
        [TestMethod]
        [DynamicData(nameof(GetBoundaryAndPrecedenceCases))]
        public void Resolve_HonorsBoundariesAndRulePrecedence(string caseName)
        {
            // Act and assert
            AssertResolvedProfile(s_boundaryCases[caseName]);
        }

        /// <summary>
        /// Verifies that automatic detection matrix contains every non unknown profile.
        /// </summary>
        [TestMethod]
        public void AutomaticDetectionMatrixContainsEveryNonUnknownProfile()
        {
            // Arrange
            var expected = Enum
                .GetValues(typeof(SmartAttributeProfile))
                .Cast<SmartAttributeProfile>()
                .Where(profile => profile != SmartAttributeProfile.Unknown)
                .Select(profile => profile.ToString())
                .OrderBy(profile => profile, StringComparer.Ordinal)
                .ToArray();

            // Act
            var actual = s_automaticCases.Values
                .Select(testCase => testCase.Expected)
                .Distinct()
                .Select(profile => profile.ToString())
                .OrderBy(profile => profile, StringComparer.Ordinal)
                .ToArray();

            // Assert
            CollectionAssert.AreEqual(expected, actual);
        }

        /// <summary>
        /// Lists the names of the explicit profile cases.
        /// </summary>
        /// <returns>One test row per case name.</returns>
        public static IEnumerable<object[]> GetExplicitProfileCases()
        {
            return GetCaseNames(s_explicitCases);
        }

        /// <summary>
        /// Lists the names of the automatic detection cases.
        /// </summary>
        /// <returns>One test row per case name.</returns>
        public static IEnumerable<object[]> GetAutomaticDetectionCases()
        {
            return GetCaseNames(s_automaticCases);
        }

        /// <summary>
        /// Lists the names of the boundary and precedence cases.
        /// </summary>
        /// <returns>One test row per case name.</returns>
        public static IEnumerable<object[]> GetBoundaryAndPrecedenceCases()
        {
            return GetCaseNames(s_boundaryCases);
        }

        #endregion

        #region Private

        /// <summary>
        /// Converts case names to individual MSTest rows.
        /// </summary>
        /// <param name="cases">The cases indexed by name.</param>
        /// <returns>One test row per case name.</returns>
        private static IEnumerable<object[]> GetCaseNames(IReadOnlyDictionary<string, ResolverCase> cases)
        {
            return cases.Keys.Select(name => new object[] { name });
        }

        /// <summary>
        /// Verifies the resolved profile for the supplied case.
        /// </summary>
        /// <param name="testCase">The expected profile and device input.</param>
        private static void AssertResolvedProfile(ResolverCase testCase)
        {
            // Arrange
            var device = testCase.Input.CreateDevice();

            // Act
            var actual = SmartAttributeProfileResolver.Resolve(device);

            // Assert
            Assert.AreEqual(testCase.Expected, actual, testCase.Name);
        }

        /// <summary>
        /// Defines an NVMe device with an explicit override for each known profile.
        /// </summary>
        /// <returns>The explicit profile cases.</returns>
        private static IEnumerable<ResolverCase> ExplicitProfileCases()
        {
            // Yield one override case for every selectable SMART profile except the unknown sentinel.
            foreach (var profile in Enum
                .GetValues(typeof(SmartAttributeProfile))
                .Cast<SmartAttributeProfile>()
                .Where(profile => profile != SmartAttributeProfile.Unknown))
            {
                var input = new ResolverInput(
                    "Samsung SSD",
                    busType: StorageBusType.Nvme,
                    transportKind: StorageTransportKind.Nvme,
                    hasNvmeSmartLog: true,
                    profile: profile);

                yield return new ResolverCase("Explicit_" + profile, profile, input);
            }
        }

        /// <summary>
        /// Defines cases for rule boundaries and precedence between overlapping rules.
        /// </summary>
        /// <returns>The boundary and precedence cases.</returns>
        private static IEnumerable<ResolverCase> BoundaryAndPrecedenceCases()
        {
            return new[]
            {
                new ResolverCase("Empty_device_uses_generic_SMART", SmartAttributeProfile.Smart, new ResolverInput()),
                new ResolverCase(
                    "Unknown_explicit_profile_does_not_short_circuit",
                    SmartAttributeProfile.Samsung,
                    new ResolverInput("Samsung SSD 860 EVO")),
                new ResolverCase("Empty_NVMe_log_is_not_NVMe_evidence", SmartAttributeProfile.Smart, new ResolverInput()),
                new ResolverCase(
                    "Null_SMART_attribute_collection_is_supported",
                    SmartAttributeProfile.Smart,
                    new ResolverInput(hasNullSmartCollection: true)),
                new ResolverCase("Null_SMART_entries_are_ignored", SmartAttributeProfile.Mtron,
                    new ResolverInput(smartIDs: new byte[] { 0xBB }, hasNullSmartEntry: true)),
                new ResolverCase(
                    "Short_SMART_prefix_does_not_match",
                    SmartAttributeProfile.Smart,
                    new ResolverInput(smartIDs: new byte[]
                    {
                        0x0C, 0x09, 0xC2, 0xE5, 0xE8,
                    })),
                new ResolverCase(
                    "SMART_prefix_order_is_significant",
                    SmartAttributeProfile.Smart,
                    new ResolverInput(smartIDs: new byte[]
                    {
                        0x09, 0x0C, 0xC2, 0xE5, 0xE8, 0xE9,
                    })),
                new ResolverCase(
                    "SMART_prefix_may_have_trailing_attributes",
                    SmartAttributeProfile.JMicron60x,
                    new ResolverInput(smartIDs: new byte[]
                    {
                        0x0C, 0x09, 0xC2, 0xE5, 0xE8, 0xE9, 0xFF,
                    })),
                new ResolverCase(
                    "Intel_signature_requires_a_known_tail",
                    SmartAttributeProfile.Smart,
                    new ResolverInput(smartIDs: new byte[]
                    {
                        0x03, 0x04, 0x05, 0x09, 0x0C, 0xC0, 0xE8, 0xEA,
                    })),
                new ResolverCase(
                    "Samsung_name_without_SSD_evidence_is_not_Samsung",
                    SmartAttributeProfile.Smart,
                    new ResolverInput("Samsung HDD")),
                new ResolverCase(
                    "Toshiba_name_without_SSD_evidence_is_not_Toshiba",
                    SmartAttributeProfile.Smart,
                    new ResolverInput("Toshiba HDD")),
                new ResolverCase(
                    "Western_Digital_name_without_SSD_evidence_is_not_WDC",
                    SmartAttributeProfile.Smart,
                    new ResolverInput("Western Digital HDD")),
                new ResolverCase(
                    "Seagate_name_without_SSD_evidence_is_not_Seagate",
                    SmartAttributeProfile.Smart,
                    new ResolverInput("Seagate HDD")),
                new ResolverCase(
                    "Hynix_name_without_SSD_evidence_is_not_SK_hynix",
                    SmartAttributeProfile.Smart,
                    new ResolverInput("Hynix HDD")),
                new ResolverCase(
                    "STT_model_is_excluded_from_Seagate_ST_rule",
                    SmartAttributeProfile.SSD,
                    new ResolverInput("STT SSD")),
                new ResolverCase(
                    "C500_firmware_starting_with_H_is_excluded_from_Micron",
                    SmartAttributeProfile.Smart,
                    new ResolverInput("C500", firmware: "H123")),
                new ResolverCase(
                    "MTFD_with_MU01_bypasses_MU03_but_remains_Micron",
                    SmartAttributeProfile.Micron,
                    new ResolverInput("MTFDABCD", firmware: "MU01")),
                new ResolverCase(
                    "HANYE_Q55_is_excluded_from_Marvell_and_resolved_as_Maxiotek",
                    SmartAttributeProfile.Maxiotek,
                    new ResolverInput(
                        "HANYE-Q55",
                        smartIDs: new byte[]
                        {
                            0x05, 0x09, 0x0C, 0xA4, 0xA5, 0xA6, 0xA7,
                        })),
                new ResolverCase(
                    "Extended_SandForce_signature_is_claimed_by_earlier_JMicron66x_rule",
                    SmartAttributeProfile.JMicron66x,
                    new ResolverInput(smartIDs: new byte[]
                    {
                        0x01, 0x02, 0x03, 0x05, 0x07, 0x08, 0x09, 0x0A,
                        0x0C, 0xA7, 0xA8, 0xA9, 0xAA, 0xAD, 0xAF, 0xB1,
                    })),
                new ResolverCase(
                    "OCZ_VECTOR_text_is_claimed_by_earlier_OCZ_rule",
                    SmartAttributeProfile.Ocz,
                    new ResolverInput("OCZ VECTOR 150")),
                new ResolverCase(
                    "Adata_industrial_precedes_conflicting_SanDisk_text",
                    SmartAttributeProfile.AdataIndustrial,
                    new ResolverInput("ADATA_IM2S", vendorName: "SanDisk")),
                new ResolverCase(
                    "SanDisk_precedes_conflicting_WDC_text",
                    SmartAttributeProfile.SanDiskGb,
                    new ResolverInput("SanDisk Extreme", vendorName: "WDC")),
                new ResolverCase(
                    "WDC_precedes_conflicting_Seagate_text",
                    SmartAttributeProfile.WDC,
                    new ResolverInput("WDS100T2B0A SSD", vendorName: "Seagate")),
                new ResolverCase(
                    "NVMe_evidence_precedes_all_model_rules",
                    SmartAttributeProfile.NVMe,
                    new ResolverInput("Samsung SSD", busType: StorageBusType.Nvme)),
            };
        }

        /// <summary>
        /// Defines the devices used to exercise automatic SMART profile detection.
        /// </summary>
        /// <returns>The automatic detection cases.</returns>
        private static IEnumerable<ResolverCase> AutomaticDetectionCases()
        {
            yield return new ResolverCase("NVMe_nonempty_SMART_log", SmartAttributeProfile.NVMe, new ResolverInput(hasNvmeSmartLog: true));
            yield return new ResolverCase(
                "NVMe_transport",
                SmartAttributeProfile.NVMe,
                new ResolverInput(transportKind: StorageTransportKind.Nvme));
            yield return new ResolverCase("NVMe_bus", SmartAttributeProfile.NVMe, new ResolverInput(busType: StorageBusType.Nvme));

            // Cover every ADATA Industrial model prefix recognized by the resolver.
            foreach (var model in new[]
            {
                "ADATA_IM2S",
                "ADATA_IMSS",
                "ADATA_ISSS",
                "IM2S",
                "IMSS",
                "ISSS",
            })
            {
                yield return ModelCase("AdataIndustrial_model_" + model, SmartAttributeProfile.AdataIndustrial, model);
            }

            yield return new ResolverCase(
                "AdataIndustrial_combined_text",
                SmartAttributeProfile.AdataIndustrial,
                new ResolverInput("Industrial Drive", vendorName: "adata industrial"));

            yield return ModelCase("SanDisk_X600_2280_default", SmartAttributeProfile.SanDiskGb, "SanDisk X600 2280");
            yield return ModelCase(
                "SanDisk_X600_2280_AF_at_index_2",
                SmartAttributeProfile.SanDiskDell,
                "SanDisk X600 2280",
                0x01, 0x02, 0xAF);
            yield return ModelCase(
                "SanDisk_X600_2280_AF_at_index_3",
                SmartAttributeProfile.SanDiskDell,
                "SanDisk X600 2280",
                0x01, 0x02, 0x03, 0xAF);

            // Cover every SanDisk model routed to the GB attribute profile.
            foreach (var model in new[]
            {
                "SanDisk X400",
                "SanDisk X300",
                "SanDisk X110",
                "SanDisk SD5",
            })
            {
                yield return ModelCase("SanDisk_GB_model_" + model, SmartAttributeProfile.SanDiskGb, model);
            }

            yield return ModelCase("SanDisk_Z400", SmartAttributeProfile.SanDiskDell, "SanDisk Z400");
            yield return ModelCase("SanDisk_1006_HP", SmartAttributeProfile.SanDiskHP, "SanDisk 1006");
            yield return ModelCase("SanDisk_1006_8U_HP_Venus", SmartAttributeProfile.SanDiskHPVenus, "SanDisk 1006 8U");

            foreach (var suffix in new[] { "6S", "7S", "8U" })
            {
                yield return ModelCase(
                    "SanDisk_G1001_Helen_Venus_" + suffix,
                    SmartAttributeProfile.SanDiskLenovoHelenVenus,
                    "SanDisk G1001 " + suffix);
            }

            yield return ModelCase("SanDisk_G1001_SD9SB", SmartAttributeProfile.SanDiskGb, "SanDisk G1001 SD9SB");
            yield return ModelCase("SanDisk_G1001_Lenovo", SmartAttributeProfile.SanDiskLenovo, "SanDisk G1001");
            yield return ModelCase("SanDisk_G1012", SmartAttributeProfile.SanDiskDell, "SanDisk G1012");
            yield return ModelCase("SanDisk_Z400s_2_5", SmartAttributeProfile.SanDiskDell, "SanDisk Z400s 2.5");

            // Cover each SanDisk cloud-storage model prefix with its dedicated profile.
            foreach (var model in new[]
            {
                "SDLF1CRR-123",
                "SDLF1DAR-123",
                "SDLF1CRM-123",
                "SDLF1DAM-123",
            })
            {
                yield return ModelCase("SanDisk_Cloud_" + model, SmartAttributeProfile.SanDiskCloud, model);
            }

            // Cover the broader set of SanDisk identities handled by the generic vendor profile.
            foreach (var model in new[]
            {
                "SanDisk SSD P4",
                "SanDisk iSSD P4",
                "SanDisk SDSSDP",
                "SanDisk SDSSDRC",
                "SanDisk SSD U100",
                "SanDisk SSD U110",
                "SanDisk SSD i100",
                "SanDisk SSD i110",
                "SanDisk pSSD",
            })
            {
                yield return ModelCase("SanDisk_generic_" + model, SmartAttributeProfile.SanDisk, model);
            }

            // Yield the combined SanDisk vendor, product and display-name gate cases.
            foreach (var testCase in new[]
            {
                ModelCase("SanDisk_default", SmartAttributeProfile.SanDiskGb, "SanDisk Extreme"),
                ModelCase("SanDisk_SD_Ultra_gate", SmartAttributeProfile.SanDiskGb, "SD Ultra"),
                ModelCase("SanDisk_SDLF1_gate", SmartAttributeProfile.SanDiskGb, "SDLF1 Generic"),
                new ResolverCase(
                    "SanDisk_combined_vendor_gate",
                    SmartAttributeProfile.SanDiskGb,
                    new ResolverInput("Generic Drive", vendorName: "SanDisk")),
                new ResolverCase(
                    "SanDisk_combined_display_SDLF1_gate",
                    SmartAttributeProfile.SanDiskGb,
                    new ResolverInput("Generic Drive", "SDLF1 Generic")),
            })
            {
                yield return testCase;
            }

            // Cover every Western Digital model alias mapped to the WDC profile.
            foreach (var model in new[]
            {
                "WDS100T2B0A",
                "WDC SA510",
                "WD SSD",
                "Generic SA530",
                "WD BLUE",
                "WD GREEN",
                "WD RED",
            })
            {
                yield return ModelCase("WDC_model_" + model, SmartAttributeProfile.WDC, model);
            }

            yield return new ResolverCase(
                "WDC_combined_WD_SSD",
                SmartAttributeProfile.WDC,
                new ResolverInput("Generic Drive", vendorName: "WD SSD"));
            yield return new ResolverCase(
                "WDC_Western_Digital_with_SSD_evidence",
                SmartAttributeProfile.WDC,
                new ResolverInput("Generic SSD", vendorName: "Western Digital"));

            yield return SignatureCase(
                "Seagate_IronWolf_signature",
                SmartAttributeProfile.SeagateIronWolf,
                0x01, 0x05, 0x09, 0x0C, 0x64, 0x66, 0x67, 0xAA,
                0xAB, 0xAC, 0xAD, 0xAE, 0xB1, 0xB7, 0xBB);
            yield return SignatureCase(
                "Seagate_signature",
                SmartAttributeProfile.Seagate,
                0x01, 0x09, 0x0C, 0x10, 0x11, 0xA8, 0xAA, 0xAD,
                0xAE, 0xB1, 0xC0, 0xC2, 0xDA, 0xE7, 0xE8, 0xE9,
                0xEB, 0xF1, 0xF2);
            yield return ModelCase("Seagate_BarraCuda_model", SmartAttributeProfile.SeagateBarraCuda, "BarraCuda");
            yield return new ResolverCase(
                "Seagate_BarraCuda_combined",
                SmartAttributeProfile.SeagateBarraCuda,
                new ResolverInput("Generic Drive", vendorName: "BarraCuda"));
            yield return ModelCase("Seagate_IronWolf_model", SmartAttributeProfile.SeagateIronWolf, "IronWolf");
            yield return new ResolverCase(
                "Seagate_IronWolf_combined",
                SmartAttributeProfile.SeagateIronWolf,
                new ResolverInput("Generic Drive", vendorName: "IronWolf"));
            yield return ModelCase("Seagate_model_prefix", SmartAttributeProfile.Seagate, "Seagate SATA SSD");
            yield return ModelCase("Seagate_ST_model_prefix", SmartAttributeProfile.Seagate, "ST1000 SSD");
            yield return ModelCase("Seagate_ZA_model", SmartAttributeProfile.Seagate, "ZA1000 SSD");
            yield return new ResolverCase(
                "Seagate_combined_vendor",
                SmartAttributeProfile.Seagate,
                new ResolverInput("Generic SSD", vendorName: "Seagate"));

            yield return ModelCase("Mtron_model", SmartAttributeProfile.Mtron, "MTRON MSP");
            yield return SignatureCase("Mtron_single_BB_attribute", SmartAttributeProfile.Mtron, 0xBB);

            // Cover every Toshiba-family model alias handled by the same SMART profile.
            foreach (var model in new[]
            {
                "THNSNC",
                "THNSNJ",
                "THNSNK",
                "KSG60",
                "TL100",
                "TR150",
                "TR200",
            })
            {
                yield return ModelCase("Toshiba_model_" + model, SmartAttributeProfile.Toshiba, model);
            }

            yield return new ResolverCase(
                "Toshiba_combined_with_SSD_evidence",
                SmartAttributeProfile.Toshiba,
                new ResolverInput("Generic SSD", vendorName: "Toshiba"));

            yield return SignatureCase(
                "JMicron66x_signature",
                SmartAttributeProfile.JMicron66x,
                0x01, 0x02, 0x03, 0x05, 0x07, 0x08, 0x09, 0x0A,
                0x0C, 0xA7, 0xA8, 0xA9, 0xAA, 0xAD, 0xAF);
            yield return ModelCase("JMicron66x_ADATA_SU700", SmartAttributeProfile.JMicron66x, "ADATA SU700");
            yield return SignatureCase(
                "JMicron61x_signature",
                SmartAttributeProfile.JMicron61x,
                0x01, 0x02, 0x03, 0x05, 0x07, 0x08, 0x09, 0x0A,
                0x0C, 0xA8, 0xAF, 0xC0, 0xC2);
            yield return SignatureCase(
                "JMicron60x_signature",
                SmartAttributeProfile.JMicron60x,
                0x0C, 0x09, 0xC2, 0xE5, 0xE8, 0xE9);
            yield return SignatureCase(
                "Indilinx_signature",
                SmartAttributeProfile.Indilinx,
                0x01, 0x09, 0x0C, 0xB8, 0xC3, 0xC4);

            foreach (var model in new[]
            {
                "INTEL SSDSCKHB",
            })
            {
                yield return ModelCase("Intel_DC_model_" + model, SmartAttributeProfile.IntelDc, model);
            }

            yield return new ResolverCase(
                "Intel_DC_combined_SSD_DC",
                SmartAttributeProfile.IntelDc,
                new ResolverInput("Generic Drive", vendorName: "Intel SSD DC"));
            yield return new ResolverCase(
                "Intel_DC_combined_INTEL_DC",
                SmartAttributeProfile.IntelDc,
                new ResolverInput("Generic Drive", vendorName: "Intel DC"));

            yield return SignatureCase(
                "Intel_signature_C0_E8_E9",
                SmartAttributeProfile.Intel,
                0x03, 0x04, 0x05, 0x09, 0x0C, 0xC0, 0xE8, 0xE9);
            yield return SignatureCase(
                "Intel_signature_C0_E1",
                SmartAttributeProfile.Intel,
                0x03, 0x04, 0x05, 0x09, 0x0C, 0xC0, 0xE1);
            yield return SignatureCase(
                "Intel_signature_AA_AB_AC",
                SmartAttributeProfile.Intel,
                0x03, 0x04, 0x05, 0x09, 0x0C, 0xAA, 0xAB, 0xAC);
            yield return new ResolverCase(
                "Intel_combined_text",
                SmartAttributeProfile.Intel,
                new ResolverInput("Generic Drive", vendorName: "Intel"));
            yield return new ResolverCase(
                "Intel_Solidigm_combined_text",
                SmartAttributeProfile.Intel,
                new ResolverInput("Generic Drive", vendorName: "Solidigm"));
            yield return ModelCase("Intel_model_prefix", SmartAttributeProfile.Intel, "INTEL SSD");

            yield return SignatureCase(
                "Samsung_signature_AA",
                SmartAttributeProfile.Samsung,
                0x05, 0x09, 0x0C, 0xAA, 0xAB, 0xAC, 0xAD, 0xAE,
                0xB2, 0xB4);
            yield return SignatureCase("Samsung_signature_B2", SmartAttributeProfile.Samsung, 0x09, 0x0C, 0xB2, 0xB3, 0xB4);
            yield return SignatureCase(
                "Samsung_signature_B1",
                SmartAttributeProfile.Samsung,
                0x09, 0x0C, 0xB1, 0xB2, 0xB3, 0xB4, 0xB7);
            yield return SignatureCase(
                "Samsung_signature_AF",
                SmartAttributeProfile.Samsung,
                0x09, 0x0C, 0xAF, 0xB0, 0xB1, 0xB2, 0xB3, 0xB4);
            yield return SignatureCase(
                "Samsung_signature_B1_B3",
                SmartAttributeProfile.Samsung,
                0x05, 0x09, 0x0C, 0xB1, 0xB3, 0xB5, 0xB6);
            yield return ModelCase("Samsung_MZ_model", SmartAttributeProfile.Samsung, "MZ-76E500");
            yield return new ResolverCase(
                "Samsung_combined_with_SSD_evidence",
                SmartAttributeProfile.Samsung,
                new ResolverInput("Generic SSD", vendorName: "Samsung"));
            yield return ModelCase("Samsung_case_insensitive_and_trimmed", SmartAttributeProfile.Samsung, " samsung ssd 860 evo\0 ");

            // Cover every Micron MU03 firmware-family model spelling recognized by the resolver.
            foreach (var model in new[]
            {
                "MICRON_M600",
                "MICRON_M550",
                "MICRON_M510",
                "MICRON_M500",
                "MICRON_1300",
                "MICRON_1100",
                "MICRON M600",
                "MICRON M550",
                "MICRON M510",
                "MICRON M500",
                "MICRON 1300",
                "MICRON 1100",
                "MTFDDA",
                "Drive M500SSD",
                "Drive MX500SSD",
                "Drive MX300SSD",
                "Drive MX200SSD",
                "Drive MX100SSD",
                "Drive BX500SSD",
                "Drive BX300SSD",
                "Drive BX200SSD",
                "Drive BX100SSD",
            })
            {
                yield return ModelCase("Micron_MU03_model_" + model, SmartAttributeProfile.MicronMU03, model);
            }

            yield return new ResolverCase(
                "Micron_MU03_MTFD_without_MU01",
                SmartAttributeProfile.MicronMU03,
                new ResolverInput("MTFDABCD", firmware: "MU02"));
            yield return new ResolverCase(
                "Micron_MU03_combined_M600",
                SmartAttributeProfile.MicronMU03,
                new ResolverInput("Generic Drive", vendorName: "Micron M600"));
            yield return new ResolverCase(
                "Micron_MU03_combined_M550",
                SmartAttributeProfile.MicronMU03,
                new ResolverInput("Generic Drive", vendorName: "Micron M550"));

            yield return ModelCase("Micron_MU02_model", SmartAttributeProfile.MicronMU02, "Drive MU02");
            yield return new ResolverCase(
                "Micron_MU02_combined",
                SmartAttributeProfile.MicronMU02,
                new ResolverInput("Generic Drive", vendorName: "Micron MU02"));

            yield return SignatureCase(
                "Micron_signature",
                SmartAttributeProfile.Micron,
                0x01, 0x05, 0x09, 0x0C, 0xAA, 0xAB, 0xAC, 0xAD,
                0xAE, 0xB5, 0xB7);

            // Cover every generic Micron model prefix that selects the base Micron profile.
            foreach (var model in new[]
            {
                "P600",
                "C600",
                "M6-Drive",
                "M600",
                "P500",
                "M5-Drive",
                "M500",
                "P400",
                "C400",
                "M4-Drive",
                "M400",
                "P300",
                "C300",
                "M3-Drive",
                "M300",
                "CRUCIAL Drive",
                "MICRON Generic",
            })
            {
                yield return ModelCase("Micron_model_" + model, SmartAttributeProfile.Micron, model);
            }

            yield return new ResolverCase(
                "Micron_C500_without_H_firmware",
                SmartAttributeProfile.Micron,
                new ResolverInput("C500"));
            yield return new ResolverCase(
                "Micron_C500_H_not_at_start",
                SmartAttributeProfile.Micron,
                new ResolverInput("C500", firmware: "1H23"));
            yield return new ResolverCase(
                "Micron_CT_with_SSD_evidence",
                SmartAttributeProfile.Micron,
                new ResolverInput("CT1000", "CT1000 SSD"));
            yield return new ResolverCase(
                "Micron_MTFD_with_MU01",
                SmartAttributeProfile.Micron,
                new ResolverInput("MTFDABCD", firmware: "MU01"));

            yield return SignatureCase(
                "SandForce_signature_0D",
                SmartAttributeProfile.SandForce,
                0x01, 0x05, 0x09, 0x0C, 0x0D, 0x64, 0xAA);
            yield return SignatureCase(
                "SandForce_signature_AB",
                SmartAttributeProfile.SandForce,
                0x01, 0x05, 0x09, 0x0C, 0xAB, 0xAC);
            yield return new ResolverCase(
                "SandForce_combined_text",
                SmartAttributeProfile.SandForce,
                new ResolverInput("Generic Drive", vendorName: "SandForce"));
            yield return ModelCase("SandForce_model_text", SmartAttributeProfile.SandForce, "SandForce Controller");

            yield return ModelCase("OCZ_TRION_model", SmartAttributeProfile.Ocz, "OCZ-TRION100");
            yield return SignatureCase(
                "OCZ_signature",
                SmartAttributeProfile.Ocz,
                0x01, 0x03, 0x04, 0x05, 0x09, 0x0C, 0xE8, 0xE9);
            yield return ModelCase("OCZ_model_prefix", SmartAttributeProfile.Ocz, "OCZ-PETROL");
            yield return new ResolverCase(
                "OCZ_combined_text",
                SmartAttributeProfile.Ocz,
                new ResolverInput("Generic Drive", vendorName: "OCZ"));

            yield return ModelCase("OCZ_Vector_Radeon_R7", SmartAttributeProfile.OczVector, "RADEON R7");
            yield return SignatureCase(
                "OCZ_Vector_signature",
                SmartAttributeProfile.OczVector,
                0x05, 0x09, 0x0C, 0xAB, 0xAE, 0xC3, 0xC4, 0xC5,
                0xC6);
            yield return ModelCase("OCZ_Vector_Panasonic", SmartAttributeProfile.OczVector, "PANASONIC RP-SSB240GAK");
            yield return ModelCase("OCZ_Vector_combined_VECTOR_text", SmartAttributeProfile.OczVector, "VECTOR 150");

            // Cover each SSSTC model prefix that should select the same attribute profile.
            foreach (var model in new[]
            {
                "CV8-Drive",
                "CVB-Drive",
                "ER2-Drive",
            })
            {
                yield return ModelCase("SSSTC_model_" + model, SmartAttributeProfile.Ssstc, model);
            }

            yield return new ResolverCase(
                "SSSTC_combined_text",
                SmartAttributeProfile.Ssstc,
                new ResolverInput("Generic Drive", vendorName: "SSSTC"));

            yield return SignatureCase(
                "Plextor_signature",
                SmartAttributeProfile.Plextor,
                0x01, 0x05, 0x09, 0x0C, 0xB1, 0xB2, 0xB5, 0xB6);

            // Cover every Plextor and compatible Lite-On model alias.
            foreach (var model in new[]
            {
                "PLEXTOR Drive",
                "LITEON Drive",
                "CV6-CQ",
                "CSSD-S6T128NM3PQ",
                "CSSD-S6T256NM3PQ",
            })
            {
                yield return ModelCase("Plextor_model_" + model, SmartAttributeProfile.Plextor, model);
            }

            yield return new ResolverCase(
                "Plextor_combined_text",
                SmartAttributeProfile.Plextor,
                new ResolverInput("Generic Drive", vendorName: "Plextor"));

            yield return ModelCase("Kingston_KC600", SmartAttributeProfile.KingstonKC600, "KINGSTON KC600");
            yield return ModelCase("Kingston_DC500", SmartAttributeProfile.KingstonDC500, "KINGSTON DC500");
            yield return ModelCase("Kingston_SA400", SmartAttributeProfile.KingstonSA400, "KINGSTON SA400");
            yield return ModelCase("Kingston_SUV400", SmartAttributeProfile.KingstonSuv, "KINGSTON SUV400");
            yield return ModelCase("Kingston_SUV500", SmartAttributeProfile.KingstonSuv, "KINGSTON SUV500");

            // Cover the Kingston identities that intentionally fall back to the generic Kingston profile.
            foreach (var model in new[]
            {
                "KINGSTON SM2280",
                "KINGSTON SEDC400",
                "KINGSTON SKC310",
                "KINGSTON SHSS",
                "KINGSTON SUV300",
                "KINGSTON SKC400",
                "KINGSTON Generic",
            })
            {
                yield return ModelCase("Kingston_generic_" + model, SmartAttributeProfile.Kingston, model);
            }

            yield return new ResolverCase(
                "Kingston_combined_text",
                SmartAttributeProfile.Kingston,
                new ResolverInput("Generic Drive", vendorName: "Kingston"));

            yield return ModelCase("Corsair_model", SmartAttributeProfile.Corsair, "Corsair MP510");
            yield return new ResolverCase(
                "Corsair_combined_text",
                SmartAttributeProfile.Corsair,
                new ResolverInput("Generic Drive", vendorName: "Corsair"));

            yield return SignatureCase(
                "Realtek_signature",
                SmartAttributeProfile.Realtek,
                0x01, 0x05, 0x09, 0x0C, 0xA1, 0xA2, 0xA3, 0xA4,
                0xA6, 0xA7);

            foreach (var model in new[]
            {
                "HFS123",
                "SHG123",
            })
            {
                yield return ModelCase("SK_hynix_model_" + model, SmartAttributeProfile.SKhynix, model);
            }

            yield return new ResolverCase(
                "SK_hynix_combined_spaced",
                SmartAttributeProfile.SKhynix,
                new ResolverInput("Generic Drive", vendorName: "SK HYNIX"));
            yield return new ResolverCase(
                "SK_hynix_combined_compact",
                SmartAttributeProfile.SKhynix,
                new ResolverInput("Generic Drive", vendorName: "SKHYNIX"));
            yield return new ResolverCase(
                "SK_hynix_combined_with_SSD_evidence",
                SmartAttributeProfile.SKhynix,
                new ResolverInput("Generic SSD", vendorName: "Hynix"));

            yield return new ResolverCase(
                "Kioxia_combined_text",
                SmartAttributeProfile.Kioxia,
                new ResolverInput("Generic Drive", vendorName: "Kioxia"));
            yield return ModelCase("Kioxia_model", SmartAttributeProfile.Kioxia, "KIOXIA Drive");

            yield return ModelCase("SiliconMotion_CVC_model", SmartAttributeProfile.SiliconMotionCVC, "CVC-Drive");
            yield return new ResolverCase(
                "SiliconMotion_CVC_combined_text",
                SmartAttributeProfile.SiliconMotionCVC,
                new ResolverInput("Generic Drive", vendorName: "CVC-Controller"));

            // Cover every accepted Silicon Motion attribute signature and its expected profile precedence.
            foreach (var signature in new[]
            {
                new byte[]
                {
                    0x01, 0x05, 0x09, 0x0C, 0xA0, 0xA1, 0xA3, 0xA4,
                    0xA5, 0xA6, 0xA7, 0xA8, 0xA9, 0xAF, 0xB0, 0xB1,
                    0xB2, 0xB5, 0xB6, 0xC0,
                },
                new byte[]
                {
                    0x01, 0x05, 0x09, 0x0C, 0xA0, 0xA1, 0xA3, 0xA4,
                    0xA5, 0xA6, 0xA7, 0x94, 0x95, 0x96, 0x97, 0xA9,
                    0xB1, 0xB5, 0xB6, 0xBB,
                },
                new byte[]
                {
                    0x01, 0x05, 0x09, 0x0C, 0x94, 0x95, 0x96, 0x97,
                    0x9F, 0xA0, 0xA1,
                },
                new byte[]
                {
                    0x01, 0x05, 0x09, 0x0C, 0xA0, 0xA1, 0xA3, 0xA4,
                    0xA5, 0xA6, 0xA7,
                },
                new byte[]
                {
                    0x01, 0x05, 0x09, 0x0C, 0xA0, 0xA1, 0xA3, 0x94,
                    0x95, 0x96, 0x97,
                },
            })
            {
                yield return new ResolverCase(
                    "SiliconMotion_signature_" +
                        string.Join("_", signature.Select(value => value.ToString("X2"))),
                    SmartAttributeProfile.SiliconMotion,
                    new ResolverInput(smartIDs: signature));
            }

            yield return ModelCase("SiliconMotion_ADATA_SX950", SmartAttributeProfile.SiliconMotion, "ADATA SX950");
            yield return new ResolverCase(
                "SiliconMotion_combined_with_SSD_evidence",
                SmartAttributeProfile.SiliconMotion,
                new ResolverInput("Generic SSD", vendorName: "Silicon Motion"));

            yield return SignatureCase(
                "Phison_signature_with_temperature",
                SmartAttributeProfile.Phison,
                0x01, 0x09, 0x0C, 0xA8, 0xAA, 0xAD, 0xC0, 0xC2,
                0xDA, 0xE7, 0xF1);
            yield return SignatureCase(
                "Phison_signature_without_temperature",
                SmartAttributeProfile.Phison,
                0x01, 0x09, 0x0C, 0xA8, 0xAA, 0xAD, 0xC0, 0xDA,
                0xE7, 0xF1);

            yield return SignatureCase(
                "Marvell_signature_A1",
                SmartAttributeProfile.Marvell,
                0x05, 0x09, 0x0C, 0xA1, 0xA4, 0xA5, 0xA6, 0xA7);
            yield return SignatureCase(
                "Marvell_signature_A4",
                SmartAttributeProfile.Marvell,
                0x05, 0x09, 0x0C, 0xA4, 0xA5, 0xA6, 0xA7);

            yield return ModelCase("Maxiotek_model", SmartAttributeProfile.Maxiotek, "MAXIO Drive");
            yield return new ResolverCase(
                "Maxiotek_HANYE_Q55_signature",
                SmartAttributeProfile.Maxiotek,
                new ResolverInput(
                    "HANYE-Q55",
                    smartIDs: new byte[]
                    {
                        0x05, 0x09, 0x0C, 0xA4, 0xA5, 0xA6, 0xA7,
                    }));
            yield return SignatureCase(
                "Maxiotek_signature",
                SmartAttributeProfile.Maxiotek,
                0x05, 0x09, 0x0C, 0xA7, 0xA8, 0xA9);

            yield return ModelCase("Apacer_model", SmartAttributeProfile.Apacer, "Apacer Drive");
            yield return ModelCase("Apacer_ZADAK_model", SmartAttributeProfile.Apacer, "ZADAK Drive");

            foreach (var firmware in new[] { "AP123", "SF123", "PN123" })
            {
                yield return new ResolverCase(
                    "Apacer_firmware_" + firmware,
                    SmartAttributeProfile.Apacer,
                    new ResolverInput("Generic Drive", firmware: firmware));
            }

            yield return new ResolverCase(
                "Apacer_combined_text",
                SmartAttributeProfile.Apacer,
                new ResolverInput("Generic Drive", vendorName: "Apacer"));

            yield return ModelCase("YMTC_ZHITAI_model", SmartAttributeProfile.Ymtc, "ZHITAI Drive");
            yield return new ResolverCase(
                "YMTC_combined_text",
                SmartAttributeProfile.Ymtc,
                new ResolverInput("Generic Drive", vendorName: "YMTC"));

            yield return ModelCase("SCY_model", SmartAttributeProfile.Scy, "SCY Drive");
            yield return new ResolverCase(
                "SCY_display_name_fallback",
                SmartAttributeProfile.Scy,
                new ResolverInput("  ", "SCY Display Drive"));

            yield return ModelCase("Recadata_model", SmartAttributeProfile.Recadata, "RECADATA Drive");
            yield return new ResolverCase(
                "Recadata_combined_text",
                SmartAttributeProfile.Recadata,
                new ResolverInput("Generic Drive", "Recadata Display"));

            // Cover generic SSD model patterns that should select the fallback SSD profile.
            foreach (var model in new[]
            {
                "ADATA SP580",
                "SPCC Drive",
                "PATRIOT Drive",
                "PHOTOFAST Drive",
                "STT_FTM Drive",
                "Super Talent Drive",
                "Generic SSD Drive",
                "MYSSD",
                "Generic SOLID Drive",
                "SILICONHARDDISK",
            })
            {
                yield return ModelCase("Generic_SSD_model_" + model, SmartAttributeProfile.SSD, model);
            }

            yield return new ResolverCase(
                "Generic_SMART_fallback",
                SmartAttributeProfile.Smart,
                new ResolverInput("Generic HDD"));
            yield return new ResolverCase(
                "Vendor_name_primary_model_fallback",
                SmartAttributeProfile.Maxiotek,
                new ResolverInput(" ", "\0", "MAXIO Vendor Drive"));
        }

        /// <summary>
        /// Defines a case with a device model and optional SMART attributes.
        /// </summary>
        /// <param name="name">The unique case name.</param>
        /// <param name="expected">The expected profile.</param>
        /// <param name="model">The product name reported by the device.</param>
        /// <param name="smartIDs">The SMART attribute IDs in device order.</param>
        /// <returns>The fixture case for the supplied model.</returns>
        private static ResolverCase ModelCase(string name, SmartAttributeProfile expected, string model, params byte[] smartIDs)
        {
            return new ResolverCase(name, expected, new ResolverInput(model, smartIDs: smartIDs));
        }

        /// <summary>
        /// Defines a case with an ordered SMART signature.
        /// </summary>
        /// <param name="name">The unique case name.</param>
        /// <param name="expected">The expected profile.</param>
        /// <param name="smartIDs">The SMART attribute IDs in device order.</param>
        /// <returns>The fixture case for the supplied SMART attribute IDs.</returns>
        private static ResolverCase SignatureCase(string name, SmartAttributeProfile expected, params byte[] smartIDs)
        {
            return new ResolverCase(name, expected, new ResolverInput(smartIDs: smartIDs));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores the expected profile and device input for one named case.
        /// </summary>
        private sealed class ResolverCase
        {
            #region Constructor

            /// <summary>
            /// Initializes the named resolver case.
            /// </summary>
            /// <param name="name">The unique case name.</param>
            /// <param name="expected">The expected profile.</param>
            /// <param name="input">The data used to create the device.</param>
            public ResolverCase(string name, SmartAttributeProfile expected, ResolverInput input)
            {
                Name     = name;
                Expected = expected;
                Input    = input;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the unique case name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the expected profile.
            /// </summary>
            public SmartAttributeProfile Expected { get; }

            /// <summary>
            /// Gets the data used to create the device.
            /// </summary>
            public ResolverInput Input { get; }

            #endregion
        }

        /// <summary>
        /// Describes the device state used by a resolver case.
        /// </summary>
        private sealed class ResolverInput
        {
            #region Constructor

            /// <summary>
            /// Stores the values reported by the fixture device.
            /// </summary>
            /// <param name="productName">The product name reported by the device.</param>
            /// <param name="displayName">The fallback display name.</param>
            /// <param name="vendorName">The display name of the hardware vendor.</param>
            /// <param name="firmware">The product revision reported by the device.</param>
            /// <param name="busType">The device bus type.</param>
            /// <param name="transportKind">The device transport.</param>
            /// <param name="smartIDs">The SMART attribute IDs in device order.</param>
            /// <param name="hasNvmeSmartLog">Whether the NVMe SMART log contains data.</param>
            /// <param name="profile">The explicitly selected profile.</param>
            /// <param name="hasNullSmartCollection">Whether the SMART attributes are unavailable.</param>
            /// <param name="hasNullSmartEntry">Whether the SMART attributes start with a null entry.</param>
            public ResolverInput(
                string productName = null,
                string displayName = null,
                string vendorName = null,
                string firmware = null,
                StorageBusType busType = StorageBusType.Unknown,
                StorageTransportKind transportKind = StorageTransportKind.Unknown,
                IReadOnlyList<byte> smartIDs = null,
                bool hasNvmeSmartLog = false,
                SmartAttributeProfile profile = SmartAttributeProfile.Unknown,
                bool hasNullSmartCollection = false,
                bool hasNullSmartEntry = false)
            {
                _productName            = productName ?? string.Empty;
                _displayName            = displayName ?? string.Empty;
                _vendorName             = vendorName ?? string.Empty;
                _firmware               = firmware ?? string.Empty;
                _busType                = busType;
                _transportKind          = transportKind;
                _smartIDs               = smartIDs ?? Array.Empty<byte>();
                _hasNvmeSmartLog        = hasNvmeSmartLog;
                _profile                = profile;
                _hasNullSmartCollection = hasNullSmartCollection;
                _hasNullSmartEntry      = hasNullSmartEntry;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the product name reported by the device.
            /// </summary>
            private readonly string _productName;

            /// <summary>
            /// Stores the fallback display name.
            /// </summary>
            private readonly string _displayName;

            /// <summary>
            /// Stores the display name of the hardware vendor.
            /// </summary>
            private readonly string _vendorName;

            /// <summary>
            /// Stores the product revision reported by the device.
            /// </summary>
            private readonly string _firmware;

            /// <summary>
            /// Stores the device bus type.
            /// </summary>
            private readonly StorageBusType _busType;

            /// <summary>
            /// Stores the device transport.
            /// </summary>
            private readonly StorageTransportKind _transportKind;

            /// <summary>
            /// Stores the SMART attribute IDs in device order.
            /// </summary>
            private readonly IReadOnlyList<byte> _smartIDs;

            /// <summary>
            /// Indicates whether the NVMe SMART log contains data.
            /// </summary>
            private readonly bool _hasNvmeSmartLog;

            /// <summary>
            /// Stores the explicitly selected profile.
            /// </summary>
            private readonly SmartAttributeProfile _profile;

            /// <summary>
            /// Indicates whether the SMART attributes are unavailable.
            /// </summary>
            private readonly bool _hasNullSmartCollection;

            /// <summary>
            /// Indicates whether the SMART attributes start with a null entry.
            /// </summary>
            private readonly bool _hasNullSmartEntry;

            #endregion

            #region Public

            /// <summary>
            /// Creates a device with fresh SMART attributes and NVMe data.
            /// </summary>
            /// <returns>The device passed to the resolver.</returns>
            public StorageDevice CreateDevice()
            {
                var device = new StorageDevice
                {
                    ProductName           = _productName,
                    DisplayName           = _displayName,
                    VendorName            = _vendorName,
                    ProductRevision       = _firmware,
                    BusType               = _busType,
                    TransportKind         = _transportKind,
                    SmartAttributeProfile = _profile,
                };

                if (_hasNvmeSmartLog)
                {
                    device.Nvme.SmartLogData = new byte[] { 0x01 };
                }

                if (_hasNullSmartCollection)
                {
                    device.SmartAttributes = null;
                }
                else
                {
                    if (_hasNullSmartEntry)
                    {
                        device.SmartAttributes.Add(null);
                    }

                    // Copy each ID into a new SMART attribute in the specified order.
                    foreach (var id in _smartIDs)
                    {
                        device.SmartAttributes.Add(new SmartAttributeEntry { ID = id });
                    }
                }

                return device;
            }

            #endregion
        }

        #endregion
    }
}
