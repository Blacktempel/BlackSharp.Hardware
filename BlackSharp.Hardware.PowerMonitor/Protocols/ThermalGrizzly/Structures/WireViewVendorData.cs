// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures
{
    /// <summary>
    /// Represents the vendor-identification record returned by a WireView device.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct WireViewVendorData
    {
        /// <summary>
        /// Contains the protocol vendor identifier.
        /// </summary>
        public byte VendorID;

        /// <summary>
        /// Contains the reported WireView product identifier.
        /// </summary>
        public WireViewProduct ProductID;

        /// <summary>
        /// Contains the device firmware version.
        /// </summary>
        public byte FirmwareVersion;
    }
}
