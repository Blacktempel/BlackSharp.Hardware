// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Provider;

namespace BlackSharp.Hardware.Memory.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of memory hardware change contract.
    /// </summary>
    [TestClass]
    public sealed class MemoryHardwareChangeContractTests
    {
        #region Public

        /// <summary>
        /// Verifies that providers expose expected rediscovery contracts.
        /// </summary>
        [TestMethod]
        public void ProvidersExposeExpectedRediscoveryContracts()
        {
            // Act and assert
            AssertProviderContract<MemoryHardware, MemoryHardwareProvider>(true);
            AssertProviderContract<SystemMemoryHardware, SystemMemoryHardwareProvider>(false);
            AssertProviderContract<MemoryControllerHardware, MemoryControllerHardwareProvider>(false);
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts the hardware-change contract implemented by the provider.
        /// </summary>
        /// <typeparam name="THardware">The hardware type.</typeparam>
        /// <typeparam name="TProvider">The provider type.</typeparam>
        /// <param name="supportsPeriodicRediscovery">The supports periodic rediscovery used by the operation.</param>
        private static void AssertProviderContract<THardware, TProvider>(bool supportsPeriodicRediscovery)
            where THardware : class, IHardware
        {
            Assert.IsTrue(typeof(IHardwareChangeNotifier<THardware> ).IsAssignableFrom(typeof(TProvider)));
            Assert.AreEqual(
                supportsPeriodicRediscovery,
                typeof(IPeriodicHardwareRediscoveryProvider).IsAssignableFrom(typeof(TProvider)));
        }

        #endregion
    }
}
