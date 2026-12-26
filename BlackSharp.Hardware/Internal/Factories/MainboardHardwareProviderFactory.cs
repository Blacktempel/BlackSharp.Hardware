// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="MainboardHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class MainboardHardwareProviderFactory(MainboardHardwareProviderOptions options)
        : IHardwareProviderFactory<MainboardHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly MainboardHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public MainboardHardwareProvider CreateProvider(DriverDevice driver)
        {
            return driver == null
                 ? new MainboardHardwareProvider(_options)
                 : new MainboardHardwareProvider(driver, _options);
        }

        #endregion
    }
}
