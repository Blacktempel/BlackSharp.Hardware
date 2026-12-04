// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.GPU.Hardware;
using BlackSharp.Hardware.GPU.Provider;

namespace BlackSharp.Hardware.GPU.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of GPU hardware change contract.
    /// </summary>
    [TestClass]
    public sealed class GPUHardwareChangeContractTests
    {
        #region Public

        /// <summary>
        /// Verifies that provider supports typed events and periodic rediscovery.
        /// </summary>
        [TestMethod]
        public void ProviderSupportsTypedEventsAndPeriodicRediscovery()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareChangeNotifier<GPUHardware> ).IsAssignableFrom(typeof(GPUHardwareProvider)));
            Assert.IsTrue(typeof(IPeriodicHardwareRediscoveryProvider ).IsAssignableFrom(typeof(GPUHardwareProvider)));
        }

        #endregion
    }
}
