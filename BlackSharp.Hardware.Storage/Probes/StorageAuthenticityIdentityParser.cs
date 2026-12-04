// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Compares drive identity data with Seagate FARM fields and documented counterfeit signatures.
    /// </summary>
    internal static class StorageAuthenticityIdentityParser
    {
        #region Fields

        /// <summary>
        /// The exact retail model string reported by a documented counterfeit 870 EVO sample.
        /// </summary>
        internal const string KnownCounterfeitAtaModel = "Samsung SSD 870 EVO 500G";

        /// <summary>
        /// The firmware revision reported by that counterfeit sample.
        /// </summary>
        private const string KnownCounterfeitAtaFirmware = "W0201A0";

        #endregion

        #region Internal

        /// <summary>
        /// Looks for the exact model and firmware revision reported by a documented counterfeit sample.
        /// </summary>
        /// <param name="identify">The ATA IDENTIFY DEVICE response.</param>
        /// <returns>The checked firmware revision, or <see langword="null"/> when the model or revision could not be verified.</returns>
        internal static StorageAuthenticityValidation CheckAtaFirmware(byte[] identify)
        {
            if (identify == null || identify.Length != AtaProtocolConstants.SectorSize)
            {
                return null;
            }

            // A revision by itself does not identify a counterfeit; match the recorded model and capacity variant.
            var model    = AtaStringDecoder.ReadIdentifyModel(identify);
            var firmware = NormalizeFirmware(AtaStringDecoder.ReadIdentifyFirmware(identify));

            if (!string.Equals(model, KnownCounterfeitAtaModel, StringComparison.OrdinalIgnoreCase) || firmware == null)
            {
                return null;
            }

            bool knownFirmware = string.Equals(firmware, KnownCounterfeitAtaFirmware, StringComparison.OrdinalIgnoreCase);

            return new StorageAuthenticityValidation(
                reportedFirmware: firmware,
                knownFirmware: knownFirmware,
                firmwareSignatureChecked: true);
        }

        /// <summary>
        /// Reads serial and firmware comparisons for a SATA drive.
        /// </summary>
        /// <param name="identify">The ATA IDENTIFY DEVICE response, if available.</param>
        /// <param name="farm">The FARM drive information sector from the current log.</param>
        /// <returns>The observed identity fields, or <see langword="null"/> if the log has no usable identity.</returns>
        internal static StorageAuthenticityValidation CompareAta(byte[] identify, byte[] farm)
        {
            var identity     = StorageUsageLogParser.ReadAtaFarmIdentity(farm);
            var farmSerial   = NormalizeSerial(identity.Serial);
            var farmFirmware = NormalizeFirmware(identity.Firmware);

            if (farmSerial == null && farmFirmware == null)
            {
                return null;
            }

            if (identify == null || identify.Length != AtaProtocolConstants.SectorSize)
            {
                return new StorageAuthenticityValidation(
                    farmSerial: farmSerial,
                    farmFirmware: farmFirmware);
            }

            return new StorageAuthenticityValidation(
                NormalizeSerial(AtaStringDecoder.ReadIdentifySerial(identify)),
                farmSerial,
                NormalizeFirmware(AtaStringDecoder.ReadIdentifyFirmware(identify)),
                farmFirmware);
        }

        /// <summary>
        /// Reads serial and firmware comparisons for a SAS drive.
        /// </summary>
        /// <param name="inquiry">The standard SCSI INQUIRY response, if available.</param>
        /// <param name="serialPage">The SCSI Unit Serial Number VPD response, if available.</param>
        /// <param name="farm">The current SAS FARM log response.</param>
        /// <returns>The observed identity fields, or <see langword="null"/> if the log has no usable identity.</returns>
        internal static StorageAuthenticityValidation CompareScsi(byte[] inquiry, byte[] serialPage, byte[] farm)
        {
            var identity     = StorageUsageLogParser.ReadScsiFarmIdentity(farm);
            var farmSerial   = NormalizeSerial(identity.Serial);
            var farmFirmware = NormalizeFirmware(identity.Firmware);

            if (farmSerial == null && farmFirmware == null)
            {
                return null;
            }

            var serial   = NormalizeSerial(ScsiInquiryProbe.ReadUnitSerial(serialPage, true));
            var firmware = NormalizeFirmware(ScsiInquiryProbe.ReadProductRevision(inquiry, true));

            return new StorageAuthenticityValidation(serial, farmSerial, firmware, farmFirmware);
        }

        #endregion

        #region Private

        /// <summary>
        /// Accepts complete eight-character Seagate serial numbers.
        /// </summary>
        /// <param name="value">The drive or FARM serial number.</param>
        /// <returns>The padded value trimmed, or <see langword="null"/> for incomplete and placeholder values.</returns>
        private static string NormalizeSerial(string value)
        {
            var identity = NormalizeIdentity(value);
            return identity?.Length == StorageUsageLogParser.FarmIdentityLength ? identity : null;
        }

        /// <summary>
        /// Accepts four- to eight-character firmware revisions.
        /// </summary>
        /// <param name="value">The drive or FARM firmware revision.</param>
        /// <returns>The padded value trimmed, or <see langword="null"/> for incomplete and placeholder values.</returns>
        private static string NormalizeFirmware(string value)
        {
            var identity = NormalizeIdentity(value);

            if (identity == null || identity.Length < 4 || identity.Length > StorageUsageLogParser.FarmIdentityLength)
            {
                return null;
            }

            return identity;
        }

        /// <summary>
        /// Rejects non-ASCII, placeholder and non-alphanumeric drive identity fields.
        /// </summary>
        /// <param name="value">The padded identity field.</param>
        /// <returns>The normalized value when it is usable.</returns>
        private static string NormalizeIdentity(string value)
        {
            var identity = value?.Trim(' ', '\0');

            if (string.IsNullOrEmpty(identity)
             || string.Equals(identity, "UNKNOWN" , StringComparison.OrdinalIgnoreCase)
             || string.Equals(identity, "NONE"    , StringComparison.OrdinalIgnoreCase)
             || string.Equals(identity, "12345678", StringComparison.Ordinal))
            {
                return null;
            }

            bool varied = false;

            // Validate the complete field and detect uniform placeholder strings.
            foreach (char character in identity)
            {
                if ((character < '0' || character > '9')
                 && (character < 'A' || character > 'Z')
                 && (character < 'a' || character > 'z'))
                {
                    return null;
                }

                varied |= character != identity[0];
            }

            return varied ? identity : null;
        }

        #endregion
    }
}
