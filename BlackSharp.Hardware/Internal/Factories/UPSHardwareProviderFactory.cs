// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.UPS.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="UPSHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class UPSHardwareProviderFactory(UPSHardwareProviderOptions options)
        : IHardwareProviderFactory<UPSHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly UPSHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public UPSHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new UPSHardwareProvider(_options);
        }

        #endregion
    }
}
