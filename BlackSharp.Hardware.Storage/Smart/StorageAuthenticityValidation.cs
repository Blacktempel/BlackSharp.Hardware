// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Stores the identity evidence collected by a read-only storage authenticity check.
    /// </summary>
    public sealed class StorageAuthenticityValidation
    {
        #region Constructor

        /// <summary>
        /// Records the compared fields and any recognized model and firmware signature.
        /// </summary>
        /// <param name="reportedSerial">The serial from a standard drive identity command.</param>
        /// <param name="farmSerial">The serial from the current Seagate FARM log.</param>
        /// <param name="reportedFirmware">The firmware revision from a standard drive identity command.</param>
        /// <param name="farmFirmware">The firmware revision from the current Seagate FARM log.</param>
        /// <param name="controllerVendorID">The physical PCI controller vendor ID.</param>
        /// <param name="expectedControllerVendorID">The PCI vendor ID documented for the reported retail model.</param>
        /// <param name="knownFirmware">Whether the model and revision match a documented counterfeit sample.</param>
        /// <param name="firmwareSignatureChecked">Whether the firmware was compared with a documented counterfeit signature.</param>
        internal StorageAuthenticityValidation(
            string  reportedSerial             = null,
            string  farmSerial                 = null,
            string  reportedFirmware           = null,
            string  farmFirmware               = null,
            ushort? controllerVendorID         = null,
            ushort? expectedControllerVendorID = null,
            bool knownFirmware = false,
            bool firmwareSignatureChecked = false)
        {
            ReportedSerial             = reportedSerial;
            FarmSerial                 = farmSerial;
            ReportedFirmware           = reportedFirmware;
            FarmFirmware               = farmFirmware;
            ControllerVendorID         = controllerVendorID;
            ExpectedControllerVendorID = expectedControllerVendorID;
            HasKnownFirmware           = knownFirmware;
            FirmwareSignatureChecked   = firmwareSignatureChecked || knownFirmware;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the serial number reported by a standard identity command, if available.
        /// </summary>
        public string ReportedSerial { get; }

        /// <summary>
        /// Gets the serial number reported by the current Seagate FARM log, if available.
        /// </summary>
        public string FarmSerial { get; }

        /// <summary>
        /// Gets the firmware revision reported by a standard identity command, if available.
        /// </summary>
        public string ReportedFirmware { get; }

        /// <summary>
        /// Gets the firmware revision reported by the current Seagate FARM log, if available.
        /// </summary>
        public string FarmFirmware { get; }

        /// <summary>
        /// Gets the vendor ID reported by the physical PCI controller, if available.
        /// </summary>
        public ushort? ControllerVendorID { get; }

        /// <summary>
        /// Gets the expected PCI vendor ID for the reported retail model, if available.
        /// </summary>
        public ushort? ExpectedControllerVendorID { get; }

        /// <summary>
        /// Gets whether the exact model and firmware revision match a documented counterfeit sample.
        /// </summary>
        public bool HasKnownFirmware { get; }

        /// <summary>
        /// Gets whether the firmware was compared with a documented counterfeit signature.
        /// </summary>
        private bool FirmwareSignatureChecked { get; }

        /// <summary>
        /// Gets whether comparable serial numbers or firmware revisions disagree.
        /// </summary>
        public bool HasIdentityMismatch => HasMismatch(ReportedSerial, FarmSerial)
                                        || HasMismatch(ReportedFirmware, FarmFirmware);

        /// <summary>
        /// Gets whether the physical and expected PCI vendor IDs disagree.
        /// </summary>
        public bool HasControllerMismatch => ControllerVendorID.HasValue
                                          && ExpectedControllerVendorID.HasValue
                                          && ControllerVendorID != ExpectedControllerVendorID;

        /// <summary>
        /// Gets whether any supported identity comparison or signature check was possible.
        /// </summary>
        public bool CanCompare => AreComparable(ReportedSerial, FarmSerial)
                               || AreComparable(ReportedFirmware, FarmFirmware)
                               || (ControllerVendorID.HasValue && ExpectedControllerVendorID.HasValue)
                               || FirmwareSignatureChecked;

        /// <summary>
        /// Gets the status of the strongest observed finding.
        /// </summary>
        public StorageAuthenticityStatus Status
        {
            get
            {
                if (HasKnownFirmware)
                {
                    return StorageAuthenticityStatus.KnownFirmware;
                }

                if (HasIdentityMismatch)
                {
                    return StorageAuthenticityStatus.IdentityMismatch;
                }

                if (HasControllerMismatch)
                {
                    return StorageAuthenticityStatus.ControllerMismatch;
                }

                return CanCompare ? StorageAuthenticityStatus.NoDiscrepancy : StorageAuthenticityStatus.Unavailable;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Checks whether both identity fields are present and have the same length.
        /// </summary>
        /// <param name="reported">The standard identity value.</param>
        /// <param name="reference">The FARM identity value.</param>
        /// <returns>Whether the fields can be compared without treating a shorter value as a conflict.</returns>
        private static bool AreComparable(string reported, string reference)
        {
            return !string.IsNullOrEmpty(reported) && !string.IsNullOrEmpty(reference) && reported.Length == reference.Length;
        }

        /// <summary>
        /// Compares two complete identity fields, ignoring letter case.
        /// </summary>
        /// <param name="reported">The standard identity value.</param>
        /// <param name="reference">The FARM identity value.</param>
        /// <returns>Whether the fields are comparable and disagree.</returns>
        private static bool HasMismatch(string reported, string reference)
        {
            return AreComparable(reported, reference) && !string.Equals(reported, reference, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
