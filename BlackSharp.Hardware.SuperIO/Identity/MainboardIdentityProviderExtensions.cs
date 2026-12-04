// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.SuperIO.Provider.SuperIOHardwareProvider>;

namespace BlackSharp.Hardware.SuperIO.Identity
{
    /// <summary>
    /// Provides guarded mainboard-identity access for optional platform providers.
    /// </summary>
    public static class MainboardIdentityProviderExtensions
    {
        #region Public

        /// <summary>
        /// Reads the mainboard identity and returns an empty identity when the provider is absent or fails.
        /// </summary>
        /// <param name="provider">The identity provider.</param>
        /// <returns>The reported identity or <see cref="MainboardIdentity.Empty"/>.</returns>
        public static MainboardIdentity GetMainboardIdentityOrEmpty(this IMainboardIdentityProvider provider)
        {
            if (provider == null)
            {
                return MainboardIdentity.Empty;
            }

            try
            {
                return provider.GetMainboardIdentity() ?? MainboardIdentity.Empty;
            }
            catch (Exception ex)
            {
                HardwareLog.Warn(
                    $"Failed to read mainboard identity from '{provider.GetType().Name}'. " +
                    $"Exception={ex.GetType().Name}: {ex.FullExceptionString()}");

                return MainboardIdentity.Empty;
            }
        }

        #endregion
    }
}
