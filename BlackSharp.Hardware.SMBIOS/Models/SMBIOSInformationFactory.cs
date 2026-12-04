// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.SMBIOS.Models
{
    /// <summary>
    /// Creates SMBIOS information instances from the available platform data.
    /// </summary>
    internal static class SMBIOSInformationFactory
    {
        #region Public

        /// <summary>
        /// Creates root information.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>The newly created root information entries.</returns>
        public static IReadOnlyList<IHardwareInformation> CreateRootInformation(SMBIOSData data)
        {
            data ??= SMBIOSData.Empty;

            return new IHardwareInformation[]
            {
                Create(HardwareIDUtilities.CombineSegments(HardwareIDSegments.SMBIOS, "Version"            ), HardwareTextKey.Version            , HardwareTextKey.SMBIOS, HardwareInformationKind.Version   , data.Version.ToString()                                     ),
                Create(HardwareIDUtilities.CombineSegments(HardwareIDSegments.SMBIOS, "DMIRevision"        ), HardwareTextKey.DMIRevision        , HardwareTextKey.SMBIOS, HardwareInformationKind.Identifier, FormatByte(data.DMIRevision)                                ),
                Create(HardwareIDUtilities.CombineSegments(HardwareIDSegments.SMBIOS, "Used20CallingMethod"), HardwareTextKey.Used20CallingMethod, HardwareTextKey.SMBIOS, HardwareInformationKind.Boolean   , HardwareTextTranslation.GetBoolean(data.Used20CallingMethod), data.Used20CallingMethod.ToString(CultureInfo.InvariantCulture)),
                Create(HardwareIDUtilities.CombineSegments(HardwareIDSegments.SMBIOS, "TableLength"        ), HardwareTextKey.TableLength        , HardwareTextKey.SMBIOS, HardwareInformationKind.Integer   , data.TableData .Count.ToString(CultureInfo.InvariantCulture), data.TableData .Count.ToString(CultureInfo.InvariantCulture)),
                Create(HardwareIDUtilities.CombineSegments(HardwareIDSegments.SMBIOS, "StructureCount"     ), HardwareTextKey.StructureCount     , HardwareTextKey.SMBIOS, HardwareInformationKind.Integer   , data.Structures.Count.ToString(CultureInfo.InvariantCulture), data.Structures.Count.ToString(CultureInfo.InvariantCulture)),
                Create(HardwareIDUtilities.CombineSegments(HardwareIDSegments.SMBIOS, "BaseboardCount"     ), HardwareTextKey.BaseboardCount     , HardwareTextKey.SMBIOS, HardwareInformationKind.Integer   , data.Baseboards.Count.ToString(CultureInfo.InvariantCulture), data.Baseboards.Count.ToString(CultureInfo.InvariantCulture)),
            };
        }

        /// <summary>
        /// Creates structure information.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <returns>The newly created structure information entries.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="structure"/> is <see langword="null"/>.
        /// </exception>
        public static IReadOnlyList<IHardwareInformation> CreateStructureInformation(
            SMBIOSVersion version,
            SMBIOSStructure structure)
        {
            if (structure == null)
            {
                throw new ArgumentNullException(nameof(structure));
            }

            // Every structure begins with its common header identity; type-specific parsed fields
            // are appended afterward using the same stable information-ID scheme.
            var information = new List<IHardwareInformation>
            {
                Create(
                    CreateStructureInformationID(structure, "Type"),
                    HardwareTextKey.Type,
                    HardwareTextKey.Structure,
                    HardwareInformationKind.Enumeration,
                    structure.Type.ToString(CultureInfo.InvariantCulture),
                    FormatByte(structure.Type)),
                Create(
                    CreateStructureInformationID(structure, "StructureType"),
                    HardwareTextKey.StructureType,
                    HardwareTextKey.Structure,
                    HardwareInformationKind.Enumeration,
                    SMBIOSTextTranslation.GetText(structure.StructureType),
                    FormatByte(structure.Type)),
                Create(
                    CreateStructureInformationID(structure, "Handle"),
                    HardwareTextKey.Handle,
                    HardwareTextKey.Structure,
                    HardwareInformationKind.Handle,
                    StringUtilities.FormatHex(structure.Handle),
                    StringUtilities.FormatHex(structure.Handle)),
                Create(
                    CreateStructureInformationID(structure, "Length"),
                    HardwareTextKey.Length,
                    HardwareTextKey.Structure,
                    HardwareInformationKind.Integer,
                    structure.Length.ToString(CultureInfo.InvariantCulture),
                    FormatByte(structure.Length)),
            };

            // Convert every decoded structure field into a categorized hardware-information entry.
            foreach (var field in structure.GetFields(version))
            {
                if (field.Offset >= 0 && field.Offset < SMBIOSStructure.HeaderLength)
                {
                    continue;
                }

                if (field.Offset < 0)
                {
                    information.Add(CreateStringInformation(structure, field));
                    continue;
                }

                information.Add(CreateFieldInformation(structure, field));
            }

            return information;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes create for the SMBIOS information component.
        /// </summary>
        /// <param name="informationID">The information identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="informationKind">The information kind used by the operation.</param>
        /// <param name="value">The value to use for create.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The value produced by create.</returns>
        private static IHardwareInformation Create(
            string informationID,
            HardwareTextKey nameKey,
            HardwareTextKey categoryKey,
            HardwareInformationKind informationKind,
            string value,
            string rawValue = "")
        {
            return new HardwareInformation(
                informationID,
                HardwareTextTranslation.GetText(nameKey),
                HardwareTextTranslation.GetText(categoryKey),
                informationKind,
                value,
                rawValue);
        }

        /// <summary>
        /// Creates field information.
        /// </summary>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="field">The field used by the operation.</param>
        /// <returns>A new field information instance.</returns>
        private static IHardwareInformation CreateFieldInformation(SMBIOSStructure structure, SMBIOSStructureField field)
        {
            var id = CreateStructureInformationID(
                structure,
                HardwareIDUtilities.CombineSegments(
                    "Field",
                    field.FormatOffset(),
                    HardwareIDUtilities.SanitizeSegment(field.InvariantName)));

            var name = string.IsNullOrWhiteSpace(field.FormatOffset())
                ? field.Name
                : field.FormatOffset() + " " + field.Name;

            return new HardwareInformation(
                id,
                name,
                HardwareTextTranslation.GetText(HardwareTextKey.Fields),
                MapInformationKind(field.FieldKind),
                field.Value,
                field.RawValue);
        }

        /// <summary>
        /// Creates structure information ID.
        /// </summary>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>A new structure information ID instance.</returns>
        private static string CreateStructureInformationID(SMBIOSStructure structure, string name)
        {
            return HardwareIDUtilities.CombineSegments(
                HardwareIDSegments.SMBIOS,
                "Structure",
                structure.Handle.ToString("X4", CultureInfo.InvariantCulture),
                HardwareIDUtilities.SanitizeSegment(name));
        }

        /// <summary>
        /// Creates string information.
        /// </summary>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="field">The field used by the operation.</param>
        /// <returns>A new string information instance.</returns>
        private static IHardwareInformation CreateStringInformation(SMBIOSStructure structure, SMBIOSStructureField field)
        {
            return new HardwareInformation(
                CreateStructureInformationID(
                    structure,
                    HardwareIDUtilities.CombineSegments("String", HardwareIDUtilities.SanitizeSegment(field.InvariantName))),
                field.Name,
                HardwareTextTranslation.GetText(HardwareTextKey.Strings),
                HardwareInformationKind.Text,
                field.Value,
                field.RawValue);
        }

        /// <summary>
        /// Formats byte.
        /// </summary>
        /// <param name="value">The value to use for format byte.</param>
        /// <returns>The formatted byte text.</returns>
        private static string FormatByte(byte value)
        {
            return StringUtilities.FormatHex(value);
        }

        /// <summary>
        /// Maps information kind.
        /// </summary>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <returns>The value produced by map information kind.</returns>
        private static HardwareInformationKind MapInformationKind(SMBIOSStructureFieldKind fieldKind)
        {
            // Preserve semantic categories such as handles and identifiers for downstream renderers, while mapping
            // all fixed-width numeric storage types to the common integer presentation kind.
            switch (fieldKind)
            {
                case SMBIOSStructureFieldKind.String:
                    return HardwareInformationKind.Text;
                case SMBIOSStructureFieldKind.Handle:
                    return HardwareInformationKind.Handle;
                case SMBIOSStructureFieldKind.Identifier:
                case SMBIOSStructureFieldKind.UUID:
                    return HardwareInformationKind.Identifier;
                case SMBIOSStructureFieldKind.Enumeration:
                    return HardwareInformationKind.Enumeration;
                case SMBIOSStructureFieldKind.Flags:
                    return HardwareInformationKind.Flags;
                case SMBIOSStructureFieldKind.Bytes:
                    return HardwareInformationKind.Bytes;
                case SMBIOSStructureFieldKind.Byte:
                case SMBIOSStructureFieldKind.Word:
                case SMBIOSStructureFieldKind.DWord:
                case SMBIOSStructureFieldKind.QWord:
                    return HardwareInformationKind.Integer;
                default:
                    return HardwareInformationKind.Unknown;
            }
        }

        #endregion
    }
}
