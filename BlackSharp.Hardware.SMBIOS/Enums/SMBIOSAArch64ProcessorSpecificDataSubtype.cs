// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SMBIOS.Enums
{
    /// <summary>
    /// Defines the AArch64 processor-specific data subtype values.
    /// </summary>
    public enum SMBIOSAArch64ProcessorSpecificDataSubtype : byte
    {
        /// <summary>
        /// Identifies standardized AArch64 architecture data.
        /// </summary>
        ArchitectureData   = 0x00,

        /// <summary>
        /// Identifies processor-vendor-specific data.
        /// </summary>
        VendorSpecificData = 0x01,
    }
}
