// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.IO.Ports;

namespace BlackSharp.Hardware.Cooler.Protocols.Asetek
{
    /// <summary>
    /// Enumerates Asetek USB endpoints and creates native-backed cooler instances.
    /// </summary>
    internal sealed class AsetekHydroDiscovery : IAsetekHydroDiscovery
    {
        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<USBDeviceInfo> GetDevices()
        {
            return USBDeviceStream.GetDevices(AsetekHydroDevice.IsSupported);
        }

        /// <inheritdoc/>
        public AsetekHydroDevice CreateDevice(USBDeviceInfo device, CoolerHardwareProviderOptions options)
        {
            AsetekHydroDevice.TryCreate(device, options, out var cooler);

            return cooler;
        }

        #endregion
    }
}
