// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.SuperIO.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="SuperIOHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class SuperIOHardwareProviderFactory(SuperIOHardwareProviderOptions options)
        : IHardwareProviderFactory<SuperIOHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly SuperIOHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public SuperIOHardwareProvider CreateProvider(DriverDevice driver)
        {
            return driver == null
                 ? new SuperIOHardwareProvider(_options)
                 : new SuperIOHardwareProvider(driver, _options);
        }

        #endregion
    }
}
