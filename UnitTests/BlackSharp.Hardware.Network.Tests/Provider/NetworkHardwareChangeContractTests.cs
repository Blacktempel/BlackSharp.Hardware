// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Network.Models;
using BlackSharp.Hardware.Network.Provider;

namespace BlackSharp.Hardware.Network.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of network hardware change contract.
    /// </summary>
    [TestClass]
    public sealed class NetworkHardwareChangeContractTests
    {
        #region Public

        /// <summary>
        /// Verifies that the provider reports network changes through typed events.
        /// </summary>
        [TestMethod]
        public void ProviderSupportsChangeEventsWithoutPeriodicRediscovery()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareProvider ).IsAssignableFrom(typeof(NetworkHardwareProvider)));
            Assert.IsTrue(typeof(IHardwareRediscoveryNotifier ).IsAssignableFrom(typeof(NetworkHardwareProvider)));
            Assert.IsTrue(typeof(IHardwareChangeNotifier<NetworkHardware>)
                .IsAssignableFrom(typeof(NetworkHardwareProvider)));

            Assert.IsFalse(typeof(IPeriodicHardwareRediscoveryProvider)
                .IsAssignableFrom(typeof(NetworkHardwareProvider)));
        }

        #endregion
    }
}
