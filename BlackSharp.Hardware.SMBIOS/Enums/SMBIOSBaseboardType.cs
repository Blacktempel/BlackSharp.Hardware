// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SMBIOS.Enums
{
    /// <summary>
    /// Defines the supported SMBIOS baseboard type values.
    /// </summary>
    public enum SMBIOSBaseboardType : byte
    {
        /// <summary>
        /// Indicates that the SMBIOS baseboard type value could not be determined.
        /// </summary>
        Unknown                = 1,

        /// <summary>
        /// Identifies the other SMBIOS baseboard type option.
        /// </summary>
        Other                  = 2,

        /// <summary>
        /// Identifies the server blade SMBIOS baseboard type option.
        /// </summary>
        ServerBlade            = 3,

        /// <summary>
        /// Identifies the connectivity switch SMBIOS baseboard type option.
        /// </summary>
        ConnectivitySwitch     = 4,

        /// <summary>
        /// Identifies the system management module SMBIOS baseboard type option.
        /// </summary>
        SystemManagementModule = 5,

        /// <summary>
        /// Identifies the processor module SMBIOS baseboard type option.
        /// </summary>
        ProcessorModule        = 6,

        /// <summary>
        /// Identifies the I/O module SMBIOS baseboard type option.
        /// </summary>
        IOModule               = 7,

        /// <summary>
        /// Identifies the memory module SMBIOS baseboard type option.
        /// </summary>
        MemoryModule           = 8,

        /// <summary>
        /// Identifies the daughter board SMBIOS baseboard type option.
        /// </summary>
        DaughterBoard          = 9,

        /// <summary>
        /// Identifies the motherboard SMBIOS baseboard type option.
        /// </summary>
        Motherboard            = 10,

        /// <summary>
        /// Identifies the processor memory module SMBIOS baseboard type option.
        /// </summary>
        ProcessorMemoryModule  = 11,

        /// <summary>
        /// Identifies the processor I/O module SMBIOS baseboard type option.
        /// </summary>
        ProcessorIOModule      = 12,

        /// <summary>
        /// Identifies the interconnect board SMBIOS baseboard type option.
        /// </summary>
        InterconnectBoard      = 13,
    }
}
