// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.PowerMonitor.Models;
using BlackSharp.Hardware.PowerMonitor.Provider;

namespace BlackSharp.Hardware.PowerMonitor.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of power monitor hardware change contract.
    /// </summary>
    [TestClass]
    public sealed class PowerMonitorHardwareChangeContractTests
    {
        #region Public

        /// <summary>
        /// Verifies that the provider supports typed events and periodic rediscovery.
        /// </summary>
        [TestMethod]
        public void ProviderSupportsTypedEventsAndPeriodicRediscovery()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareChangeNotifier<PowerMonitorHardware>)
                .IsAssignableFrom(typeof(PowerMonitorHardwareProvider)));
            Assert.IsTrue(typeof(IHardwareRediscoveryNotifier ).IsAssignableFrom(typeof(PowerMonitorHardwareProvider)));

            Assert.IsTrue(typeof(IPeriodicHardwareRediscoveryProvider)
                .IsAssignableFrom(typeof(PowerMonitorHardwareProvider)));
        }

        /// <summary>
        /// Verifies that periodic rediscovery works when device discovery is disabled.
        /// </summary>
        [TestMethod]
        public void RediscoverHardware_WithDeviceDiscoveryDisabled_ReturnsNoHardware()
        {
            // Arrange
            var options = new PowerMonitorHardwareProviderOptions
            {
                IncludeHIDDevices    = false,
                IncludeSerialDevices = false,
            };

            var enumerator = new PowerMonitorTestDeviceEnumerator();

            using var provider = new PowerMonitorHardwareProvider(options, enumerator, enumerator);

            // Act
            var hardware = provider.RediscoverHardware();

            // Assert
            Assert.IsNotNull(hardware);

            Assert.IsEmpty(hardware);
        }

        #endregion
    }
}
