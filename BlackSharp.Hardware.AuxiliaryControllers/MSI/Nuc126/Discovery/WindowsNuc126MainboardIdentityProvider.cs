// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Reader;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Discovery
{
    /// <summary>
    /// Provides Windows nuc 126 mainboard identity services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class WindowsNuc126MainboardIdentityProvider : INuc126MainboardIdentityProvider
    {
        #region Public

        /// <inheritdoc/>
        public Nuc126MainboardIdentity GetIdentity()
        {
            var baseboard = WindowsSMBIOSReader.Instance.GetSMBIOSData().PrimaryBaseboard;

            return baseboard == null
                 ? new Nuc126MainboardIdentity(string.Empty, string.Empty)
                 : new Nuc126MainboardIdentity(baseboard.Manufacturer, baseboard.ProductName);
        }

        #endregion
    }
}
