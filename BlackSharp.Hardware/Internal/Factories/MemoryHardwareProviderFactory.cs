// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Memory.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="MemoryHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class MemoryHardwareProviderFactory(MemoryHardwareProviderOptions options)
        : IHardwareProviderFactory<MemoryHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly MemoryHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public MemoryHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new MemoryHardwareProvider(driver, _options);
        }

        #endregion
    }
}
