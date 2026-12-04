// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Battery.Hardware;
using BlackSharp.Hardware.Battery.Provider;

namespace BlackSharp.Hardware.Battery.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of battery hardware change contract.
    /// </summary>
    [TestClass]
    public sealed class BatteryHardwareChangeContractTests
    {
        #region Public

        /// <summary>
        /// Verifies that provider supports typed events and periodic rediscovery.
        /// </summary>
        [TestMethod]
        public void ProviderSupportsTypedEventsAndPeriodicRediscovery()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareChangeNotifier<BatteryHardware>)
                .IsAssignableFrom(typeof(BatteryHardwareProvider)));
            Assert.IsTrue(typeof(IPeriodicHardwareRediscoveryProvider)
                .IsAssignableFrom(typeof(BatteryHardwareProvider)));
        }

        #endregion
    }
}
