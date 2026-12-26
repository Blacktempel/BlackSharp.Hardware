// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="CoolerHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class CoolerHardwareProviderFactory(CoolerHardwareProviderOptions options)
        : IHardwareProviderFactory<CoolerHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly CoolerHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public CoolerHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new CoolerHardwareProvider(_options);
        }

        #endregion
    }
}
