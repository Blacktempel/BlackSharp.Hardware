// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Resolves SMART attribute profile metadata from the available identifiers.
    /// </summary>
    public static class SmartAttributeProfileResolver
    {
        #region Public

        /// <summary>
        /// Processes resolve for the SMART attribute profile component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The value produced by resolve.</returns>
        public static SmartAttributeProfile Resolve(StorageDevice device)
        {
            // Resolve exact controller and model quirks before falling back to the generic ATA attribute profile.
            if (device == null)
            {
                return SmartAttributeProfile.Unknown;
            }

            if (device.SmartAttributeProfile != SmartAttributeProfile.Unknown)
            {
                return device.SmartAttributeProfile;
            }

            if ((device.Nvme.SmartLogData != null && device.Nvme.SmartLogData.Length > 0)
             || device.TransportKind == StorageTransportKind.Nvme
             || device.BusType == StorageBusType.Nvme)
            {
                return SmartAttributeProfile.NVMe;
            }

            var model    = GetPrimaryModel(device);
            var firmware = StringUtilities.TrimNullPadding(device.ProductRevision);
            var combined = BuildCombinedText(device);

            var smartIDs = GetSmartAttributeIDs(device);

            if (IsAdataIndustrial(model, combined))
            {
                return SmartAttributeProfile.AdataIndustrial;
            }

            var profile = ResolveSanDisk(model, combined, smartIDs);

            if (profile != SmartAttributeProfile.Unknown)
            {
                return profile;
            }

            if (IsWdc(model, combined))
            {
                return SmartAttributeProfile.WDC;
            }

            profile = ResolveSeagate(model, combined, smartIDs);

            if (profile != SmartAttributeProfile.Unknown)
            {
                return profile;
            }

            if (IsMtron(model, smartIDs))
            {
                return SmartAttributeProfile.Mtron;
            }

            if (IsToshiba(model, combined))
            {
                return SmartAttributeProfile.Toshiba;
            }

            if (IsJMicron66x(model, smartIDs))
            {
                return SmartAttributeProfile.JMicron66x;
            }

            if (IsJMicron61x(smartIDs))
            {
                return SmartAttributeProfile.JMicron61x;
            }

            if (IsJMicron60x(smartIDs))
            {
                return SmartAttributeProfile.JMicron60x;
            }

            if (IsIndilinx(smartIDs))
            {
                return SmartAttributeProfile.Indilinx;
            }

            if (IsIntelDc(model, combined))
            {
                return SmartAttributeProfile.IntelDc;
            }

            if (IsIntel(model, combined, smartIDs))
            {
                return SmartAttributeProfile.Intel;
            }

            if (IsSamsung(model, combined, smartIDs))
            {
                return SmartAttributeProfile.Samsung;
            }

            if (IsMicronMU03(model, combined, firmware))
            {
                return SmartAttributeProfile.MicronMU03;
            }

            if (IsMicronMU02(model, combined))
            {
                return SmartAttributeProfile.MicronMU02;
            }

            if (IsMicron(model, combined, firmware, smartIDs))
            {
                return SmartAttributeProfile.Micron;
            }

            if (IsSandForce(model, combined, smartIDs))
            {
                return SmartAttributeProfile.SandForce;
            }

            if (IsOcz(model, combined, smartIDs))
            {
                return SmartAttributeProfile.Ocz;
            }

            if (IsOczVector(model, combined, smartIDs))
            {
                return SmartAttributeProfile.OczVector;
            }

            if (IsSsstc(model, combined))
            {
                return SmartAttributeProfile.Ssstc;
            }

            if (IsPlextor(model, combined, smartIDs))
            {
                return SmartAttributeProfile.Plextor;
            }

            profile = ResolveKingston(model, combined);

            if (profile != SmartAttributeProfile.Unknown)
            {
                return profile;
            }

            if (IsCorsair(model, combined))
            {
                return SmartAttributeProfile.Corsair;
            }

            if (IsRealtek(smartIDs))
            {
                return SmartAttributeProfile.Realtek;
            }

            if (IsSkHynix(model, combined))
            {
                return SmartAttributeProfile.SKhynix;
            }

            if (IsKioxia(model, combined))
            {
                return SmartAttributeProfile.Kioxia;
            }

            if (IsSiliconMotionCvc(model, combined))
            {
                return SmartAttributeProfile.SiliconMotionCVC;
            }

            if (IsSiliconMotion(model, combined, smartIDs))
            {
                return SmartAttributeProfile.SiliconMotion;
            }

            if (IsPhison(smartIDs))
            {
                return SmartAttributeProfile.Phison;
            }

            if (IsMarvell(model, smartIDs))
            {
                return SmartAttributeProfile.Marvell;
            }

            if (IsMaxiotek(model, smartIDs))
            {
                return SmartAttributeProfile.Maxiotek;
            }

            if (IsApacer(model, combined, firmware))
            {
                return SmartAttributeProfile.Apacer;
            }

            if (IsYmtc(model, combined))
            {
                return SmartAttributeProfile.Ymtc;
            }

            if (IsScy(model))
            {
                return SmartAttributeProfile.Scy;
            }

            if (IsRecadata(model, combined))
            {
                return SmartAttributeProfile.Recadata;
            }

            if (IsGeneralSsdModel(model, combined))
            {
                return SmartAttributeProfile.SSD;
            }

            return SmartAttributeProfile.Smart;
        }

        #endregion

        #region Private

        /// <summary>
        /// Builds combined text.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The constructed combined text value.</returns>
        private static string BuildCombinedText(StorageDevice device)
        {
            return string.Join(" ",
                StringUtilities.TrimNullPadding(device.VendorName),
                StringUtilities.TrimNullPadding(device.ProductName),
                StringUtilities.TrimNullPadding(device.DisplayName),
                StringUtilities.TrimNullPadding(device.ProductRevision));
        }

        /// <summary>
        /// Retrieves SMART attribute IDs.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested SMART attribute IDs entries.</returns>
        private static List<byte> GetSmartAttributeIDs(StorageDevice device)
        {
            var result = new List<byte>();

            if (device == null || device.SmartAttributes == null)
            {
                return result;
            }

            foreach (var entry in device.SmartAttributes)
            {
                if (entry == null)
                {
                    continue;
                }

                result.Add(entry.ID);
            }

            return result;
        }

        /// <summary>
        /// Retrieves primary model.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested primary model.</returns>
        private static string GetPrimaryModel(StorageDevice device)
        {
            var product = StringUtilities.TrimNullPadding(device.ProductName);

            if (!string.IsNullOrWhiteSpace(product))
            {
                return product;
            }

            var display = StringUtilities.TrimNullPadding(device.DisplayName);

            if (!string.IsNullOrWhiteSpace(display))
            {
                return display;
            }

            return StringUtilities.TrimNullPadding(device.VendorName);
        }

        /// <summary>
        /// Retrieves ID at.
        /// </summary>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested ID at.</returns>
        private static byte? GetIDAt(List<byte> smartIDs, int index)
        {
            if (smartIDs == null || index < 0 || index >= smartIDs.Count)
            {
                return null;
            }

            return smartIDs[index];
        }

        /// <summary>
        /// Determines whether adata industrial.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsAdataIndustrial(string model, string combined)
        {
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ADATA_IM2S")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ADATA_IMSS")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ADATA_ISSS")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "IM2S")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "IMSS")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ISSS")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "ADATA INDUSTRIAL");
        }

        /// <summary>
        /// Determines whether apacer.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsApacer(string model, string combined, string firmware)
        {
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "Apacer")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ZADAK")
                || firmware.StartsWithAny(StringComparison.OrdinalIgnoreCase, "AP")
                || firmware.StartsWithAny(StringComparison.OrdinalIgnoreCase, "SF")
                || firmware.StartsWithAny(StringComparison.OrdinalIgnoreCase, "PN")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "APACER");
        }

        /// <summary>
        /// Determines whether Corsair.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsCorsair(string model, string combined)
        {
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "Corsair")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "CORSAIR");
        }

        /// <summary>
        /// Determines whether general SSD model.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsGeneralSsdModel(string model, string combined)
        {
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ADATA SP580")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "OCZ")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "SPCC")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "PATRIOT")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "PHOTOFAST")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "STT_FTM")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "Super Talent")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, " SSD ")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SSD")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SOLID")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SILICONHARDDISK");
        }

        /// <summary>
        /// Determines whether indilinx.
        /// </summary>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIndilinx(List<byte> smartIDs)
        {
            return MatchPrefix(smartIDs, 0x01, 0x09, 0x0C, 0xB8, 0xC3, 0xC4);
        }

        /// <summary>
        /// Determines whether Intel.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIntel(string model, string combined, List<byte> smartIDs)
        {
            if (MatchPrefix(smartIDs, 0x03, 0x04, 0x05, 0x09, 0x0C))
            {
                var attr5 = GetIDAt(smartIDs, 5);
                var attr6 = GetIDAt(smartIDs, 6);
                var attr7 = GetIDAt(smartIDs, 7);

                if ((attr5 == 0xC0 && attr6 == 0xE8 && attr7 == 0xE9)
                 || (attr5 == 0xC0 && attr6 == 0xE1)
                 || (attr5 == 0xAA && attr6 == 0xAB && attr7 == 0xAC))
                {
                    return true;
                }
            }

            return combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "INTEL")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SOLIDIGM")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "INTEL");
        }

        /// <summary>
        /// Determines whether Intel dc.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIntelDc(string model, string combined)
        {
            return model.ContainsAny(StringComparison.OrdinalIgnoreCase, "INTEL SSDSCKHB")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "INTEL SSD DC")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "INTEL DC");
        }

        /// <summary>
        /// Determines whether JMicron 61x.
        /// </summary>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsJMicron60x(List<byte> smartIDs)
        {
            return MatchPrefix(smartIDs, 0x0C, 0x09, 0xC2, 0xE5, 0xE8, 0xE9);
        }

        /// <summary>
        /// Determines whether JMicron 61x.
        /// </summary>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsJMicron61x(List<byte> smartIDs)
        {
            return MatchPrefix(smartIDs, 0x01, 0x02, 0x03, 0x05, 0x07, 0x08, 0x09, 0x0A, 0x0C, 0xA8, 0xAF, 0xC0, 0xC2);
        }

        /// <summary>
        /// Determines whether JMicron 61x.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsJMicron66x(string model, List<byte> smartIDs)
        {
            return MatchPrefix(smartIDs, 0x01, 0x02, 0x03, 0x05, 0x07, 0x08, 0x09, 0x0A, 0x0C, 0xA7, 0xA8, 0xA9, 0xAA, 0xAD, 0xAF)
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ADATA SU700");
        }

        /// <summary>
        /// Determines whether Kioxia.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsKioxia(string model, string combined)
        {
            return combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "KIOXIA")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "KIOXIA");
        }

        /// <summary>
        /// Determines whether marvell.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsMarvell(string model, List<byte> smartIDs)
        {
            if (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "HANYE-Q55"))
            {
                return false;
            }

            return MatchPrefix(smartIDs, 0x05, 0x09, 0x0C, 0xA1, 0xA4, 0xA5, 0xA6, 0xA7)
                || MatchPrefix(smartIDs, 0x05, 0x09, 0x0C, 0xA4, 0xA5, 0xA6, 0xA7);
        }

        /// <summary>
        /// Determines whether maxiotek.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsMaxiotek(string model, List<byte> smartIDs)
        {
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MAXIO")
                || (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "HANYE-Q55") && MatchPrefix(smartIDs, 0x05, 0x09, 0x0C, 0xA4, 0xA5, 0xA6, 0xA7))
                || MatchPrefix(smartIDs, 0x05, 0x09, 0x0C, 0xA7, 0xA8, 0xA9);
        }

        /// <summary>
        /// Determines whether Micron.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsMicron(string model, string combined, string firmware, List<byte> smartIDs)
        {
            if (MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0xAA, 0xAB, 0xAC, 0xAD, 0xAE, 0xB5, 0xB7))
            {
                return true;
            }

            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "P600")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "C600")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "M6-")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "M600")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "P500")

                //Workaround for Maxiotek C500
                || (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "C500")
                 && firmware.IndexOf("H", StringComparison.OrdinalIgnoreCase) != 0)
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "M5-")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "M500")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "P400")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "C400")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "M4-")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "M400")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "P300")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "C300")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "M3-")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "M300")
                || (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "CT") && combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SSD"))
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "CRUCIAL")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MTFD");
        }

        /// <summary>
        /// Determines whether Micron MU02.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsMicronMU02(string model, string combined)
        {
            return model.ContainsAny(StringComparison.OrdinalIgnoreCase, "MU02") || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "MICRON MU02");
        }

        /// <summary>
        /// Determines whether Micron MU03.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsMicronMU03(string model, string combined, string firmware)
        {
            // MU03-compatible firmware spans Micron and Crucial retail/OEM model formats. Exclude
            // explicit MU01 firmware even when the generic MTFD prefix matches.
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON_M600")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON_M550")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON_M510")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON_M500")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON_1300")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON_1100")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON M600")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON M550")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON M510")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON M500")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON 1300")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MICRON 1100")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MTFDDA")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "M500SSD")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "MX500SSD")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "MX300SSD")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "MX200SSD")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "MX100SSD")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "BX500SSD")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "BX300SSD")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "BX200SSD")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "BX100SSD")
                || (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MTFD") && !firmware.ContainsAny(StringComparison.OrdinalIgnoreCase, "MU01"))
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "MICRON M600")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "MICRON M550");
        }

        /// <summary>
        /// Determines whether mtron.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsMtron(string model, List<byte> smartIDs)
        {
            return (smartIDs.Count == 1 && GetIDAt(smartIDs, 0) == 0xBB)
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "MTRON");
        }

        /// <summary>
        /// Determines whether OCZ.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsOcz(string model, string combined, List<byte> smartIDs)
        {
            //OCZ-TRION100
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "OCZ-TRION")

                //OCZ-PETROL
                //OCZ-OCTANE S2
                //OCZ-VERTEX 4
                || MatchPrefix(smartIDs, 0x01, 0x03, 0x04, 0x05, 0x09, 0x0C, 0xE8, 0xE9)
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "OCZ")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "OCZ");
        }

        /// <summary>
        /// Determines whether OCZ vector.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsOczVector(string model, string combined, List<byte> smartIDs)
        {
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "RADEON R7")

                //PANASONIC RP-SSB240GAK
                || MatchPrefix(smartIDs, 0x05, 0x09, 0x0C, 0xAB, 0xAE, 0xC3, 0xC4, 0xC5, 0xC6)
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "PANASONIC RP-SSB")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "OCZ VECTOR")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "VECTOR");
        }

        /// <summary>
        /// Determines whether phison.
        /// </summary>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsPhison(List<byte> smartIDs)
        {
            //0xC2 = with Temperature Sensor
            return MatchPrefix(smartIDs, 0x01, 0x09, 0x0C, 0xA8, 0xAA, 0xAD, 0xC0, 0xC2, 0xDA, 0xE7, 0xF1)
                || MatchPrefix(smartIDs, 0x01, 0x09, 0x0C, 0xA8, 0xAA, 0xAD, 0xC0, 0xDA, 0xE7, 0xF1);
        }

        /// <summary>
        /// Determines whether Plextor.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsPlextor(string model, string combined, List<byte> smartIDs)
        {
            return MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0xB1, 0xB2, 0xB5, 0xB6)

                //CFD's SSD
                //LITEON CV6-CQ
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "PLEXTOR")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "LITEON")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "CV6-CQ")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "CSSD-S6T128NM3PQ")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "CSSD-S6T256NM3PQ")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "PLEXTOR");
        }

        /// <summary>
        /// Determines whether Realtek.
        /// </summary>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsRealtek(List<byte> smartIDs)
        {
            return MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0xA1, 0xA2, 0xA3, 0xA4, 0xA6, 0xA7);
        }

        /// <summary>
        /// Determines whether recadata.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsRecadata(string model, string combined)
        {
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "RECADATA") || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "RECADATA");
        }

        /// <summary>
        /// Resolves Kingston.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>The resolved Kingston value.</returns>
        private static SmartAttributeProfile ResolveKingston(string model, string combined)
        {
            // Reject non-Kingston devices before applying the shorter family identifiers below;
            // those tokens can otherwise occur in unrelated OEM model strings.
            if (!combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "KINGSTON") && !model.ContainsAny(StringComparison.OrdinalIgnoreCase, "KINGSTON"))
            {
                return SmartAttributeProfile.Unknown;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "KC600"))
            {
                return SmartAttributeProfile.KingstonKC600;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "DC500"))
            {
                return SmartAttributeProfile.KingstonDC500;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SA400"))
            {
                return SmartAttributeProfile.KingstonSA400;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SUV400") || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SUV500"))
            {
                return SmartAttributeProfile.KingstonSuv;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SM2280")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SEDC400")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SKC310")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SHSS")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SUV300")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SKC400"))
            {
                return SmartAttributeProfile.Kingston;
            }

            return SmartAttributeProfile.Kingston;
        }

        /// <summary>
        /// Resolves SanDisk.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>The resolved SanDisk value.</returns>
        private static SmartAttributeProfile ResolveSanDisk(string model, string combined, List<byte> smartIDs)
        {
            if (!model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SanDisk")
             && !model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SD Ultra")
             && !model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SDLF1")
             && !combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SANDISK")
             && !combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SDLF1"))
            {
                return SmartAttributeProfile.Unknown;
            }

            if ((model.ContainsAny(StringComparison.OrdinalIgnoreCase, "X600") && model.ContainsAny(StringComparison.OrdinalIgnoreCase, "2280"))
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "X400")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "X300")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "X110")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SD5"))
            {
                return GetIDAt(smartIDs, 2) == 0xAF || GetIDAt(smartIDs, 3) == 0xAF
                     ? SmartAttributeProfile.SanDiskDell
                     : SmartAttributeProfile.SanDiskGb;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "Z400"))
            {
                return SmartAttributeProfile.SanDiskDell;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "1006")) //HP OEM
            {
                return model.ContainsAny(StringComparison.OrdinalIgnoreCase, "8U")
                     ? SmartAttributeProfile.SanDiskHPVenus
                     : SmartAttributeProfile.SanDiskHP;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "G1001")) //Lenovo OEM
            {
                if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "6S") || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "7S") || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "8U"))
                {
                    return SmartAttributeProfile.SanDiskLenovoHelenVenus;
                }

                if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SD9SB"))
                {
                    return SmartAttributeProfile.SanDiskGb;
                }

                return SmartAttributeProfile.SanDiskLenovo;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "G1012")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "Z400s 2.5")) //Dell OEM
            {
                return SmartAttributeProfile.SanDiskDell;
            }

            //CloudSpeed ECO Gen II Eco SSD
            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SDLF1CRR-")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SDLF1DAR-")

                //CloudSpeed ECO Gen II Ultra SSD
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SDLF1CRM-")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SDLF1DAM-"))
            {
                return SmartAttributeProfile.SanDiskCloud;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SSD P4")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "iSSD P4")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SDSSDP")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SDSSDRC")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SSD U100")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SSD U110")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SSD i100")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SSD i110")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "pSSD"))
            {
                return SmartAttributeProfile.SanDisk;
            }

            return SmartAttributeProfile.SanDiskGb;
        }

        /// <summary>
        /// Resolves the Seagate SMART attribute profile.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>The resolved seagate value.</returns>
        private static SmartAttributeProfile ResolveSeagate(string model, string combined, List<byte> smartIDs)
        {
            // Known attribute sequences are more reliable than branding and therefore take
            // precedence over model-name heuristics.
            if (MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0x64, 0x66, 0x67, 0xAA, 0xAB, 0xAC, 0xAD, 0xAE, 0xB1, 0xB7, 0xBB))
            {
                return SmartAttributeProfile.SeagateIronWolf;
            }

            if (MatchPrefix(smartIDs, 0x01, 0x09, 0x0C, 0x10, 0x11, 0xA8, 0xAA, 0xAD, 0xAE, 0xB1, 0xC0, 0xC2, 0xDA, 0xE7, 0xE8, 0xE9, 0xEB, 0xF1, 0xF2))
            {
                return SmartAttributeProfile.Seagate;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "BarraCuda") || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "BARRACUDA"))
            {
                return SmartAttributeProfile.SeagateBarraCuda;
            }

            if (model.ContainsAny(StringComparison.OrdinalIgnoreCase, "IronWolf") || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "IRONWOLF"))
            {
                return SmartAttributeProfile.SeagateIronWolf;
            }

            if (LooksLikeSsdModel(model, combined)
             && (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "Seagate")
              || (model.IndexOf("STT", StringComparison.OrdinalIgnoreCase) != 0
               && model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ST"))
              || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "ZA")
              || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SEAGATE")))
            {
                // Exclude STT-prefixed third-party models while retaining Seagate's ST and ZA
                // SSD naming schemes.
                return SmartAttributeProfile.Seagate;
            }

            return SmartAttributeProfile.Unknown;
        }

        /// <summary>
        /// Determines whether SandForce.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSandForce(string model, string combined, List<byte> smartIDs)
        {
            return MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0x0D, 0x64, 0xAA)
                || MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0xAB, 0xAC)

                //TOSHIBA + SandForce
                || MatchPrefix(smartIDs, 0x01, 0x02, 0x03, 0x05, 0x07, 0x08, 0x09, 0x0A, 0x0C, 0xA7, 0xA8, 0xA9, 0xAA, 0xAD, 0xAF, 0xB1)
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SANDFORCE")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SandForce");
        }

        /// <summary>
        /// Determines whether Samsung.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSamsung(string model, string combined, List<byte> smartIDs)
        {
            return MatchPrefix(smartIDs, 0x05, 0x09, 0x0C, 0xAA, 0xAB, 0xAC, 0xAD, 0xAE, 0xB2, 0xB4)
                || MatchPrefix(smartIDs, 0x09, 0x0C, 0xB2, 0xB3, 0xB4)
                || MatchPrefix(smartIDs, 0x09, 0x0C, 0xB1, 0xB2, 0xB3, 0xB4, 0xB7)
                || MatchPrefix(smartIDs, 0x09, 0x0C, 0xAF, 0xB0, 0xB1, 0xB2, 0xB3, 0xB4)
                || MatchPrefix(smartIDs, 0x05, 0x09, 0x0C, 0xB1, 0xB3, 0xB5, 0xB6)
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "MZ-")
                || (LooksLikeSsdModel(model, combined) && combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SAMSUNG"));
        }

        /// <summary>
        /// Determines whether scy.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsScy(string model)
        {
            return model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "SCY");
        }

        /// <summary>
        /// Determines whether silicon motion.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSiliconMotion(string model, string combined, List<byte> smartIDs)
        {
            return MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0xA0, 0xA1, 0xA3, 0xA4, 0xA5, 0xA6, 0xA7, 0xA8, 0xA9, 0xAF, 0xB0, 0xB1, 0xB2, 0xB5, 0xB6, 0xC0)

                //ADATA SX950
                || MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0xA0, 0xA1, 0xA3, 0xA4, 0xA5, 0xA6, 0xA7, 0x94, 0x95, 0x96, 0x97, 0xA9, 0xB1, 0xB5, 0xB6, 0xBB)
                || MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0x94, 0x95, 0x96, 0x97, 0x9F, 0xA0, 0xA1)
                || MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0xA0, 0xA1, 0xA3, 0xA4, 0xA5, 0xA6, 0xA7)
                || MatchPrefix(smartIDs, 0x01, 0x05, 0x09, 0x0C, 0xA0, 0xA1, 0xA3, 0x94, 0x95, 0x96, 0x97)
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "ADATA SX950")
                || (LooksLikeSsdModel(model, combined) && combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SILICON MOTION"));
        }

        /// <summary>
        /// Determines whether silicon motion cvc.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSiliconMotionCvc(string model, string combined)
        {
            return model.ContainsAny(StringComparison.OrdinalIgnoreCase, "CVC-") || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "CVC-");
        }

        /// <summary>
        /// Determines whether sk hynix.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSkHynix(string model, string combined)
        {
            return combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SK HYNIX")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SKHYNIX")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "HFS")
                || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "SHG")
                || (LooksLikeSsdModel(model, combined) && combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "HYNIX"));
        }

        /// <summary>
        /// Determines whether SSSTC.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSsstc(string model, string combined)
        {
            return model.ContainsAny(StringComparison.OrdinalIgnoreCase, "CV8-")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "CVB-")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "ER2-")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SSSTC");
        }

        /// <summary>
        /// Determines whether Toshiba.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsToshiba(string model, string combined)
        {
            return model.ContainsAny(StringComparison.OrdinalIgnoreCase, "THNSNC")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "THNSNJ")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "THNSNK")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "KSG60")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "TL100")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "TR150")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "TR200")
                || (LooksLikeSsdModel(model, combined) && combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "TOSHIBA"));
        }

        /// <summary>
        /// Determines whether wdc.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsWdc(string model, string combined)
        {
            if (model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "WDS")
             || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "WDC ")
             || model.StartsWithAny(StringComparison.OrdinalIgnoreCase, "WD ")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SA530")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "WD BLUE")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "WD GREEN")
             || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "WD RED")
             || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "WD SSD"))
            {
                return true;
            }

            return LooksLikeSsdModel(model, combined)
                && combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "WESTERN DIGITAL");
        }

        /// <summary>
        /// Determines whether ymtc.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsYmtc(string model, string combined)
        {
            return model.ContainsAny(StringComparison.OrdinalIgnoreCase, "ZHITAI") || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "YMTC");
        }

        /// <summary>
        /// Processes looks like SSD model for the SMART attribute profile component.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="combined">The combined used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool LooksLikeSsdModel(string model, string combined)
        {
            // Cover well-known consumer model prefixes whose firmware omits an explicit "SSD" product marker.
            return IsGeneralSsdModel(model, combined)
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "MZ-")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "NVME")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SATA SSD")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SOLID STATE")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "TRION")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "VECTOR")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "KC600")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "DC500")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SA400")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SUV400")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SUV500")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "BX500")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "MX500")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "TL100")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "TR150")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "TR200")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SC311")
                || model.ContainsAny(StringComparison.OrdinalIgnoreCase, "SC401")
                || combined.ContainsAny(StringComparison.OrdinalIgnoreCase, "SSD");
        }

        /// <summary>
        /// Processes match prefix for the SMART attribute profile component.
        /// </summary>
        /// <param name="smartIDs">The SMART IDs used by the operation.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool MatchPrefix(List<byte> smartIDs, params byte[] prefix)
        {
            if (smartIDs == null || prefix == null || smartIDs.Count < prefix.Length)
            {
                return false;
            }

            for (int i = 0; i < prefix.Length; ++i)
            {
                if (smartIDs[i] != prefix[i])
                {
                    return false;
                }
            }

            return true;
        }

        #endregion
    }
}
