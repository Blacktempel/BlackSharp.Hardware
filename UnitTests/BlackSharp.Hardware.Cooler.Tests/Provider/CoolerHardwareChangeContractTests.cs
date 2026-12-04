// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Cooler.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of cooler hardware change contract.
    /// </summary>
    [TestClass]
    public sealed class CoolerHardwareChangeContractTests
    {
        #region Public

        /// <summary>
        /// Verifies that the provider reports cooler changes through typed events.
        /// </summary>
        [TestMethod]
        public void ProviderSupportsTypedEventsWithoutPeriodicRediscovery()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareChangeNotifier<CoolerHardware>)
                .IsAssignableFrom(typeof(CoolerHardwareProvider)));
            Assert.IsTrue(typeof(IHardwareRediscoveryNotifier ).IsAssignableFrom(typeof(CoolerHardwareProvider)));

            Assert.IsFalse(typeof(IPeriodicHardwareRediscoveryProvider)
                .IsAssignableFrom(typeof(CoolerHardwareProvider)));
        }

        /// <summary>
        /// Verifies that supports HID discovery uses expected platforms.
        /// </summary>
        [TestMethod]
        public void SupportsHIDDiscovery_UsesExpectedPlatforms()
        {
            // Act and assert
            Assert.IsTrue(CoolerHardwareProvider.SupportsHIDDiscovery(OSPlatform.Windows));
            Assert.IsTrue(CoolerHardwareProvider.SupportsHIDDiscovery(OSPlatform.Linux  ));

            Assert.IsFalse(CoolerHardwareProvider.SupportsHIDDiscovery(OSPlatform.OSX  ));
        }

        /// <summary>
        /// Verifies that direct Asetek USB discovery is limited to Linux.
        /// </summary>
        [TestMethod]
        public void SupportsAsetekUSBDiscovery_UsesExpectedPlatforms()
        {
            // Act and assert
            Assert.IsTrue(CoolerHardwareProvider.SupportsAsetekUSBDiscovery(OSPlatform.Linux));

            Assert.IsFalse(CoolerHardwareProvider.SupportsAsetekUSBDiscovery(OSPlatform.Windows));
            Assert.IsFalse(CoolerHardwareProvider.SupportsAsetekUSBDiscovery(OSPlatform.OSX    ));
        }

        /// <summary>
        /// Verifies that supports serial discovery uses expected platforms.
        /// </summary>
        [TestMethod]
        public void SupportsSerialDiscovery_UsesExpectedPlatforms()
        {
            // Act and assert
            Assert.IsTrue(CoolerHardwareProvider.SupportsSerialDiscovery(OSPlatform.Windows));
            Assert.IsTrue(CoolerHardwareProvider.SupportsSerialDiscovery(OSPlatform.Linux  ));

            Assert.IsFalse(CoolerHardwareProvider.SupportsSerialDiscovery(OSPlatform.OSX    ));
        }

        #endregion
    }
}
