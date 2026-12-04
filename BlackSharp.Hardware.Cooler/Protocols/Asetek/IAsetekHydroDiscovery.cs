// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.IO.Ports;

namespace BlackSharp.Hardware.Cooler.Protocols.Asetek
{
    /// <summary>
    /// Supplies USB candidates plus the corresponding Asetek cooler instances.
    /// </summary>
    internal interface IAsetekHydroDiscovery
    {
        /// <summary>
        /// Gets the Asetek USB candidates to inspect.
        /// </summary>
        /// <returns>The USB endpoint descriptors.</returns>
        IReadOnlyList<USBDeviceInfo> GetDevices();

        /// <summary>
        /// Creates a cooler for a USB endpoint.
        /// </summary>
        /// <param name="device">The USB endpoint descriptor.</param>
        /// <param name="options">The cooler discovery settings.</param>
        /// <returns>The cooler, or <see langword="null"/> for a rejected endpoint.</returns>
        AsetekHydroDevice CreateDevice(USBDeviceInfo device, CoolerHardwareProviderOptions options);
    }
}
