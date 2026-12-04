// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel system management structure type values.
    /// </summary>
    internal enum IntelSystemManagementStructureType : uint
    {
        /// <summary>
        /// Identifies the PCI properties Intel system management structure type option.
        /// </summary>
        PciProperties         = 0x2,

        /// <summary>
        /// Identifies the engine properties Intel system management structure type option.
        /// </summary>
        EngineProperties      = 0x5,

        /// <summary>
        /// Identifies the fan properties Intel system management structure type option.
        /// </summary>
        FanProperties         = 0x7,

        /// <summary>
        /// Identifies the firmware properties Intel system management structure type option.
        /// </summary>
        FirmwareProperties    = 0x8,

        /// <summary>
        /// Identifies the frequency properties Intel system management structure type option.
        /// </summary>
        FrequencyProperties   = 0x9,

        /// <summary>
        /// Identifies the power supply properties Intel system management structure type option.
        /// </summary>
        PowerSupplyProperties = 0xE,

        /// <summary>
        /// Identifies the temperature properties Intel system management structure type option.
        /// </summary>
        TemperatureProperties = 0x14,

        /// <summary>
        /// Identifies the device state Intel system management structure type option.
        /// </summary>
        DeviceState           = 0x15,

        /// <summary>
        /// Identifies the PCI state Intel system management structure type option.
        /// </summary>
        PciState              = 0x17,

        /// <summary>
        /// Identifies the frequency state Intel system management structure type option.
        /// </summary>
        FrequencyState        = 0x1B,

        /// <summary>
        /// Identifies the memory state Intel system management structure type option.
        /// </summary>
        MemoryState           = 0x1E,

        /// <summary>
        /// Identifies the power supply state Intel system management structure type option.
        /// </summary>
        PowerSupplyState      = 0x1F,
    }
}
