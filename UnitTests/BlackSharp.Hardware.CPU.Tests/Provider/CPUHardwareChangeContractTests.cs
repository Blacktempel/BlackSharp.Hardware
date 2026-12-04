// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.CPU.Provider;

namespace BlackSharp.Hardware.CPU.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of CPU hardware change contract.
    /// </summary>
    [TestClass]
    public sealed class CPUHardwareChangeContractTests
    {
        #region Public

        /// <summary>
        /// Verifies that the provider reports CPU changes through typed events.
        /// </summary>
        [TestMethod]
        public void ProviderSupportsTypedEventsWithoutPeriodicRediscovery()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareChangeNotifier<CPUHardware> ).IsAssignableFrom(typeof(CPUHardwareProvider)));

            Assert.IsFalse(typeof(IPeriodicHardwareRediscoveryProvider ).IsAssignableFrom(typeof(CPUHardwareProvider)));
        }

        #endregion
    }
}
