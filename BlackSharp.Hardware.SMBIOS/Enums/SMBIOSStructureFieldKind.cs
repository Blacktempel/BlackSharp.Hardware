// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SMBIOS.Enums
{
    /// <summary>
    /// Defines the supported SMBIOS structure field kind values.
    /// </summary>
    public enum SMBIOSStructureFieldKind
    {
        /// <summary>
        /// Indicates that the SMBIOS structure field kind value could not be determined.
        /// </summary>
        Unknown     = 0,

        /// <summary>
        /// Identifies the byte SMBIOS structure field kind option.
        /// </summary>
        Byte        = 1,

        /// <summary>
        /// Identifies the word SMBIOS structure field kind option.
        /// </summary>
        Word        = 2,

        /// <summary>
        /// Identifies the D word SMBIOS structure field kind option.
        /// </summary>
        DWord       = 3,

        /// <summary>
        /// Identifies the Q word SMBIOS structure field kind option.
        /// </summary>
        QWord       = 4,

        /// <summary>
        /// Identifies the string SMBIOS structure field kind option.
        /// </summary>
        String      = 5,

        /// <summary>
        /// Identifies the bytes SMBIOS structure field kind option.
        /// </summary>
        Bytes       = 6,

        /// <summary>
        /// Identifies the handle SMBIOS structure field kind option.
        /// </summary>
        Handle      = 7,

        /// <summary>
        /// Identifies the identifier SMBIOS structure field kind option.
        /// </summary>
        Identifier  = 8,

        /// <summary>
        /// Identifies the enumeration SMBIOS structure field kind option.
        /// </summary>
        Enumeration = 9,

        /// <summary>
        /// Identifies the flags SMBIOS structure field kind option.
        /// </summary>
        Flags       = 10,

        /// <summary>
        /// Identifies the UUID SMBIOS structure field kind option.
        /// </summary>
        UUID        = 11,
    }
}
