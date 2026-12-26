// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.CPU.Provider;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="CPUHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class CPUHardwareProviderFactory(CPUHardwareProviderOptions options)
        : IHardwareProviderFactory<CPUHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly CPUHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public CPUHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new CPUHardwareProvider(driver, _options);
        }

        #endregion
    }
}
