// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.PSU.Models;
using BlackSharp.Hardware.PSU.Provider;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PSU.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of PSU hardware change contract.
    /// </summary>
    [TestClass]
    public sealed class PSUHardwareChangeContractTests
    {
        #region Public

        /// <summary>
        /// Verifies that the provider reports PSU changes through typed events.
        /// </summary>
        [TestMethod]
        public void ProviderSupportsTypedEventsWithoutPeriodicRediscovery()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareChangeNotifier<PSUHardware> ).IsAssignableFrom(typeof(PSUHardwareProvider)));
            Assert.IsTrue(typeof(IHardwareRediscoveryNotifier ).IsAssignableFrom(typeof(PSUHardwareProvider)));

            Assert.IsFalse(typeof(IPeriodicHardwareRediscoveryProvider ).IsAssignableFrom(typeof(PSUHardwareProvider)));
        }

        /// <summary>
        /// Verifies that supports serial discovery uses expected platforms.
        /// </summary>
        [TestMethod]
        public void SupportsSerialDiscovery_UsesExpectedPlatforms()
        {
            // Act and assert
            Assert.IsTrue(PSUHardwareProvider.SupportsSerialDiscovery(OSPlatform.Windows));
            Assert.IsTrue(PSUHardwareProvider.SupportsSerialDiscovery(OSPlatform.Linux  ));

            Assert.IsFalse(PSUHardwareProvider.SupportsSerialDiscovery(OSPlatform.OSX  ));
        }

        /// <summary>
        /// Verifies that supports USB xpress discovery uses expected platforms.
        /// </summary>
        [TestMethod]
        public void SupportsUSBXpressDiscovery_UsesExpectedPlatforms()
        {
            // Act and assert
            Assert.IsTrue(PSUHardwareProvider.SupportsUSBXpressDiscovery(OSPlatform.Windows));
            Assert.IsTrue(PSUHardwareProvider.SupportsUSBXpressDiscovery(OSPlatform.Linux  ));

            Assert.IsFalse(PSUHardwareProvider.SupportsUSBXpressDiscovery(OSPlatform.OSX  ));
        }

        #endregion
    }
}
