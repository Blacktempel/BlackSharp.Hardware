// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.GPU.Provider;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="GPUHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class GPUHardwareProviderFactory(GPUHardwareProviderOptions options)
        : IHardwareProviderFactory<GPUHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly GPUHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPUHardwareProvider CreateProvider(DriverDevice driver)
        {
            return driver == null
                 ? new GPUHardwareProvider(_options)
                 : new GPUHardwareProvider(driver, _options);
        }

        #endregion
    }
}
