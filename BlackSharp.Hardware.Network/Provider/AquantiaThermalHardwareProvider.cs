// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Network.Models;

namespace BlackSharp.Hardware.Network.Provider
{
    /// <summary>
    /// Discovers Atlantic-2 network-controller thermal telemetry.
    /// </summary>
    public sealed class AquantiaThermalHardwareProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Creates a provider backed by the read-only native driver request.
        /// </summary>
        /// <param name="driver">The open hardware driver.</param>
        public AquantiaThermalHardwareProvider(DriverDevice driver)
        {
            _driver = driver ?? throw new ArgumentNullException(nameof(driver));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Maximum number of adapter indices queried during discovery.
        /// </summary>
        private const uint MaximumAdapterCount = 8;

        /// <summary>
        /// Reads PCI identities and firmware temperatures.
        /// </summary>
        private readonly DriverDevice _driver;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            var hardware = new List<IHardware>();

            // Enumerate all supported PCI IDs, even if the network link is down.
            for (uint index = 0; index < MaximumAdapterCount; ++index)
            {
                // The native driver enumerates only supported PCI IDs, without requiring an active network link.
                if (!_driver.TryReadAquantiaTemperature(index, out var reading, out _))
                {
                    continue;
                }

                hardware.Add(new AquantiaHardware(_driver, reading));
            }

            return hardware;
        }

        #endregion
    }
}
