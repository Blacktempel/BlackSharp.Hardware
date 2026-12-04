// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.Identity
{
    /// <summary>
    /// Defines the contract for mainboard identity operations.
    /// </summary>
    public interface IMainboardIdentityProvider
    {
        #region Public

        /// <summary>
        /// Retrieves mainboard identity.
        /// </summary>
        /// <returns>The requested mainboard identity.</returns>
        MainboardIdentity GetMainboardIdentity();

        #endregion
    }
}
