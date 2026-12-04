// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines commands supported by the Thermal Grizzly WireView serial protocol.
    /// </summary>
    internal enum WireViewCommand : byte
    {
        /// <summary>
        /// Requests the device welcome message.
        /// </summary>
        Welcome            = 0,

        /// <summary>
        /// Requests the vendor and product identification record.
        /// </summary>
        ReadVendorData     = 1,

        /// <summary>
        /// Requests the device's unique identifier.
        /// </summary>
        ReadUniqueID       = 2,

        /// <summary>
        /// Requests the device information record.
        /// </summary>
        ReadDeviceData     = 3,

        /// <summary>
        /// Requests the current telemetry frame.
        /// </summary>
        ReadSensorValues   = 4,

        /// <summary>
        /// Requests the current configuration record.
        /// </summary>
        ReadConfiguration  = 5,

        /// <summary>
        /// Writes a configuration record to the device.
        /// </summary>
        WriteConfiguration = 6,
    }
}
