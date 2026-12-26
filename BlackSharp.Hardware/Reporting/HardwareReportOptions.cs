// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.Reporting
{
    /// <summary>
    /// Controls supplemental diagnostics and execution identities in a hardware report.
    /// </summary>
    public sealed class HardwareReportOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the hardware categories to include.
        /// A null selection includes every category. An empty selection excludes all hardware.
        /// </summary>
        public HardwareType[] HardwareTypes { get; set; }

        /// <summary>
        /// Gets or sets whether to collect SMBIOS diagnostics and include SMBIOS hardware.
        /// </summary>
        public bool IncludeSMBIOSData { get; set; }

        /// <summary>
        /// Gets or sets whether to query the driver for SMBus diagnostic inventory.
        /// </summary>
        public bool IncludeSMBusDiagnostics { get; set; }

        /// <summary>
        /// Gets or sets whether to include the computer name in execution details, network paths and Windows event fields.
        /// </summary>
        public bool IncludeComputerName { get; set; }

        /// <summary>
        /// Gets or sets whether to include user names in execution details, user profile paths and Windows event fields.
        /// </summary>
        public bool IncludeUserName { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Masks the local computer name or user identity according to the report options.
        /// </summary>
        /// <param name="text">The report text to filter.</param>
        /// <returns>The text with the requested identities preserved.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is null.</exception>
        public string MaskIdentities(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (IncludeComputerName && IncludeUserName)
            {
                return text;
            }

            return HardwareReportPrivacy.MaskIdentities(
                text,
                IncludeComputerName ? null : Environment.MachineName,
                IncludeUserName     ? null : Environment.UserName,
                IncludeUserName     ? null : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        }

        #endregion

        #region Internal

        /// <summary>
        /// Checks whether the report includes a hardware category.
        /// </summary>
        /// <param name="type">The category to check.</param>
        /// <returns>True when the category is selected.</returns>
        internal bool Includes(HardwareType type)
        {
            return HardwareTypes == null || Array.IndexOf(HardwareTypes, type) >= 0;
        }


        /// <summary>
        /// Copies the configured report fields and diagnostic options.
        /// </summary>
        /// <returns>A copy of the current options.</returns>
        internal HardwareReportOptions Clone()
        {
            var clone = (HardwareReportOptions)MemberwiseClone();

            clone.HardwareTypes = HardwareTypes?.ToArray();

            return clone;
        }

        #endregion
    }
}
