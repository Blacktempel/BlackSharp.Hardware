// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.PowerMonitor.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="PowerMonitorHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class PowerMonitorHardwareProviderFactory(PowerMonitorHardwareProviderOptions options)
        : IHardwareProviderFactory<PowerMonitorHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly PowerMonitorHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public PowerMonitorHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new PowerMonitorHardwareProvider(_options);
        }

        #endregion
    }
}
