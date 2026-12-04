// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Enums
{
    /// <summary>
    /// Defines the supported PSU protocol values.
    /// </summary>
    public enum PSUProtocol
    {
        /// <summary>
        /// Indicates that the PSU protocol value could not be determined.
        /// </summary>
        Unknown               = 0,

        /// <summary>
        /// Identifies the Corsair R mi HID PSU protocol option.
        /// </summary>
        CorsairRMiHID         = 1,

        /// <summary>
        /// Identifies the thermaltake DPSHID PSU protocol option.
        /// </summary>
        ThermaltakeDPSHID     = 2,

        /// <summary>
        /// Identifies the enermax HID PSU protocol option.
        /// </summary>
        EnermaxHID            = 3,

        /// <summary>
        /// Identifies the GIGABYTE HID PSU protocol option.
        /// </summary>
        GigabyteHID           = 4,

        /// <summary>
        /// Identifies the MSIHID PSU protocol option.
        /// </summary>
        MSIHID                = 5,

        /// <summary>
        /// Identifies the cooler master HID PSU protocol option.
        /// </summary>
        CoolerMasterHID       = 6,

        /// <summary>
        /// Identifies the cooler master XHID PSU protocol option.
        /// </summary>
        CoolerMasterXHID      = 7,

        /// <summary>
        /// Identifies the high speed serial PSU protocol option.
        /// </summary>
        HighSpeedSerial       = 8,

        /// <summary>
        /// Identifies the Corsair link HID PSU protocol option.
        /// </summary>
        CorsairLinkHID        = 9,

        /// <summary>
        /// Identifies the Corsair link USB xpress PSU protocol option.
        /// </summary>
        CorsairLinkUSBXpress  = 10,

        /// <summary>
        /// Identifies the Cooler Master XG Plus read-only HID protocol.
        /// </summary>
        CoolerMasterXGPlusHID = 11,
    }
}
