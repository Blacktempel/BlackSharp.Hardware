// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Display.Provider;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="DisplayHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class DisplayHardwareProviderFactory(DisplayHardwareProviderOptions options)
        : IHardwareProviderFactory<DisplayHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly DisplayHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public DisplayHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new DisplayHardwareProvider(_options);
        }

        #endregion
    }
}
