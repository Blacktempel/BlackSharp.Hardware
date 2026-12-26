// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Storage.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="StorageHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class StorageHardwareProviderFactory(StorageHardwareProviderOptions options)
        : IHardwareProviderFactory<StorageHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly StorageHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public StorageHardwareProvider CreateProvider(DriverDevice driver)
        {
            return driver == null
                 ? new StorageHardwareProvider(_options)
                 : new StorageHardwareProvider(driver, _options);
        }

        #endregion
    }
}
