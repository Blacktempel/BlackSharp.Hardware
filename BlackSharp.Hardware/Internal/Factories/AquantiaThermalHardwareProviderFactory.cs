// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Network.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="AquantiaThermalHardwareProvider"/>.
    /// </summary>
    internal sealed class AquantiaThermalHardwareProviderFactory
        : IHardwareProviderFactory<AquantiaThermalHardwareProvider>
    {
        #region Public

        /// <inheritdoc/>
        public AquantiaThermalHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new AquantiaThermalHardwareProvider(driver);
        }

        #endregion
    }
}
