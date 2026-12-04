// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Protocols.Asetek;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.IO.Ports;

namespace BlackSharp.Hardware.Cooler.Tests.TestInfrastructure
{
    /// <summary>
    /// Supplies Asetek endpoint fixtures whose transport cannot be opened.
    /// </summary>
    internal sealed class ScriptedAsetekHydroDiscovery : IAsetekHydroDiscovery, IAsetekHydroTransportFactory
    {
        #region Properties

        /// <summary>
        /// Gets or sets the endpoint fixtures returned by enumeration.
        /// </summary>
        public IReadOnlyList<USBDeviceInfo> Devices { get; set; }

        /// <summary>
        /// Gets or sets whether enumeration simulates a failure.
        /// </summary>
        public bool ThrowOnEnumeration { get; set; }

        /// <summary>
        /// Gets the count of simulated transport-open attempts.
        /// </summary>
        public int TransportOpenCount { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<USBDeviceInfo> GetDevices()
        {
            if (ThrowOnEnumeration)
            {
                throw new IOException("USB enumeration failed.");
            }

            return Devices;
        }

        /// <inheritdoc/>
        public AsetekHydroDevice CreateDevice(USBDeviceInfo device, CoolerHardwareProviderOptions options)
        {
            return device == null
                 ? null
                 : AsetekHydroDevice.Create(options, device, null, this);
        }

        /// <inheritdoc/>
        public IAsetekHydroTransport Open(USBDeviceInfo device, bool usesProProtocol, int timeoutMilliseconds)
        {
            ++TransportOpenCount;

            throw new IOException("USB transport is unavailable.");
        }

        #endregion
    }
}
