// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.ACPI.Provider;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="ACPIHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class ACPIHardwareProviderFactory(ACPIHardwareProviderOptions options)
        : IHardwareProviderFactory<ACPIHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly ACPIHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public ACPIHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new ACPIHardwareProvider(driver, _options);
        }

        #endregion
    }
}
