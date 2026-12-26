// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Memory.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="H13SRABmcSpdProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class H13SRABmcSpdProviderFactory(MemoryHardwareProviderOptions options)
        : IHardwareProviderFactory<H13SRABmcSpdProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly MemoryHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public H13SRABmcSpdProvider CreateProvider(DriverDevice driver)
        {
            return new H13SRABmcSpdProvider(driver, _options);
        }

        #endregion
    }
}
