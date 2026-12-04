// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Resolves SMART attribute summary settings metadata from the available identifiers.
    /// </summary>
    internal static class SmartAttributeSummarySettingsResolver
    {
        #region Public

        /// <summary>
        /// Processes resolve for the SMART attribute summary settings component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The value produced by resolve.</returns>
        public static SmartAttributeSummarySettings Resolve(StorageDevice device)
        {
            var settings = new SmartAttributeSummarySettings();

            if (device == null)
            {
                return settings;
            }

            settings.Profile = SmartAttributeProfileResolver.Resolve(device);

            var model    = device.GetPrimaryModel();
            var firmware = StringUtilities.TrimNullPadding(device.ProductRevision);

            // SMART attribute IDs are not standardized across vendors, so the selected profile controls every raw-unit conversion below.
            switch (settings.Profile)
            {
                case SmartAttributeProfile.AdataIndustrial:
                case SmartAttributeProfile.Samsung:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
                } break;
                case SmartAttributeProfile.SanDisk:
                case SmartAttributeProfile.SanDiskGb:
                case SmartAttributeProfile.SanDiskHP:
                case SmartAttributeProfile.SanDiskHPVenus:
                case SmartAttributeProfile.SanDiskDell:
                case SmartAttributeProfile.SanDiskLenovo:
                case SmartAttributeProfile.SanDiskLenovoHelenVenus:
                case SmartAttributeProfile.SanDiskCloud:
                {
                    ApplySanDiskSettings(model, settings);
                } break;
                case SmartAttributeProfile.WDC:
                {
                    settings.HostReadWriteUnit = Contains(model, "SA530")
                        ? SmartHostReadWriteUnit.Unit16MiB
                        : SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.Seagate:
                case SmartAttributeProfile.SeagateBarraCuda:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                    settings.LifeFlags |= SmartLifeInterpretationFlags.RawValue;
                } break;
                case SmartAttributeProfile.SeagateIronWolf:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.Toshiba:
                {
                    settings.HostReadWriteUnit = IsToshiba32MiBModel(model)
                        ? SmartHostReadWriteUnit.Unit32MiB
                        : SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.Kioxia:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit32MiB;
                } break;
                case SmartAttributeProfile.Intel:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit32MiB;
                } break;
                case SmartAttributeProfile.SandForce:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.JMicron60x:
                case SmartAttributeProfile.JMicron61x:
                case SmartAttributeProfile.JMicron66x:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
                } break;
                case SmartAttributeProfile.MicronMU03:
                {
                    settings.HostReadWriteUnit = IsMicronLegacy512BModel(model)
                        ? SmartHostReadWriteUnit.Unit512Bytes
                        : SmartHostReadWriteUnit.Unit32MiB;
                } break;
                case SmartAttributeProfile.Kingston:
                case SmartAttributeProfile.KingstonSuv:
                case SmartAttributeProfile.KingstonDC500:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.KingstonKC600:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit32MiB;
                } break;
                case SmartAttributeProfile.KingstonSA400:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                    settings.LifeFlags |= SmartLifeInterpretationFlags.RawValue;
                } break;
                case SmartAttributeProfile.Corsair:
                {
                    settings.HostReadWriteUnit = Contains(model, "Voyager GTX")
                        ? SmartHostReadWriteUnit.Unit1MiB
                        : SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.Realtek:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.SKhynix:
                {
                    ApplySkHynixSettings(model, settings);
                } break;
                case SmartAttributeProfile.SiliconMotionCVC:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.SiliconMotion:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit32MiB;

                    if (!model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "SSD")
                     || !firmware.StartsWithAny(StringComparison.OrdinalIgnoreCase, "FW"))
                    {
                        if (!model.StartsWithAny(
                            StringComparison.OrdinalIgnoreCase,
                            "WT200",
                            "WT100",
                            "WT ",
                            "tecmiyo",
                            "ADATA SU650",
                            "XD0R3C0A"))
                        {
                            settings.LifeFlags |= SmartLifeInterpretationFlags.RawValue;
                        }
                    }
                } break;
                case SmartAttributeProfile.Phison:
                {
                    settings.HostReadWriteUnit = firmware.StartsWithAny(StringComparison.OrdinalIgnoreCase, "S9")
                        ? SmartHostReadWriteUnit.Unit1MiB
                        : SmartHostReadWriteUnit.UnitGigabytes;
                    settings.LifeFlags |= SmartLifeInterpretationFlags.RawValue;
                } break;
                case SmartAttributeProfile.Marvell:
                {
                    settings.HostReadWriteUnit = model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "LEXAR")
                                              && firmware.StartsWithAny(StringComparison.OrdinalIgnoreCase, "SN0", "V6")
                        ? SmartHostReadWriteUnit.Unit32MiB
                        : SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.Maxiotek:
                {
                    settings.HostReadWriteUnit = model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MAXIO")
                        ? SmartHostReadWriteUnit.UnitGigabytes
                        : SmartHostReadWriteUnit.Unknown;
                } break;
                case SmartAttributeProfile.Apacer:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
                    settings.LifeFlags |= SmartLifeInterpretationFlags.RawValue;
                } break;
                case SmartAttributeProfile.Ymtc:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
                } break;
                case SmartAttributeProfile.Scy:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit32MiB;
                } break;
                case SmartAttributeProfile.Recadata:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                } break;
                case SmartAttributeProfile.SSD:
                {
                    ApplyGenericSsdSettings(model, settings);
                } break;
                case SmartAttributeProfile.Ssstc:
                {
                    settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                } break;
            }

            return settings;
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies SanDisk settings.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="settings">The settings used by the operation.</param>
        private static void ApplySanDiskSettings(string model, SmartAttributeSummarySettings settings)
        {
            // SanDisk reused the same attribute IDs with different units and life encodings across controller generations.
            if ((Contains(model, "X600") && Contains(model, "2280"))
             || Contains(model, "X400")
             || Contains(model, "X300")
             || Contains(model, "X110")
             || Contains(model, "SD5"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
                settings.LifeFlags |= SmartLifeInterpretationFlags.SanDiskByte1Remaining;
            }
            else if (Contains(model, "Z400"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
            }
            else if (Contains(model, "1006"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit16MiB;
            }
            else if (Contains(model, "G1001"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                settings.LifeFlags |= SmartLifeInterpretationFlags.SanDiskCurrentValue;

                if (Contains(model, "SD9SB"))
                {
                    settings.NandWriteUnit = SmartNandWriteUnit.Unit1MiB;
                }
            }
            else if (Contains(model, "G1012") || Contains(model, "Z400s 2.5"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
            }
            else if (Contains(model, "SSD P4")
                  || Contains(model, "SSD U100")
                  || Contains(model, "SSD U110")
                  || Contains(model, "SSD i100")
                  || Contains(model, "SSD i110")
                  || Contains(model, "pSSD"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
                settings.LifeFlags |= SmartLifeInterpretationFlags.SanDiskUsbMemory;
            }
            else if (Contains(model, "iSSD P4"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
            }
            else if (Contains(model, "SDSSDP") || Contains(model, "SDSSDRC"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
                settings.LifeFlags |= SmartLifeInterpretationFlags.SanDiskHundredthsInTwoBytes;
            }
            else if (Contains(model, "SDLF1CRR-")
                  || Contains(model, "SDLF1DAR-")
                  || Contains(model, "SDLF1CRM-")
                  || Contains(model, "SDLF1DAM-"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
            }
            else
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                settings.LifeFlags |= SmartLifeInterpretationFlags.SanDiskByte1Remaining;
            }
        }

        /// <summary>
        /// Applies sk hynix settings.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="settings">The settings used by the operation.</param>
        private static void ApplySkHynixSettings(string model, SmartAttributeSummarySettings settings)
        {
            // SK hynix model families reuse attribute IDs with different host-unit and lifetime raw-value semantics.
            if ((Contains(model, "HFS") && Contains(model, "TND"))
             || (Contains(model, "HFS") && Contains(model, "MND")))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                settings.LifeFlags |= SmartLifeInterpretationFlags.RawValueIncrement;
            }
            else if (Contains(model, "HFS") && Contains(model, "TNF"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
                settings.LifeFlags |= SmartLifeInterpretationFlags.RawValue;
            }
            else if (Contains(model, "SC311") || Contains(model, "SC401"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
                settings.LifeFlags |= SmartLifeInterpretationFlags.RawValue;
            }
            else
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
            }
        }

        /// <summary>
        /// Applies generic SSD settings.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="settings">The settings used by the operation.</param>
        private static void ApplyGenericSsdSettings(string model, SmartAttributeSummarySettings settings)
        {
            if (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ADATA SP580"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit512Bytes;
            }
            else if (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "LITEON IT LMT"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.Unit32MiB;
            }
            else if (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "LITEON S960"))
            {
                settings.HostReadWriteUnit = SmartHostReadWriteUnit.UnitGigabytes;
            }
        }

        /// <summary>
        /// Determines whether Micron legacy 512 B model.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsMicronLegacy512BModel(string model)
        {
            return model.StartsWithAny(
                StringComparison.OrdinalIgnoreCase,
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
                "MTFDDA");
        }

        /// <summary>
        /// Determines whether Toshiba 32 mi B model.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsToshiba32MiBModel(string model)
        {
            return Contains(model, "THNSNC")
                || Contains(model, "THNSNJ")
                || Contains(model, "THNSNK")
                || Contains(model, "KSG60")
                || Contains(model, "TL100")
                || Contains(model, "TR150")
                || Contains(model, "TR200");
        }

        /// <summary>
        /// Processes contains for the SMART attribute summary settings component.
        /// </summary>
        /// <param name="value">The value to use for contains.</param>
        /// <param name="fragment">The fragment used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool Contains(string value, string fragment)
        {
            return !string.IsNullOrWhiteSpace(value)
                && !string.IsNullOrWhiteSpace(fragment)
                && value.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #endregion
    }
}
