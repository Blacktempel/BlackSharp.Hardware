// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Interop
{
    /// <summary>
    /// Supplies USBXpress endpoints for discovery.
    /// </summary>
    internal interface IUSBXpressDeviceEnumerator
    {
        /// <summary>
        /// Gets the USBXpress endpoint descriptors to inspect.
        /// </summary>
        /// <returns>The available USBXpress endpoints.</returns>
        IReadOnlyList<USBXpressDeviceInfo> GetDevices();
    }
}
