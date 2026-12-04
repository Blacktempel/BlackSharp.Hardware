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
        /// Verifies that resolve preserves every explicit profile.
        /// </summary>
        /// <param name="caseName">The case name used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        [TestMethod]
        [DynamicData(nameof(GetExplicitProfileCases))]
        public void Resolve_PreservesEveryExplicitProfile(
            string caseName,
            SmartAttributeProfile expected,
            StorageDevice device)
        {
            // Act and assert
            Assert.AreEqual(expected, SmartAttributeProfileResolver.Resolve(device), caseName);
        }

        /// <summary>
        /// Verifies that resolve covers every automatic detection variant.
        /// </summary>
        /// <param name="caseName">The case name used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        [TestMethod]
        [DynamicData(nameof(GetAutomaticDetectionCases))]
        public void Resolve_CoversEveryAutomaticDetectionVariant(
            string caseName,
            SmartAttributeProfile expected,
            StorageDevice device)
        {
            // Act and assert
            Assert.AreEqual(expected, SmartAttributeProfileResolver.Resolve(device), caseName);
        }

        /// <summary>
        /// Verifies that resolve honors boundaries and rule precedence.
        /// </summary>
        /// <param name="caseName">The case name used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        [TestMethod]
        [DynamicData(nameof(GetBoundaryAndPrecedenceCases))]
        public void Resolve_HonorsBoundariesAndRulePrecedence(
            string caseName,
            SmartAttributeProfile expected,
            StorageDevice device)
        {
            // Act and assert
            Assert.AreEqual(expected, SmartAttributeProfileResolver.Resolve(device), caseName);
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
            var actual = AutomaticDetectionCases()
                .Select(testCase => testCase.Expected)
                .Distinct()
                .Select(profile => profile.ToString())
                .OrderBy(profile => profile, StringComparer.Ordinal)
                .ToArray();

            // Assert
            CollectionAssert.AreEqual(expected, actual);
        }

        /// <summary>
        /// Verifies that get explicit profile cases.
        /// </summary>
        /// <returns>The requested explicit profile cases entries.</returns>
        public static IEnumerable<object[]> GetExplicitProfileCases()
        {
            // Yield one override case for every selectable SMART profile except the unknown sentinel.
            foreach (var profile in Enum
                .GetValues(typeof(SmartAttributeProfile))
                .Cast<SmartAttributeProfile>()
                .Where(profile => profile != SmartAttributeProfile.Unknown))
            {
                var device = CreateDevice(
                    "Samsung SSD",
                    busType: StorageBusType.Nvme,
                    transportKind: StorageTransportKind.Nvme);

                device.Nvme.SmartLogData = new byte[] { 0x01 };

                device.SmartAttributeProfile = profile;

                yield return ToData(new ResolverCase("Explicit_" + profile, profile, device));
            }
        }

        /// <summary>
        /// Verifies that get automatic detection cases.
        /// </summary>
        /// <returns>The requested automatic detection cases entries.</returns>
        public static IEnumerable<object[]> GetAutomaticDetectionCases()
        {
            return AutomaticDetectionCases().Select(ToData);
        }

        /// <summary>
        /// Verifies that get boundary and precedence cases.
        /// </summary>
        /// <returns>The requested boundary and precedence cases entries.</returns>
        public static IEnumerable<object[]> GetBoundaryAndPrecedenceCases()
        {
            var nullAttributes = CreateDevice();

            nullAttributes.SmartAttributes = null;

            var ignoredNullAttribute = CreateDevice();

            ignoredNullAttribute.SmartAttributes.Add(null);
            ignoredNullAttribute.SmartAttributes.Add(
                new SmartAttributeEntry { ID = 0xBB });

            var emptyNvmeLog = CreateDevice();

            emptyNvmeLog.Nvme.SmartLogData = Array.Empty<byte>();

            return new[]
            {
                ToData(new ResolverCase("Empty_device_uses_generic_SMART", SmartAttributeProfile.Smart, CreateDevice())),
                ToData(new ResolverCase(
                    "Unknown_explicit_profile_does_not_short_circuit",
                    SmartAttributeProfile.Samsung,
                    CreateDevice("Samsung SSD 860 EVO"))),
                ToData(new ResolverCase("Empty_NVMe_log_is_not_NVMe_evidence", SmartAttributeProfile.Smart, emptyNvmeLog)),
                ToData(new ResolverCase(
                    "Null_SMART_attribute_collection_is_supported",
                    SmartAttributeProfile.Smart,
                    nullAttributes)),
                ToData(new ResolverCase("Null_SMART_entries_are_ignored", SmartAttributeProfile.Mtron, ignoredNullAttribute)),
                ToData(new ResolverCase(
                    "Short_SMART_prefix_does_not_match",
                    SmartAttributeProfile.Smart,
                    CreateDevice(smartIDs: new byte[]
                    {
                        0x0C, 0x09, 0xC2, 0xE5, 0xE8,
                    }))),
                ToData(new ResolverCase(
                    "SMART_prefix_order_is_significant",
                    SmartAttributeProfile.Smart,
                    CreateDevice(smartIDs: new byte[]
                    {
                        0x09, 0x0C, 0xC2, 0xE5, 0xE8, 0xE9,
                    }))),
                ToData(new ResolverCase(
                    "SMART_prefix_may_have_trailing_attributes",
                    SmartAttributeProfile.JMicron60x,
                    CreateDevice(smartIDs: new byte[]
                    {
                        0x0C, 0x09, 0xC2, 0xE5, 0xE8, 0xE9, 0xFF,
                    }))),
                ToData(new ResolverCase(
                    "Intel_signature_requires_a_known_tail",
                    SmartAttributeProfile.Smart,
                    CreateDevice(smartIDs: new byte[]
                    {
                        0x03, 0x04, 0x05, 0x09, 0x0C, 0xC0, 0xE8, 0xEA,
                    }))),
                ToData(new ResolverCase(
                    "Samsung_name_without_SSD_evidence_is_not_Samsung",
                    SmartAttributeProfile.Smart,
                    CreateDevice("Samsung HDD"))),
                ToData(new ResolverCase(
                    "Toshiba_name_without_SSD_evidence_is_not_Toshiba",
                    SmartAttributeProfile.Smart,
                    CreateDevice("Toshiba HDD"))),
                ToData(new ResolverCase(
                    "Western_Digital_name_without_SSD_evidence_is_not_WDC",
                    SmartAttributeProfile.Smart,
                    CreateDevice("Western Digital HDD"))),
                ToData(new ResolverCase(
                    "Seagate_name_without_SSD_evidence_is_not_Seagate",
                    SmartAttributeProfile.Smart,
                    CreateDevice("Seagate HDD"))),
                ToData(new ResolverCase(
                    "Hynix_name_without_SSD_evidence_is_not_SK_hynix",
                    SmartAttributeProfile.Smart,
                    CreateDevice("Hynix HDD"))),
                ToData(new ResolverCase(
                    "STT_model_is_excluded_from_Seagate_ST_rule",
                    SmartAttributeProfile.SSD,
                    CreateDevice("STT SSD"))),
                ToData(new ResolverCase(
                    "C500_firmware_starting_with_H_is_excluded_from_Micron",
                    SmartAttributeProfile.Smart,
                    CreateDevice("C500", firmware: "H123"))),
                ToData(new ResolverCase(
                    "MTFD_with_MU01_bypasses_MU03_but_remains_Micron",
                    SmartAttributeProfile.Micron,
                    CreateDevice("MTFDABCD", firmware: "MU01"))),
                ToData(new ResolverCase(
                    "HANYE_Q55_is_excluded_from_Marvell_and_resolved_as_Maxiotek",
                    SmartAttributeProfile.Maxiotek,
                    CreateDevice(
                        "HANYE-Q55",
                        smartIDs: new byte[]
                        {
                            0x05, 0x09, 0x0C, 0xA4, 0xA5, 0xA6, 0xA7,
                        }))),
                ToData(new ResolverCase(
                    "Extended_SandForce_signature_is_claimed_by_earlier_JMicron66x_rule",
                    SmartAttributeProfile.JMicron66x,
                    CreateDevice(smartIDs: new byte[]
                    {
                        0x01, 0x02, 0x03, 0x05, 0x07, 0x08, 0x09, 0x0A,
                        0x0C, 0xA7, 0xA8, 0xA9, 0xAA, 0xAD, 0xAF, 0xB1,
                    }))),
                ToData(new ResolverCase(
                    "OCZ_VECTOR_text_is_claimed_by_earlier_OCZ_rule",
                    SmartAttributeProfile.Ocz,
                    CreateDevice("OCZ VECTOR 150"))),
                ToData(new ResolverCase(
                    "Adata_industrial_precedes_conflicting_SanDisk_text",
                    SmartAttributeProfile.AdataIndustrial,
                    CreateDevice("ADATA_IM2S", vendorName: "SanDisk"))),
                ToData(new ResolverCase(
                    "SanDisk_precedes_conflicting_WDC_text",
                    SmartAttributeProfile.SanDiskGb,
                    CreateDevice("SanDisk Extreme", vendorName: "WDC"))),
                ToData(new ResolverCase(
                    "WDC_precedes_conflicting_Seagate_text",
                    SmartAttributeProfile.WDC,
                    CreateDevice("WDS100T2B0A SSD", vendorName: "Seagate"))),
                ToData(new ResolverCase(
                    "NVMe_evidence_precedes_all_model_rules",
                    SmartAttributeProfile.NVMe,
                    CreateDevice("Samsung SSD", busType: StorageBusType.Nvme))),
            };
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that automatic detection cases.
        /// </summary>
        /// <returns>The automatic detection cases entries.</returns>
        private static IEnumerable<ResolverCase> AutomaticDetectionCases()
        {
            yield return new ResolverCase("NVMe_nonempty_SMART_log", SmartAttributeProfile.NVMe, CreateNvmeLogDevice());
            yield return new ResolverCase(
                "NVMe_transport",
                SmartAttributeProfile.NVMe,
                CreateDevice(transportKind: StorageTransportKind.Nvme));
            yield return new ResolverCase("NVMe_bus", SmartAttributeProfile.NVMe, CreateDevice(busType: StorageBusType.Nvme));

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
                CreateDevice("Industrial Drive", vendorName: "adata industrial"));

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
                    CreateDevice("Generic Drive", vendorName: "SanDisk")),
                new ResolverCase(
                    "SanDisk_combined_display_SDLF1_gate",
                    SmartAttributeProfile.SanDiskGb,
                    CreateDevice("Generic Drive", "SDLF1 Generic")),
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
                CreateDevice("Generic Drive", vendorName: "WD SSD"));
            yield return new ResolverCase(
                "WDC_Western_Digital_with_SSD_evidence",
                SmartAttributeProfile.WDC,
                CreateDevice("Generic SSD", vendorName: "Western Digital"));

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
                CreateDevice("Generic Drive", vendorName: "BarraCuda"));
            yield return ModelCase("Seagate_IronWolf_model", SmartAttributeProfile.SeagateIronWolf, "IronWolf");
            yield return new ResolverCase(
                "Seagate_IronWolf_combined",
                SmartAttributeProfile.SeagateIronWolf,
                CreateDevice("Generic Drive", vendorName: "IronWolf"));
            yield return ModelCase("Seagate_model_prefix", SmartAttributeProfile.Seagate, "Seagate SATA SSD");
            yield return ModelCase("Seagate_ST_model_prefix", SmartAttributeProfile.Seagate, "ST1000 SSD");
            yield return ModelCase("Seagate_ZA_model", SmartAttributeProfile.Seagate, "ZA1000 SSD");
            yield return new ResolverCase(
                "Seagate_combined_vendor",
                SmartAttributeProfile.Seagate,
                CreateDevice("Generic SSD", vendorName: "Seagate"));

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
                CreateDevice("Generic SSD", vendorName: "Toshiba"));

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
                CreateDevice("Generic Drive", vendorName: "Intel SSD DC"));
            yield return new ResolverCase(
                "Intel_DC_combined_INTEL_DC",
                SmartAttributeProfile.IntelDc,
                CreateDevice("Generic Drive", vendorName: "Intel DC"));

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
                CreateDevice("Generic Drive", vendorName: "Intel"));
            yield return new ResolverCase(
                "Intel_Solidigm_combined_text",
                SmartAttributeProfile.Intel,
                CreateDevice("Generic Drive", vendorName: "Solidigm"));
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
                CreateDevice("Generic SSD", vendorName: "Samsung"));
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
                CreateDevice("MTFDABCD", firmware: "MU02"));
            yield return new ResolverCase(
                "Micron_MU03_combined_M600",
                SmartAttributeProfile.MicronMU03,
                CreateDevice("Generic Drive", vendorName: "Micron M600"));
            yield return new ResolverCase(
                "Micron_MU03_combined_M550",
                SmartAttributeProfile.MicronMU03,
                CreateDevice("Generic Drive", vendorName: "Micron M550"));

            yield return ModelCase("Micron_MU02_model", SmartAttributeProfile.MicronMU02, "Drive MU02");
            yield return new ResolverCase(
                "Micron_MU02_combined",
                SmartAttributeProfile.MicronMU02,
                CreateDevice("Generic Drive", vendorName: "Micron MU02"));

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
                CreateDevice("C500"));
            yield return new ResolverCase(
                "Micron_C500_H_not_at_start",
                SmartAttributeProfile.Micron,
                CreateDevice("C500", firmware: "1H23"));
            yield return new ResolverCase(
                "Micron_CT_with_SSD_evidence",
                SmartAttributeProfile.Micron,
                CreateDevice("CT1000", "CT1000 SSD"));
            yield return new ResolverCase(
                "Micron_MTFD_with_MU01",
                SmartAttributeProfile.Micron,
                CreateDevice("MTFDABCD", firmware: "MU01"));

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
                CreateDevice("Generic Drive", vendorName: "SandForce"));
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
                CreateDevice("Generic Drive", vendorName: "OCZ"));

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
                CreateDevice("Generic Drive", vendorName: "SSSTC"));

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
                CreateDevice("Generic Drive", vendorName: "Plextor"));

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
                CreateDevice("Generic Drive", vendorName: "Kingston"));

            yield return ModelCase("Corsair_model", SmartAttributeProfile.Corsair, "Corsair MP510");
            yield return new ResolverCase(
                "Corsair_combined_text",
                SmartAttributeProfile.Corsair,
                CreateDevice("Generic Drive", vendorName: "Corsair"));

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
                CreateDevice("Generic Drive", vendorName: "SK HYNIX"));
            yield return new ResolverCase(
                "SK_hynix_combined_compact",
                SmartAttributeProfile.SKhynix,
                CreateDevice("Generic Drive", vendorName: "SKHYNIX"));
            yield return new ResolverCase(
                "SK_hynix_combined_with_SSD_evidence",
                SmartAttributeProfile.SKhynix,
                CreateDevice("Generic SSD", vendorName: "Hynix"));

            yield return new ResolverCase(
                "Kioxia_combined_text",
                SmartAttributeProfile.Kioxia,
                CreateDevice("Generic Drive", vendorName: "Kioxia"));
            yield return ModelCase("Kioxia_model", SmartAttributeProfile.Kioxia, "KIOXIA Drive");

            yield return ModelCase("SiliconMotion_CVC_model", SmartAttributeProfile.SiliconMotionCVC, "CVC-Drive");
            yield return new ResolverCase(
                "SiliconMotion_CVC_combined_text",
                SmartAttributeProfile.SiliconMotionCVC,
                CreateDevice("Generic Drive", vendorName: "CVC-Controller"));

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
                    CreateDevice(smartIDs: signature));
            }

            yield return ModelCase("SiliconMotion_ADATA_SX950", SmartAttributeProfile.SiliconMotion, "ADATA SX950");
            yield return new ResolverCase(
                "SiliconMotion_combined_with_SSD_evidence",
                SmartAttributeProfile.SiliconMotion,
                CreateDevice("Generic SSD", vendorName: "Silicon Motion"));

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
                CreateDevice(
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
                    CreateDevice("Generic Drive", firmware: firmware));
            }

            yield return new ResolverCase(
                "Apacer_combined_text",
                SmartAttributeProfile.Apacer,
                CreateDevice("Generic Drive", vendorName: "Apacer"));

            yield return ModelCase("YMTC_ZHITAI_model", SmartAttributeProfile.Ymtc, "ZHITAI Drive");
            yield return new ResolverCase(
                "YMTC_combined_text",
                SmartAttributeProfile.Ymtc,
                CreateDevice("Generic Drive", vendorName: "YMTC"));

            yield return ModelCase("SCY_model", SmartAttributeProfile.Scy, "SCY Drive");
            yield return new ResolverCase(
                "SCY_display_name_fallback",
                SmartAttributeProfile.Scy,
                CreateDevice("  ", "SCY Display Drive"));

            yield return ModelCase("Recadata_model", SmartAttributeProfile.Recadata, "RECADATA Drive");
            yield return new ResolverCase(
                "Recadata_combined_text",
                SmartAttributeProfile.Recadata,
                CreateDevice("Generic Drive", "Recadata Display"));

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
                CreateDevice("Generic HDD"));
            yield return new ResolverCase(
                "Vendor_name_primary_model_fallback",
                SmartAttributeProfile.Maxiotek,
                CreateDevice(" ", "\0", "MAXIO Vendor Drive"));
        }

        /// <summary>
        /// Verifies that create device.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="displayName">The display name used by the operation.</param>
        /// <param name="vendorName">The display name of the hardware vendor.</param>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <param name="busType">The bus type used by the operation.</param>
        /// <param name="transportKind">The transport kind used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>A new device instance.</returns>
        private static StorageDevice CreateDevice(
            string productName = null,
            string displayName = null,
            string vendorName = null,
            string firmware = null,
            StorageBusType busType = StorageBusType.Unknown,
            StorageTransportKind transportKind = StorageTransportKind.Unknown,
            byte[] smartIDs = null)
        {
            var device = new StorageDevice
            {
                ProductName     = productName ?? string.Empty,
                DisplayName     = displayName ?? string.Empty,
                VendorName      = vendorName ?? string.Empty,
                ProductRevision = firmware ?? string.Empty,
                BusType         = busType,
                TransportKind   = transportKind,
            };

            if (smartIDs != null)
            {
                device.SmartAttributes = smartIDs
                    .Select(id => new SmartAttributeEntry { ID = id })
                    .ToList();
            }

            return device;
        }

        /// <summary>
        /// Verifies that create NVMe log device.
        /// </summary>
        /// <returns>A new NVMe log device instance.</returns>
        private static StorageDevice CreateNvmeLogDevice()
        {
            var device = CreateDevice();

            device.Nvme.SmartLogData = new byte[] { 0x01 };

            return device;
        }

        /// <summary>
        /// Verifies that model case.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="expected">The expected used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>The fixture case for the supplied model.</returns>
        private static ResolverCase ModelCase(string name, SmartAttributeProfile expected, string model, params byte[] smartIDs)
        {
            return new ResolverCase(name, expected, CreateDevice(model, smartIDs: smartIDs));
        }

        /// <summary>
        /// Verifies that signature case.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="expected">The expected used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>The fixture case for the supplied SMART attribute IDs.</returns>
        private static ResolverCase SignatureCase(string name, SmartAttributeProfile expected, params byte[] smartIDs)
        {
            return new ResolverCase(name, expected, CreateDevice(smartIDs: smartIDs));
        }

        /// <summary>
        /// Verifies that to data.
        /// </summary>
        /// <param name="testCase">The test case used by the operation.</param>
        /// <returns>The to data entries.</returns>
        private static object[] ToData(ResolverCase testCase)
        {
            return new object[]
            {
                testCase.Name,
                testCase.Expected,
                testCase.Device,
            };
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the resolver case implementation used by the hardware monitoring system.
        /// </summary>
        sealed class ResolverCase
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ResolverCase"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="expected">The expected used by the operation.</param>
            /// <param name="device">The device involved in the operation.</param>
            public ResolverCase(string name, SmartAttributeProfile expected, StorageDevice device)
            {
                Name     = name;
                Expected = expected;
                Device   = device;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the device.
            /// </summary>
            public StorageDevice Device { get; }

            /// <summary>
            /// Gets the expected.
            /// </summary>
            public SmartAttributeProfile Expected { get; }

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            #endregion
        }

        #endregion
    }
}
