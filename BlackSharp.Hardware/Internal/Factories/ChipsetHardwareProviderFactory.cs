// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Chipset.Provider;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="ChipsetHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class ChipsetHardwareProviderFactory(ChipsetHardwareProviderOptions options)
        : IHardwareProviderFactory<ChipsetHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly ChipsetHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public ChipsetHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new ChipsetHardwareProvider(driver, _options);
        }

        #endregion
    }
}
