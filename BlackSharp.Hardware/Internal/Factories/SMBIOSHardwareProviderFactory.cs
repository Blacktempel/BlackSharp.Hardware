// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.SMBIOS.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="SMBIOSHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class SMBIOSHardwareProviderFactory(SMBIOSHardwareProviderOptions options)
        : IHardwareProviderFactory<SMBIOSHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly SMBIOSHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public SMBIOSHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new SMBIOSHardwareProvider(_options);
        }

        #endregion
    }
}
