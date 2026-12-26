// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.PSU.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="PSUHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class PSUHardwareProviderFactory(PSUHardwareProviderOptions options)
        : IHardwareProviderFactory<PSUHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly PSUHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public PSUHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new PSUHardwareProvider(_options);
        }

        #endregion
    }
}
