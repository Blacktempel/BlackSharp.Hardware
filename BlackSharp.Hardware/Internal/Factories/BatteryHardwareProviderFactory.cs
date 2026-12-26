// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Battery.Provider;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="BatteryHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class BatteryHardwareProviderFactory(BatteryHardwareProviderOptions options)
        : IHardwareProviderFactory<BatteryHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly BatteryHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public BatteryHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new BatteryHardwareProvider(_options);
        }

        #endregion
    }
}
