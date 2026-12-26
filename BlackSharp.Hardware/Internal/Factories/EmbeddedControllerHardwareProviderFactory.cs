// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="EmbeddedControllerHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class EmbeddedControllerHardwareProviderFactory(EmbeddedControllerHardwareProviderOptions options)
        : IHardwareProviderFactory<EmbeddedControllerHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly EmbeddedControllerHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public EmbeddedControllerHardwareProvider CreateProvider(DriverDevice driver)
        {
            return driver == null
                 ? new EmbeddedControllerHardwareProvider(_options)
                 : new EmbeddedControllerHardwareProvider(driver, _options);
        }

        #endregion
    }
}
