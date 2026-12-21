// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Reporting
{
    /// <summary>
    /// Controls supplemental diagnostics and execution identities in a hardware report.
    /// </summary>
    public sealed class HardwareReportOptions
    {
        #region Properties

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

        #region Internal

        /// <summary>
        /// Copies the configured report fields and diagnostic options.
        /// </summary>
        /// <returns>A copy of the current options.</returns>
        internal HardwareReportOptions Clone()
        {
            return (HardwareReportOptions)MemberwiseClone();
        }

        #endregion
    }
}
