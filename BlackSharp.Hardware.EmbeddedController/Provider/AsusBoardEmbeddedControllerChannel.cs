// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Identifies the independently available EC channels in an ASUS board profile.
    /// </summary>
    [Flags]
    internal enum AsusBoardEmbeddedControllerChannel : uint
    {
        /// <summary>
        /// Chipset temperature.
        /// </summary>
        Chipset        = 1 << 0,

        /// <summary>
        /// CPU temperature.
        /// </summary>
        CPU            = 1 << 1,

        /// <summary>
        /// CPU package temperature.
        /// </summary>
        CPUPackage     = 1 << 2,

        /// <summary>
        /// Motherboard temperature.
        /// </summary>
        Motherboard    = 1 << 3,

        /// <summary>
        /// Voltage-regulator temperature.
        /// </summary>
        VRM            = 1 << 4,

        /// <summary>
        /// Primary external thermistor.
        /// </summary>
        TSensor        = 1 << 5,

        /// <summary>
        /// Alternate external thermistor address.
        /// </summary>
        TSensorAlt     = 1 << 6,

        /// <summary>
        /// Second external thermistor.
        /// </summary>
        TSensor2       = 1 << 7,

        /// <summary>
        /// Optional CPU fan speed.
        /// </summary>
        CPUOptionalFan = 1 << 8,

        /// <summary>
        /// VRM heat-sink fan speed.
        /// </summary>
        VRMFan         = 1 << 9,

        /// <summary>
        /// Chipset fan speed.
        /// </summary>
        ChipsetFan     = 1 << 10,

        /// <summary>
        /// Water-pump speed.
        /// </summary>
        WaterPump      = 1 << 11,

        /// <summary>
        /// Cooling-water flow rate.
        /// </summary>
        WaterFlow      = 1 << 12,

        /// <summary>
        /// CPU current.
        /// </summary>
        CPUCurrent     = 1 << 13,

        /// <summary>
        /// CPU core voltage.
        /// </summary>
        CPUVoltage     = 1 << 14,

        /// <summary>
        /// Cooling-water inlet temperature.
        /// </summary>
        WaterIn        = 1 << 15,

        /// <summary>
        /// Cooling-water outlet temperature.
        /// </summary>
        WaterOut       = 1 << 16,

        /// <summary>
        /// Water-block inlet temperature.
        /// </summary>
        WaterBlockIn   = 1 << 17,
    }
}
