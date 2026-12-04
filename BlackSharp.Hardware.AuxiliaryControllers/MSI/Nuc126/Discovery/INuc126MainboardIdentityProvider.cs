// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Discovery
{
    /// <summary>
    /// Defines the contract for nuc 126 mainboard identity operations.
    /// </summary>
    public interface INuc126MainboardIdentityProvider
    {
        #region Public

        /// <summary>
        /// Retrieves identity.
        /// </summary>
        /// <returns>The requested identity.</returns>
        Nuc126MainboardIdentity GetIdentity();

        #endregion
    }
}
