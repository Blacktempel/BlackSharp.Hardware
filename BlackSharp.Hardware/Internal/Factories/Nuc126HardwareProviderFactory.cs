// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Provider;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="Nuc126HardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class Nuc126HardwareProviderFactory(Nuc126HardwareProviderOptions options)
        : IHardwareProviderFactory<Nuc126HardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly Nuc126HardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public Nuc126HardwareProvider CreateProvider(DriverDevice driver)
        {
            return new Nuc126HardwareProvider(_options);
        }

        #endregion
    }
}
