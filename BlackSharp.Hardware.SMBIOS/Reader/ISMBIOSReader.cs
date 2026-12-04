// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Models;

namespace BlackSharp.Hardware.SMBIOS.Reader
{
    /// <summary>
    /// Defines the contract for SMBIOS operations.
    /// </summary>
    public interface ISMBIOSReader
    {
        #region Properties

        /// <summary>
        /// Gets the version.
        /// </summary>
        SMBIOSVersion Version { get; }

        #endregion

        #region Public

        /// <summary>
        /// Retrieves SMBIOS data.
        /// </summary>
        /// <returns>The requested SMBIOS data.</returns>
        SMBIOSData GetSMBIOSData();

        /// <summary>
        /// Processes refresh for the SMBIOS component.
        /// </summary>
        /// <returns>The value produced by refresh.</returns>
        SMBIOSData Refresh();

        #endregion
    }
}
