// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Interfaces
{
    /// <summary>
    /// Creates hardware providers for monitor initialization.
    /// </summary>
    /// <typeparam name="TProvider">The concrete provider type.</typeparam>
    public interface IHardwareProviderFactory<out TProvider>
        where TProvider : class, IHardwareProvider
    {
        #region Public

        /// <summary>
        /// Creates a provider for the current monitor.
        /// </summary>
        /// <param name="driver">The available driver.
        /// Null indicates that the provider does not use a driver or that the optional driver is unavailable.</param>
        /// <returns>A new provider instance.</returns>
        TProvider CreateProvider(DriverDevice driver);

        #endregion
    }
}
