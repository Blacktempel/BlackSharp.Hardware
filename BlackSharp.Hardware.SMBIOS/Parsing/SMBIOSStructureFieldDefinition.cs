// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Localization;
using BlackSharp.Hardware.SMBIOS.Models;

namespace BlackSharp.Hardware.SMBIOS.Parsing
{
    /// <summary>
    /// Provides the SMBIOS structure field definition implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class SMBIOSStructureFieldDefinition
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSStructureFieldDefinition"/> class.
        /// </summary>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        public SMBIOSStructureFieldDefinition(
            byte structureType,
            int offset,
            int length,
            SMBIOSFieldNameKey nameKey,
            SMBIOSStructureFieldKind fieldKind,
            SMBIOSVersion minimumVersion)
        {
            StructureType  = structureType;
            Offset         = offset;
            Length         = length;
            NameKey        = nameKey;
            FieldKind      = fieldKind;
            MinimumVersion = minimumVersion;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the field kind.
        /// </summary>
        public SMBIOSStructureFieldKind FieldKind      { get; }

        /// <summary>
        /// Gets the length.
        /// </summary>
        public int                      Length         { get; }

        /// <summary>
        /// Gets the minimum version.
        /// </summary>
        public SMBIOSVersion            MinimumVersion { get; }

        /// <summary>
        /// Gets the name key.
        /// </summary>
        public SMBIOSFieldNameKey       NameKey        { get; }

        /// <summary>
        /// Gets the offset.
        /// </summary>
        public int                      Offset         { get; }

        /// <summary>
        /// Gets the structure type.
        /// </summary>
        public byte                     StructureType  { get; }

        #endregion
    }
}
