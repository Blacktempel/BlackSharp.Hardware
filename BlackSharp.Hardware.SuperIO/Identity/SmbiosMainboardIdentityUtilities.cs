// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Reader;

namespace BlackSharp.Hardware.SuperIO.Identity
{
    /// <summary>
    /// Provides reusable operations for SMBIOS mainboard identity.
    /// </summary>
    internal static class SmbiosMainboardIdentityUtilities
    {
        #region Internal

        /// <summary>
        /// Retrieves mainboard identity.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        /// <returns>The requested mainboard identity.</returns>
        internal static MainboardIdentity GetMainboardIdentity(ISMBIOSReader reader)
        {
            var baseboard = reader?.GetSMBIOSData()?.PrimaryBaseboard;

            if (baseboard == null)
            {
                return MainboardIdentity.Empty;
            }

            return new MainboardIdentity(
                baseboard.Manufacturer.Trim(),
                baseboard.ProductName .Trim(),
                baseboard.Version     .Trim(),
                baseboard.SerialNumber.Trim());
        }

        #endregion
    }
}
