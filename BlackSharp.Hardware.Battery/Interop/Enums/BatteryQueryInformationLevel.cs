// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Battery.Interop.Enums
{
    /// <summary>
    /// Defines the supported battery query information level values.
    /// </summary>
    internal enum BatteryQueryInformationLevel
    {
        /// <summary>
        /// Identifies the battery information battery query information level option.
        /// </summary>
        BatteryInformation            = 0,

        /// <summary>
        /// Identifies the battery granularity information battery query information level option.
        /// </summary>
        BatteryGranularityInformation = 1,

        /// <summary>
        /// Identifies the battery temperature battery query information level option.
        /// </summary>
        BatteryTemperature            = 2,

        /// <summary>
        /// Identifies the battery estimated time battery query information level option.
        /// </summary>
        BatteryEstimatedTime          = 3,

        /// <summary>
        /// Identifies the battery device name battery query information level option.
        /// </summary>
        BatteryDeviceName             = 4,

        /// <summary>
        /// Identifies the battery manufacture date battery query information level option.
        /// </summary>
        BatteryManufactureDate        = 5,

        /// <summary>
        /// Identifies the battery manufacture name battery query information level option.
        /// </summary>
        BatteryManufactureName        = 6,

        /// <summary>
        /// Identifies the battery unique ID battery query information level option.
        /// </summary>
        BatteryUniqueID               = 7,

        /// <summary>
        /// Identifies the battery serial number battery query information level option.
        /// </summary>
        BatterySerialNumber           = 8,
    }
}
