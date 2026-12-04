// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Enums
{
    /// <summary>
    /// Defines the supported hardware type values.
    /// </summary>
    public enum HardwareType
    {
        /// <summary>
        /// Indicates that the hardware type value could not be determined.
        /// </summary>
        Unknown             = 0,

        /// <summary>
        /// Identifies ACPI thermal-zone hardware.
        /// </summary>
        ACPI                = 1,

        /// <summary>
        /// Identifies the auxiliary controller hardware type option.
        /// </summary>
        AuxiliaryController = 2,

        /// <summary>
        /// Identifies the battery hardware type option.
        /// </summary>
        Battery             = 3,

        /// <summary>
        /// Identifies independent chipset telemetry.
        /// </summary>
        Chipset             = 4,

        /// <summary>
        /// Identifies the cooling hardware type option.
        /// </summary>
        Cooling             = 5,

        /// <summary>
        /// Identifies the CPU hardware type option.
        /// </summary>
        CPU                 = 6,

        /// <summary>
        /// Identifies the display hardware type option.
        /// </summary>
        Display             = 7,

        /// <summary>
        /// Identifies the embedded controller hardware type option.
        /// </summary>
        EmbeddedController  = 8,

        /// <summary>
        /// Identifies the firmware hardware type option.
        /// </summary>
        Firmware            = 9,

        /// <summary>
        /// Identifies the GPU hardware type option.
        /// </summary>
        GPU                 = 10,

        /// <summary>
        /// Identifies the memory hardware type option.
        /// </summary>
        Memory              = 11,

        /// <summary>
        /// Identifies the network hardware type option.
        /// </summary>
        Network             = 12,

        /// <summary>
        /// Identifies the power monitor hardware type option.
        /// </summary>
        PowerMonitor        = 13,

        /// <summary>
        /// Identifies the PSU hardware type option.
        /// </summary>
        PSU                 = 14,

        /// <summary>
        /// Identifies the storage hardware type option.
        /// </summary>
        Storage             = 15,

        /// <summary>
        /// Identifies the super I/O hardware type option.
        /// </summary>
        SuperIO             = 16,

        /// <summary>
        /// Identifies an uninterruptible power supply.
        /// </summary>
        UPS                 = 17,

        /// <summary>
        /// Identifies the other hardware type option.
        /// </summary>
        Other               = 255,
    }
}
