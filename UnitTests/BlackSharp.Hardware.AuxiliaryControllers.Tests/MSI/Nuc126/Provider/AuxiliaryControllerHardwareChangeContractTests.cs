// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Discovery;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Provider;

namespace BlackSharp.Hardware.AuxiliaryControllers.Tests.MSI.Nuc126.Provider
{
    /// <summary>
    /// Verifies the behavior of auxiliary controller hardware change contract.
    /// </summary>
    [TestClass]
    public sealed class AuxiliaryControllerHardwareChangeContractTests
    {
        #region Public

        /// <summary>
        /// Verifies that the provider reports hardware changes through typed events.
        /// </summary>
        [TestMethod]
        public void ProviderSupportsTypedEventsWithoutPeriodicRediscovery()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareChangeNotifier<Nuc126Hardware>)
                .IsAssignableFrom(typeof(Nuc126HardwareProvider)));
            Assert.IsTrue(typeof(IHardwareRediscoveryNotifier ).IsAssignableFrom(typeof(Nuc126HardwareProvider)));

            Assert.IsFalse(typeof(IPeriodicHardwareRediscoveryProvider)
                .IsAssignableFrom(typeof(Nuc126HardwareProvider)));
        }

        /// <summary>
        /// Verifies that Linux identity provider implements the mainboard identity contract.
        /// </summary>
        [TestMethod]
        public void LinuxIdentityProviderImplementsMainboardIdentityContract()
        {
            // Act and assert
            Assert.IsTrue(typeof(INuc126MainboardIdentityProvider)
                .IsAssignableFrom(typeof(LinuxNuc126MainboardIdentityProvider)));
        }

        #endregion
    }
}
