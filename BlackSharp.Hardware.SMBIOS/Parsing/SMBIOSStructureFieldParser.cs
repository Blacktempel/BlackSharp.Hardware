// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Localization;
using BlackSharp.Hardware.SMBIOS.Models;
using System.Collections.ObjectModel;
using System.Globalization;

namespace BlackSharp.Hardware.SMBIOS.Parsing
{
    /// <summary>
    /// Parses platform data into SMBIOS structure field values.
    /// </summary>
    internal static class SMBIOSStructureFieldParser
    {
        #region Fields

        /// <summary>
        /// Stores the shared version 20 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version20 = new(2, 0);

        /// <summary>
        /// Stores the shared version 21 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version21 = new(2, 1);

        /// <summary>
        /// Stores the shared version 22 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version22 = new(2, 2);

        /// <summary>
        /// Stores the shared version 23 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version23 = new(2, 3);

        /// <summary>
        /// Stores the shared version 24 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version24 = new(2, 4);

        /// <summary>
        /// Stores the shared version 25 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version25 = new(2, 5);

        /// <summary>
        /// Stores the shared version 26 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version26 = new(2, 6);

        /// <summary>
        /// Stores the shared version 27 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version27 = new(2, 7);

        /// <summary>
        /// Stores the shared version 28 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version28 = new(2, 8);

        /// <summary>
        /// Stores the shared version 30 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version30 = new(3, 0);

        /// <summary>
        /// Stores the shared version 31 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version31 = new(3, 1);

        /// <summary>
        /// Stores the shared version 32 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version32 = new(3, 2);

        /// <summary>
        /// Stores the shared version 33 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version33 = new(3, 3);

        /// <summary>
        /// Stores the shared version 35 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version35 = new(3, 5);

        /// <summary>
        /// Stores the shared version 36 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version36 = new(3, 6);

        /// <summary>
        /// Stores the shared version 37 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version37 = new(3, 7);

        /// <summary>
        /// Stores the shared version 38 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version38 = new(3, 8);

        /// <summary>
        /// Stores the shared version 39 state used across component instances.
        /// </summary>
        private static readonly SMBIOSVersion Version39 = new(3, 9);

        /// <summary>
        /// Stores the known definitions entries used by this component.
        /// </summary>
        private static readonly IReadOnlyDictionary<byte, IReadOnlyList<SMBIOSStructureFieldDefinition>>
            Definitions = CreateDefinitions();

        #endregion

        #region Public

        /// <summary>
        /// Processes parse for the SMBIOS structure field component.
        /// </summary>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        /// <returns>The parse entries.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="structure"/> is <see langword="null"/>.
        /// </exception>
        public static IReadOnlyList<SMBIOSStructureField> Parse(SMBIOSStructure structure, SMBIOSVersion version)
        {
            if (structure == null)
            {
                throw new ArgumentNullException(nameof(structure));
            }

            var fields         = new List<SMBIOSStructureField>();
            var coveredOffsets = new HashSet<int>();

            // Header bytes are common to every structure and participate in coverage tracking so they cannot later
            // be emitted again as unknown formatted data.
            AddHeaderFields(fields, structure, coveredOffsets);

            if (Definitions.TryGetValue(structure.Type, out var definitions))
            {
                // Definitions are ordered by SMBIOS offset. Add only entries whose complete byte range exists in the
                // actual structure because firmware often emits an older, shorter revision of a known type.
                foreach (var definition in definitions)
                {
                    TryAddField(fields, structure, coveredOffsets, definition, version);
                }
            }

            AddVariableFields(fields, structure, coveredOffsets, version);

            // The unformatted string table follows the formatted bytes and has no byte offsets in the structure body.
            AddStringFields(fields, structure);

            // Preserve vendor extensions and malformed trailing bytes instead of silently discarding information not
            // covered by the standardized definition table.
            AddUndefinedFormattedBytes(fields, structure, coveredOffsets);

            return new ReadOnlyCollection<SMBIOSStructureField>(fields);
        }

        /// <summary>
        /// Determines whether standardized structure type.
        /// </summary>
        /// <param name="type">The type used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsStandardizedStructureType(byte type)
        {
            return Definitions.ContainsKey(type)
                || type == (byte)SMBIOSStructureType.OnboardDevicesInformation
                || type == (byte)SMBIOSStructureType.BootIntegrityServicesEntryPoint
                || type == (byte)SMBIOSStructureType.Inactive
                || type == (byte)SMBIOSStructureType.EndOfTable;
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds definition.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        private static void AddDefinition(
            IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions,
            SMBIOSStructureType structureType,
            int offset,
            int length,
            SMBIOSFieldNameKey nameKey,
            SMBIOSStructureFieldKind fieldKind,
            SMBIOSVersion minimumVersion)
        {
            var type = (byte)structureType;

            if (!definitions.TryGetValue(type, out var list))
            {
                // Build one ordered definition list per SMBIOS structure type.
                list = new List<SMBIOSStructureFieldDefinition>();

                definitions.Add(type, list);
            }

            list.Add(new SMBIOSStructureFieldDefinition(type, offset, length, nameKey, fieldKind, minimumVersion));
        }

        /// <summary>
        /// Adds header fields.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        private static void AddHeaderFields(List<SMBIOSStructureField> fields, SMBIOSStructure structure, ISet<int> coveredOffsets)
        {
            var minimumVersion = GetStructureMinimumVersion(structure.StructureType);

            fields.Add(
                new SMBIOSStructureField(
                    SMBIOSFieldNameKey.FieldType,
                    0x00,
                    1,
                    SMBIOSStructureFieldKind.Enumeration,
                    structure.Type.ToString(CultureInfo.InvariantCulture),
                    StringUtilities.FormatHex(structure.Type, 1),
                    minimumVersion));
            fields.Add(
                new SMBIOSStructureField(
                    SMBIOSFieldNameKey.FieldLength,
                    0x01,
                    1,
                    SMBIOSStructureFieldKind.Byte,
                    structure.Length.ToString(CultureInfo.InvariantCulture),
                    StringUtilities.FormatHex(structure.Length, 1),
                    minimumVersion));
            fields.Add(
                new SMBIOSStructureField(
                    SMBIOSFieldNameKey.FieldHandle,
                    0x02,
                    2,
                    SMBIOSStructureFieldKind.Handle,
                    StringUtilities.FormatHex(structure.Handle),
                    StringUtilities.FormatHex(structure.Handle, 2),
                    minimumVersion));

            MarkCovered(coveredOffsets, 0, SMBIOSStructure.HeaderLength);
        }

        /// <summary>
        /// Adds string fields.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        private static void AddStringFields(List<SMBIOSStructureField> fields, SMBIOSStructure structure)
        {
            var minimumVersion = GetStructureMinimumVersion(structure.StructureType);

            // SMBIOS string references are one-based; expose that index even though the managed collection is
            // naturally zero-based.
            for (int index = 0; index < structure.Strings.Count; ++index)
            {
                var value = structure.Strings[index] ?? string.Empty;

                fields.Add(
                    new SMBIOSStructureField(
                        SMBIOSFieldNameKey.FieldStringIndex,
                        -1,
                        value.Length,
                        SMBIOSStructureFieldKind.String,
                        value,
                        value,
                        minimumVersion,
                        index + 1));
            }
        }

        /// <summary>
        /// Adds undefined formatted bytes.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        private static void AddUndefinedFormattedBytes(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets)
        {
            // Emit uncovered bytes individually so reports can identify the precise offset of OEM extensions.
            for (int offset = SMBIOSStructure.HeaderLength; offset < structure.FormattedData.Count; ++offset)
            {
                if (coveredOffsets.Contains(offset))
                {
                    continue;
                }

                var value = structure.ReadByte(offset);

                fields.Add(
                    new SMBIOSStructureField(
                        SMBIOSFieldNameKey.FieldFormattedDataOffset,
                        offset,
                        1,
                        SMBIOSStructureFieldKind.Byte,
                        value.ToString(CultureInfo.InvariantCulture),
                        StringUtilities.FormatHex(value, 1),
                        Version20,
                        FormatOffset(offset)));
            }
        }

        /// <summary>
        /// Adds variable fields.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        private static void AddVariableFields(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets,
            SMBIOSVersion version)
        {
            // Types 10, 31, and 44 contain layouts whose entry count or payload depends on the record contents and
            // cannot be described by the fixed field-definition table.
            switch (structure.StructureType)
            {
                case SMBIOSStructureType.OnboardDevicesInformation:
                {
                    AddOnboardDevicesInformationFields(fields, structure, coveredOffsets);
                } break;
                case SMBIOSStructureType.BootIntegrityServicesEntryPoint:
                {
                    if (IsSupportedVersion(version, Version23))
                    {
                        AddBootIntegrityServicesEntryPointFields(fields, structure, coveredOffsets);
                    }
                } break;
                case SMBIOSStructureType.ProcessorAdditionalInformation:
                {
                    if (IsSupportedVersion(version, Version33))
                    {
                        AddProcessorAdditionalInformationFields(fields, structure, coveredOffsets, version);
                    }
                } break;
            }
        }

        /// <summary>
        /// Adds boot integrity services entry point fields.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        private static void AddBootIntegrityServicesEntryPointFields(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets)
        {
            var payloadOffset = SMBIOSStructure.HeaderLength;
            int payloadLength = structure.FormattedData.Count - payloadOffset;

            if (payloadLength <= 0)
            {
                return;
            }

            // Type 31 defines the complete formatted payload as an opaque BIS entry point.
            var payload          = structure.ReadBytes(payloadOffset, payloadLength);
            var formattedPayload = FormatBytes(payload);

            fields.Add(
                new SMBIOSStructureField(
                    SMBIOSFieldNameKey.FieldBISEntryPointData,
                    payloadOffset,
                    payloadLength,
                    SMBIOSStructureFieldKind.Bytes,
                    formattedPayload,
                    formattedPayload,
                    Version23));

            MarkCovered(coveredOffsets, payloadOffset, payloadLength);
        }

        /// <summary>
        /// Adds processor additional information fields.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        private static void AddProcessorAdditionalInformationFields(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets,
            SMBIOSVersion version)
        {
            const int processorSpecificDataOffset = 0x08;

            if (structure.FormattedData.Count <= processorSpecificDataOffset)
            {
                return;
            }

            var processorArchitecture = (SMBIOSProcessorArchitectureType)structure.ReadByte(0x07);
            var dataEndOffset = Math.Min(
                structure.FormattedData.Count,
                processorSpecificDataOffset + structure.ReadByte(0x06));

            switch (processorArchitecture)
            {
                case SMBIOSProcessorArchitectureType.AArch64 when IsSupportedVersion(version, Version38):
                    AddAArch64ProcessorSpecificDataFields(fields, structure, coveredOffsets, dataEndOffset);
                    break;
                case SMBIOSProcessorArchitectureType.X64 when IsSupportedVersion(version, Version39):
                    AddX64ProcessorSpecificDataFields(fields, structure, coveredOffsets, dataEndOffset);
                    break;
            }
        }

        /// <summary>
        /// Adds AArch64 processor-specific data fields.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="dataEndOffset">The exclusive end offset of the processor-specific data.</param>
        private static void AddAArch64ProcessorSpecificDataFields(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets,
            int dataEndOffset)
        {
            const int dataOffset = 0x08;

            if (dataEndOffset > dataOffset + 0x02)
            {
                dataEndOffset = Math.Min(dataEndOffset, dataOffset + structure.ReadByte(dataOffset + 0x02));
            }

            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x00, 2, SMBIOSFieldNameKey.FieldRevisionLevel, SMBIOSStructureFieldKind.Word       , Version38);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x02, 1, SMBIOSFieldNameKey.FieldLength       , SMBIOSStructureFieldKind.Byte       , Version38);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x03, 1, SMBIOSFieldNameKey.FieldReserved     , SMBIOSStructureFieldKind.Byte       , Version38);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x04, 2, SMBIOSFieldNameKey.FieldVendorID     , SMBIOSStructureFieldKind.Identifier , Version38);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x06, 1, SMBIOSFieldNameKey.FieldType         , SMBIOSStructureFieldKind.Enumeration, Version38);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x07, 1, SMBIOSFieldNameKey.FieldReserved     , SMBIOSStructureFieldKind.Byte       , Version38);

            if (dataEndOffset <= dataOffset + 0x06
             || (SMBIOSAArch64ProcessorSpecificDataSubtype)structure.ReadByte(dataOffset + 0x06)
                 != SMBIOSAArch64ProcessorSpecificDataSubtype.ArchitectureData)
            {
                return;
            }

            AddAArch64ArchitectureDataFields(fields, structure, coveredOffsets, dataOffset + 0x08, dataEndOffset);
        }

        /// <summary>
        /// Adds AArch64 architecture data fields.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="dataOffset">The zero-based byte offset at which processing begins.</param>
        /// <param name="dataEndOffset">The exclusive end offset of the processor-specific data.</param>
        private static void AddAArch64ArchitectureDataFields(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets,
            int dataOffset,
            int dataEndOffset)
        {
            if (dataEndOffset > dataOffset + 0x02)
            {
                dataEndOffset = Math.Min(dataEndOffset, dataOffset + structure.ReadByte(dataOffset + 0x02));
            }

            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x00, 2, SMBIOSFieldNameKey.FieldVersion , SMBIOSStructureFieldKind.Word , Version38);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x02, 1, SMBIOSFieldNameKey.FieldLength  , SMBIOSStructureFieldKind.Byte , Version38);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x03, 1, SMBIOSFieldNameKey.FieldReserved, SMBIOSStructureFieldKind.Byte , Version38);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x04, 4, SMBIOSFieldNameKey.FieldReserved, SMBIOSStructureFieldKind.DWord, Version38);

            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x08, "ID_AA64AFR0_EL1" );
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x10, "ID_AA64AFR1_EL1" );
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x18, "ID_AA64DFR0_EL1" );
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x20, "ID_AA64DFR1_EL1" );
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x28, "ID_AA64DFR2_EL1" );
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x30, "ID_AA64FPFR0_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x38, "ID_AA64ISAR0_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x40, "ID_AA64ISAR1_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x48, "ID_AA64ISAR2_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x50, "ID_AA64ISAR3_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x58, "ID_AA64MMFR0_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x60, "ID_AA64MMFR1_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x68, "ID_AA64MMFR2_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x70, "ID_AA64MMFR3_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x78, "ID_AA64MMFR4_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x80, "ID_AA64PFR0_EL1" );
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x88, "ID_AA64PFR1_EL1" );
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x90, "ID_AA64PFR2_EL1" );
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x98, "ID_AA64SMFR0_EL1");
            AddAArch64RegisterField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0xA0, "ID_AA64ZFR0_EL1" );
        }

        /// <summary>
        /// Adds AArch64 register field.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="dataEndOffset">The exclusive end offset of the processor-specific data.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        private static void AddAArch64RegisterField(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets,
            int dataEndOffset,
            int offset,
            string name)
        {
            const int registerLength = 8;

            if (offset > dataEndOffset - registerLength
             || offset > structure.FormattedData.Count - registerLength)
            {
                return;
            }

            var bytes = structure.ReadBytes(offset, registerLength);

            fields.Add(
                new SMBIOSStructureField(
                    name,
                    offset,
                    registerLength,
                    SMBIOSStructureFieldKind.QWord,
                    FormatInteger(structure.ReadUInt64(offset)),
                    FormatBytes(bytes),
                    Version38));

            MarkCovered(coveredOffsets, offset, registerLength);
        }

        /// <summary>
        /// Adds x64 processor-specific data fields.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="dataEndOffset">The exclusive end offset of the processor-specific data.</param>
        private static void AddX64ProcessorSpecificDataFields(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets,
            int dataEndOffset)
        {
            const int dataOffset = 0x08;

            if (dataEndOffset <= dataOffset
             || (SMBIOSX64ProcessorSpecificDataBlockIdentifier)structure.ReadByte(dataOffset)
                 != SMBIOSX64ProcessorSpecificDataBlockIdentifier.ProcessorUseConditionData)
            {
                return;
            }

            if (dataEndOffset > dataOffset + 0x01)
            {
                dataEndOffset = Math.Min(dataEndOffset, dataOffset + structure.ReadByte(dataOffset + 0x01));
            }

            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x00, 1, SMBIOSFieldNameKey.FieldType         , SMBIOSStructureFieldKind.Enumeration, Version39);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x01, 1, SMBIOSFieldNameKey.FieldLength       , SMBIOSStructureFieldKind.Byte       , Version39);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x02, 2, SMBIOSFieldNameKey.FieldRevisionLevel, SMBIOSStructureFieldKind.Word       , Version39);
            TryAddVariableField(fields, structure, coveredOffsets, dataEndOffset, dataOffset + 0x04, 4, SMBIOSFieldNameKey.FieldAttributes   , SMBIOSStructureFieldKind.Flags      , Version39);
        }

        /// <summary>
        /// Attempts to add variable field.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="dataEndOffset">The exclusive end offset of the processor-specific data.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        private static void TryAddVariableField(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets,
            int dataEndOffset,
            int offset,
            int length,
            SMBIOSFieldNameKey nameKey,
            SMBIOSStructureFieldKind fieldKind,
            SMBIOSVersion minimumVersion)
        {
            if (offset < 0 || length <= 0 || offset > dataEndOffset - length)
            {
                return;
            }

            var definition = new SMBIOSStructureFieldDefinition(
                structure.Type,
                offset,
                length,
                nameKey,
                fieldKind,
                minimumVersion);

            TryAddField(fields, structure, coveredOffsets, definition, minimumVersion);
        }

        /// <summary>
        /// Adds onboard devices information fields.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        private static void AddOnboardDevicesInformationFields(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets)
        {
            // Type 10 repeats two-byte type/status and string-index pairs until the formatted section ends. Ignore a
            // trailing odd byte here so the undefined-byte pass can still expose malformed firmware data.
            var deviceCount = Math.Max(0, (structure.FormattedData.Count - SMBIOSStructure.HeaderLength) / 2);

            fields.Add(
                new SMBIOSStructureField(
                    SMBIOSFieldNameKey.FieldDeviceCount,
                    -1,
                    0,
                    SMBIOSStructureFieldKind.Byte,
                    deviceCount.ToString(CultureInfo.InvariantCulture),
                    deviceCount.ToString(CultureInfo.InvariantCulture),
                    Version20));

            for (int index = 0; index < deviceCount; ++index)
            {
                int offset = SMBIOSStructure.HeaderLength + index * 2;

                AddOnboardDeviceField(fields, structure, coveredOffsets, index, offset);
            }
        }

        /// <summary>
        /// Adds onboard device field.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        private static void AddOnboardDeviceField(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets,
            int index,
            int offset)
        {
            var typeAndStatus = structure.ReadByte(offset);

            // Keep the packed enabled bit and device type together; consumers may decode both from the raw value.
            fields.Add(
                new SMBIOSStructureField(
                    SMBIOSFieldNameKey.FieldDeviceTypeAndStatusIndex,
                    offset,
                    1,
                    SMBIOSStructureFieldKind.Flags,
                    FormatInteger(typeAndStatus),
                    StringUtilities.FormatHex(typeAndStatus, 1),
                    Version20,
                    index));
            fields.Add(
                new SMBIOSStructureField(
                    SMBIOSFieldNameKey.FieldDeviceDescriptionIndex,
                    offset + 1,
                    1,
                    SMBIOSStructureFieldKind.String,
                    FormatStringField(structure, offset + 1),
                    StringUtilities.FormatHex(structure.ReadByte(offset + 1), 1),
                    Version20,
                    index));

            MarkCovered(coveredOffsets, offset, 2);
        }

        /// <summary>
        /// Creates definitions.
        /// </summary>
        /// <returns>The newly created definitions entries.</returns>
        private static IReadOnlyDictionary<byte, IReadOnlyList<SMBIOSStructureFieldDefinition>> CreateDefinitions()
        {
            var definitions = new Dictionary<byte, List<SMBIOSStructureFieldDefinition>>();

            // Register each standardized structure in numeric type order so gaps and additions
            // remain easy to compare with the SMBIOS specification.
            DefineType0(definitions);
            DefineType1(definitions);
            DefineType2(definitions);
            DefineType3(definitions);
            DefineType4(definitions);
            DefineType5(definitions);
            DefineType6(definitions);
            DefineType7(definitions);
            DefineType8(definitions);
            DefineType9(definitions);

            DefineType11(definitions);
            DefineType12(definitions);
            DefineType13(definitions);
            DefineType14(definitions);
            DefineType15(definitions);
            DefineType16(definitions);
            DefineType17(definitions);
            DefineType18(definitions);
            DefineType19(definitions);
            DefineType20(definitions);
            DefineType21(definitions);
            DefineType22(definitions);
            DefineType23(definitions);
            DefineType24(definitions);
            DefineType25(definitions);

            DefineProbeType(definitions, SMBIOSStructureType.VoltageProbe);

            // Probe-shaped types share their field layout; cooling devices add linkage metadata.
            DefineCoolingDevice(definitions);

            DefineProbeType(definitions, SMBIOSStructureType.TemperatureProbe      );
            DefineProbeType(definitions, SMBIOSStructureType.ElectricalCurrentProbe);

            DefineType30(definitions);
            DefineType32(definitions);
            DefineType33(definitions);
            DefineType34(definitions);
            DefineType35(definitions);
            DefineType36(definitions);
            DefineType37(definitions);
            DefineType38(definitions);
            DefineType39(definitions);
            DefineType40(definitions);
            DefineType41(definitions);
            DefineType42(definitions);
            DefineType43(definitions);
            DefineType44(definitions);
            DefineType45(definitions);
            DefineType46(definitions);

            return definitions.ToDictionary(
                item => item.Key,
                item => (IReadOnlyList<SMBIOSStructureFieldDefinition>)
                    new ReadOnlyCollection<SMBIOSStructureFieldDefinition>(item.Value));
        }

        /// <summary>
        /// Processes define type 0 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType0(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x04, SMBIOSFieldNameKey.FieldVendor         );
            S(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x05, SMBIOSFieldNameKey.FieldFirmwareVersion);

            W(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x06, SMBIOSFieldNameKey.FieldBIOSStartingAddressSegment);

            S(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x08, SMBIOSFieldNameKey.FieldFirmwareReleaseDate);

            B(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x09, SMBIOSFieldNameKey.FieldFirmwareROMSize);

            Q(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x0A, SMBIOSFieldNameKey.FieldFirmwareCharacteristics, SMBIOSStructureFieldKind.Flags);

            B(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x12, SMBIOSFieldNameKey.FieldFirmwareCharacteristicsExtensionByte1 , SMBIOSStructureFieldKind.Flags, Version21);
            B(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x13, SMBIOSFieldNameKey.FieldFirmwareCharacteristicsExtensionByte2 , SMBIOSStructureFieldKind.Flags, Version23);
            B(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x14, SMBIOSFieldNameKey.FieldPlatformFirmwareMajorRelease          , SMBIOSStructureFieldKind.Byte , Version24);
            B(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x15, SMBIOSFieldNameKey.FieldPlatformFirmwareMinorRelease          , SMBIOSStructureFieldKind.Byte , Version24);
            B(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x16, SMBIOSFieldNameKey.FieldEmbeddedControllerFirmwareMajorRelease, SMBIOSStructureFieldKind.Byte , Version24);
            B(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x17, SMBIOSFieldNameKey.FieldEmbeddedControllerFirmwareMinorRelease, SMBIOSStructureFieldKind.Byte , Version24);

            W(definitions, SMBIOSStructureType.PlatformFirmwareInformation, 0x18, SMBIOSFieldNameKey.FieldExtendedFirmwareROMSize, SMBIOSStructureFieldKind.Flags, Version31);
        }

        /// <summary>
        /// Processes define type 1 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType1(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.SystemInformation, 0x04, SMBIOSFieldNameKey.FieldManufacturer);
            S(definitions, SMBIOSStructureType.SystemInformation, 0x05, SMBIOSFieldNameKey.FieldProductName );
            S(definitions, SMBIOSStructureType.SystemInformation, 0x06, SMBIOSFieldNameKey.FieldVersion     );
            S(definitions, SMBIOSStructureType.SystemInformation, 0x07, SMBIOSFieldNameKey.FieldSerialNumber);

            F(definitions, SMBIOSStructureType.SystemInformation, 0x08, 16, SMBIOSFieldNameKey.FieldUUID, SMBIOSStructureFieldKind.UUID, Version21);

            B(definitions, SMBIOSStructureType.SystemInformation, 0x18, SMBIOSFieldNameKey.FieldWakeupType, SMBIOSStructureFieldKind.Enumeration, Version21);

            S(definitions, SMBIOSStructureType.SystemInformation, 0x19, SMBIOSFieldNameKey.FieldSKUNumber, Version24);
            S(definitions, SMBIOSStructureType.SystemInformation, 0x1A, SMBIOSFieldNameKey.FieldFamily   , Version24);
        }

        /// <summary>
        /// Processes define type 2 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType2(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x04, SMBIOSFieldNameKey.FieldManufacturer);
            S(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x05, SMBIOSFieldNameKey.FieldProduct     );
            S(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x06, SMBIOSFieldNameKey.FieldVersion     );
            S(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x07, SMBIOSFieldNameKey.FieldSerialNumber);
            S(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x08, SMBIOSFieldNameKey.FieldAssetTag    );

            B(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x09, SMBIOSFieldNameKey.FieldFeatureFlags, SMBIOSStructureFieldKind.Flags);

            S(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x0A, SMBIOSFieldNameKey.FieldLocationInChassis);

            W(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x0B, SMBIOSFieldNameKey.FieldChassisHandle, SMBIOSStructureFieldKind.Handle);

            B(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x0D, SMBIOSFieldNameKey.FieldBoardType, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.BaseboardOrModuleInformation, 0x0E, SMBIOSFieldNameKey.FieldNumberOfContainedObjectHandles);
        }

        /// <summary>
        /// Processes define type 3 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType3(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x04, SMBIOSFieldNameKey.FieldManufacturer);

            B(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x05, SMBIOSFieldNameKey.FieldType, SMBIOSStructureFieldKind.Enumeration);

            S(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x06, SMBIOSFieldNameKey.FieldVersion       );
            S(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x07, SMBIOSFieldNameKey.FieldSerialNumber  );
            S(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x08, SMBIOSFieldNameKey.FieldAssetTagNumber);

            B(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x09, SMBIOSFieldNameKey.FieldBootupState     , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x0A, SMBIOSFieldNameKey.FieldPowerSupplyState, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x0B, SMBIOSFieldNameKey.FieldThermalState    , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x0C, SMBIOSFieldNameKey.FieldSecurityStatus  , SMBIOSStructureFieldKind.Enumeration);

            D(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x0D, SMBIOSFieldNameKey.FieldOEMDefined);

            B(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x11, SMBIOSFieldNameKey.FieldHeight                      , SMBIOSStructureFieldKind.Byte, Version23);
            B(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x12, SMBIOSFieldNameKey.FieldNumberOfPowerCords          , SMBIOSStructureFieldKind.Byte, Version23);
            B(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x13, SMBIOSFieldNameKey.FieldContainedElementCount       , SMBIOSStructureFieldKind.Byte, Version23);
            B(definitions, SMBIOSStructureType.SystemEnclosureOrChassis, 0x14, SMBIOSFieldNameKey.FieldContainedElementRecordLength, SMBIOSStructureFieldKind.Byte, Version23);
        }

        /// <summary>
        /// Processes define type 4 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType4(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            // Offsets follow the formatted section of SMBIOS type 4. Version gates prevent fields appended by newer
            // specifications from being interpreted in shorter legacy structures.
            S(definitions, SMBIOSStructureType.ProcessorInformation, 0x04, SMBIOSFieldNameKey.FieldSocketDesignation);

            B(definitions, SMBIOSStructureType.ProcessorInformation, 0x05, SMBIOSFieldNameKey.FieldProcessorType  , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.ProcessorInformation, 0x06, SMBIOSFieldNameKey.FieldProcessorFamily, SMBIOSStructureFieldKind.Enumeration);

            S(definitions, SMBIOSStructureType.ProcessorInformation, 0x07, SMBIOSFieldNameKey.FieldProcessorManufacturer);

            Q(definitions, SMBIOSStructureType.ProcessorInformation, 0x08, SMBIOSFieldNameKey.FieldProcessorID);

            S(definitions, SMBIOSStructureType.ProcessorInformation, 0x10, SMBIOSFieldNameKey.FieldProcessorVersion);

            B(definitions, SMBIOSStructureType.ProcessorInformation, 0x11, SMBIOSFieldNameKey.FieldVoltage, SMBIOSStructureFieldKind.Flags);

            W(definitions, SMBIOSStructureType.ProcessorInformation, 0x12, SMBIOSFieldNameKey.FieldExternalClock);
            W(definitions, SMBIOSStructureType.ProcessorInformation, 0x14, SMBIOSFieldNameKey.FieldMaxSpeed     );
            W(definitions, SMBIOSStructureType.ProcessorInformation, 0x16, SMBIOSFieldNameKey.FieldCurrentSpeed );

            B(definitions, SMBIOSStructureType.ProcessorInformation, 0x18, SMBIOSFieldNameKey.FieldStatus          , SMBIOSStructureFieldKind.Flags      );
            B(definitions, SMBIOSStructureType.ProcessorInformation, 0x19, SMBIOSFieldNameKey.FieldProcessorUpgrade, SMBIOSStructureFieldKind.Enumeration);

            H(definitions, SMBIOSStructureType.ProcessorInformation, 0x1A, SMBIOSFieldNameKey.FieldL1CacheHandle, Version21);
            H(definitions, SMBIOSStructureType.ProcessorInformation, 0x1C, SMBIOSFieldNameKey.FieldL2CacheHandle, Version21);
            H(definitions, SMBIOSStructureType.ProcessorInformation, 0x1E, SMBIOSFieldNameKey.FieldL3CacheHandle, Version21);

            S(definitions, SMBIOSStructureType.ProcessorInformation, 0x20, SMBIOSFieldNameKey.FieldSerialNumber, Version23);
            S(definitions, SMBIOSStructureType.ProcessorInformation, 0x21, SMBIOSFieldNameKey.FieldAssetTag    , Version23);
            S(definitions, SMBIOSStructureType.ProcessorInformation, 0x22, SMBIOSFieldNameKey.FieldPartNumber  , Version23);

            B(definitions, SMBIOSStructureType.ProcessorInformation, 0x23, SMBIOSFieldNameKey.FieldCoreCount  , SMBIOSStructureFieldKind.Byte, Version25);
            B(definitions, SMBIOSStructureType.ProcessorInformation, 0x24, SMBIOSFieldNameKey.FieldCoreEnabled, SMBIOSStructureFieldKind.Byte, Version25);
            B(definitions, SMBIOSStructureType.ProcessorInformation, 0x25, SMBIOSFieldNameKey.FieldThreadCount, SMBIOSStructureFieldKind.Byte, Version25);

            W(definitions, SMBIOSStructureType.ProcessorInformation, 0x26, SMBIOSFieldNameKey.FieldProcessorCharacteristics, SMBIOSStructureFieldKind.Flags      , Version25);
            W(definitions, SMBIOSStructureType.ProcessorInformation, 0x28, SMBIOSFieldNameKey.FieldProcessorFamily2        , SMBIOSStructureFieldKind.Enumeration, Version26);
            W(definitions, SMBIOSStructureType.ProcessorInformation, 0x2A, SMBIOSFieldNameKey.FieldCoreCount2              , SMBIOSStructureFieldKind.Word       , Version30);
            W(definitions, SMBIOSStructureType.ProcessorInformation, 0x2C, SMBIOSFieldNameKey.FieldCoreEnabled2            , SMBIOSStructureFieldKind.Word       , Version30);
            W(definitions, SMBIOSStructureType.ProcessorInformation, 0x2E, SMBIOSFieldNameKey.FieldThreadCount2            , SMBIOSStructureFieldKind.Word       , Version30);
            W(definitions, SMBIOSStructureType.ProcessorInformation, 0x30, SMBIOSFieldNameKey.FieldThreadEnabled           , SMBIOSStructureFieldKind.Word       , Version36);
        }

        /// <summary>
        /// Processes define type 5 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType5(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.MemoryControllerInformation, 0x04, SMBIOSFieldNameKey.FieldErrorDetectingMethod     , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.MemoryControllerInformation, 0x05, SMBIOSFieldNameKey.FieldErrorCorrectingCapability, SMBIOSStructureFieldKind.Flags      );
            B(definitions, SMBIOSStructureType.MemoryControllerInformation, 0x06, SMBIOSFieldNameKey.FieldSupportedInterleave      , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.MemoryControllerInformation, 0x07, SMBIOSFieldNameKey.FieldCurrentInterleave        , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.MemoryControllerInformation, 0x08, SMBIOSFieldNameKey.FieldMaximumMemoryModuleSize);

            W(definitions, SMBIOSStructureType.MemoryControllerInformation, 0x09, SMBIOSFieldNameKey.FieldSupportedSpeeds     , SMBIOSStructureFieldKind.Flags);
            W(definitions, SMBIOSStructureType.MemoryControllerInformation, 0x0B, SMBIOSFieldNameKey.FieldSupportedMemoryTypes, SMBIOSStructureFieldKind.Flags);

            B(definitions, SMBIOSStructureType.MemoryControllerInformation, 0x0D, SMBIOSFieldNameKey.FieldMemoryModuleVoltage, SMBIOSStructureFieldKind.Flags);
            B(definitions, SMBIOSStructureType.MemoryControllerInformation, 0x0E, SMBIOSFieldNameKey.FieldAssociatedMemorySlots);
        }

        /// <summary>
        /// Processes define type 6 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType6(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.MemoryModuleInformation, 0x04, SMBIOSFieldNameKey.FieldSocketDesignation);

            B(definitions, SMBIOSStructureType.MemoryModuleInformation, 0x05, SMBIOSFieldNameKey.FieldBankConnections);
            B(definitions, SMBIOSStructureType.MemoryModuleInformation, 0x06, SMBIOSFieldNameKey.FieldCurrentSpeed   );

            W(definitions, SMBIOSStructureType.MemoryModuleInformation, 0x07, SMBIOSFieldNameKey.FieldCurrentMemoryType, SMBIOSStructureFieldKind.Flags);

            B(definitions, SMBIOSStructureType.MemoryModuleInformation, 0x09, SMBIOSFieldNameKey.FieldInstalledSize);
            B(definitions, SMBIOSStructureType.MemoryModuleInformation, 0x0A, SMBIOSFieldNameKey.FieldEnabledSize  );
            B(definitions, SMBIOSStructureType.MemoryModuleInformation, 0x0B, SMBIOSFieldNameKey.FieldErrorStatus, SMBIOSStructureFieldKind.Flags);
        }

        /// <summary>
        /// Processes define type 7 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType7(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.CacheInformation, 0x04, SMBIOSFieldNameKey.FieldSocketDesignation);

            W(definitions, SMBIOSStructureType.CacheInformation, 0x05, SMBIOSFieldNameKey.FieldCacheConfiguration, SMBIOSStructureFieldKind.Flags);
            W(definitions, SMBIOSStructureType.CacheInformation, 0x07, SMBIOSFieldNameKey.FieldMaximumCacheSize  , SMBIOSStructureFieldKind.Flags);
            W(definitions, SMBIOSStructureType.CacheInformation, 0x09, SMBIOSFieldNameKey.FieldInstalledSize     , SMBIOSStructureFieldKind.Flags);
            W(definitions, SMBIOSStructureType.CacheInformation, 0x0B, SMBIOSFieldNameKey.FieldSupportedSRAMType , SMBIOSStructureFieldKind.Flags);
            W(definitions, SMBIOSStructureType.CacheInformation, 0x0D, SMBIOSFieldNameKey.FieldCurrentSRAMType   , SMBIOSStructureFieldKind.Flags);

            B(definitions, SMBIOSStructureType.CacheInformation, 0x0F, SMBIOSFieldNameKey.FieldCacheSpeed);
            B(definitions, SMBIOSStructureType.CacheInformation, 0x10, SMBIOSFieldNameKey.FieldErrorCorrectionType, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.CacheInformation, 0x11, SMBIOSFieldNameKey.FieldSystemCacheType    , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.CacheInformation, 0x12, SMBIOSFieldNameKey.FieldAssociativity      , SMBIOSStructureFieldKind.Enumeration);

            D(definitions, SMBIOSStructureType.CacheInformation, 0x13, SMBIOSFieldNameKey.FieldMaximumCacheSize2  , SMBIOSStructureFieldKind.Flags, Version31);
            D(definitions, SMBIOSStructureType.CacheInformation, 0x17, SMBIOSFieldNameKey.FieldInstalledCacheSize2, SMBIOSStructureFieldKind.Flags, Version31);
        }

        /// <summary>
        /// Processes define type 8 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType8(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.PortConnectorInformation, 0x04, SMBIOSFieldNameKey.FieldInternalReferenceDesignator);

            B(definitions, SMBIOSStructureType.PortConnectorInformation, 0x05, SMBIOSFieldNameKey.FieldInternalConnectorType, SMBIOSStructureFieldKind.Enumeration);

            S(definitions, SMBIOSStructureType.PortConnectorInformation, 0x06, SMBIOSFieldNameKey.FieldExternalReferenceDesignator);

            B(definitions, SMBIOSStructureType.PortConnectorInformation, 0x07, SMBIOSFieldNameKey.FieldExternalConnectorType, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.PortConnectorInformation, 0x08, SMBIOSFieldNameKey.FieldPortType             , SMBIOSStructureFieldKind.Enumeration);
        }

        /// <summary>
        /// Processes define type 9 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType9(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.SystemSlots, 0x04, SMBIOSFieldNameKey.FieldSlotDesignation);

            B(definitions, SMBIOSStructureType.SystemSlots, 0x05, SMBIOSFieldNameKey.FieldSlotType        , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.SystemSlots, 0x06, SMBIOSFieldNameKey.FieldSlotDataBusWidth, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.SystemSlots, 0x07, SMBIOSFieldNameKey.FieldCurrentUsage    , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.SystemSlots, 0x08, SMBIOSFieldNameKey.FieldSlotLength      , SMBIOSStructureFieldKind.Enumeration);

            W(definitions, SMBIOSStructureType.SystemSlots, 0x09, SMBIOSFieldNameKey.FieldSlotID);

            B(definitions, SMBIOSStructureType.SystemSlots, 0x0B, SMBIOSFieldNameKey.FieldSlotCharacteristics1, SMBIOSStructureFieldKind.Flags);
            B(definitions, SMBIOSStructureType.SystemSlots, 0x0C, SMBIOSFieldNameKey.FieldSlotCharacteristics2, SMBIOSStructureFieldKind.Flags);

            W(definitions, SMBIOSStructureType.SystemSlots, 0x0D, SMBIOSFieldNameKey.FieldSegmentGroupNumber, SMBIOSStructureFieldKind.Word, Version26);

            B(definitions, SMBIOSStructureType.SystemSlots, 0x0F, SMBIOSFieldNameKey.FieldBusNumber           , SMBIOSStructureFieldKind.Byte, Version26);
            B(definitions, SMBIOSStructureType.SystemSlots, 0x10, SMBIOSFieldNameKey.FieldDeviceFunctionNumber, SMBIOSStructureFieldKind.Byte, Version26);
            B(definitions, SMBIOSStructureType.SystemSlots, 0x11, SMBIOSFieldNameKey.FieldDataBusWidth        , SMBIOSStructureFieldKind.Byte, Version32);
            B(definitions, SMBIOSStructureType.SystemSlots, 0x12, SMBIOSFieldNameKey.FieldPeerGroupingCount   , SMBIOSStructureFieldKind.Byte, Version32);
        }

        /// <summary>
        /// Processes define type 11 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType11(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.OEMStrings, 0x04, SMBIOSFieldNameKey.FieldStringCount);
        }

        /// <summary>
        /// Processes define type 12 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType12(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.SystemConfigurationOptions, 0x04, SMBIOSFieldNameKey.FieldStringCount);
        }

        /// <summary>
        /// Processes define type 13 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType13(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.FirmwareLanguageInformation, 0x04, SMBIOSFieldNameKey.FieldInstallableLanguages);
            B(definitions, SMBIOSStructureType.FirmwareLanguageInformation, 0x05, SMBIOSFieldNameKey.FieldFlags, SMBIOSStructureFieldKind.Flags);

            F(definitions, SMBIOSStructureType.FirmwareLanguageInformation, 0x06, 15, SMBIOSFieldNameKey.FieldReserved, SMBIOSStructureFieldKind.Bytes, Version20);

            S(definitions, SMBIOSStructureType.FirmwareLanguageInformation, 0x15, SMBIOSFieldNameKey.FieldCurrentLanguage);
        }

        /// <summary>
        /// Processes define type 14 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType14(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.GroupAssociations, 0x04, SMBIOSFieldNameKey.FieldGroupName);
        }

        /// <summary>
        /// Processes define type 15 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType15(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            W(definitions, SMBIOSStructureType.SystemEventLog, 0x04, SMBIOSFieldNameKey.FieldLogAreaLength       );
            W(definitions, SMBIOSStructureType.SystemEventLog, 0x06, SMBIOSFieldNameKey.FieldLogHeaderStartOffset);
            W(definitions, SMBIOSStructureType.SystemEventLog, 0x08, SMBIOSFieldNameKey.FieldLogDataStartOffset  );

            B(definitions, SMBIOSStructureType.SystemEventLog, 0x0A, SMBIOSFieldNameKey.FieldAccessMethod, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.SystemEventLog, 0x0B, SMBIOSFieldNameKey.FieldLogStatus   , SMBIOSStructureFieldKind.Flags      );

            D(definitions, SMBIOSStructureType.SystemEventLog, 0x0C, SMBIOSFieldNameKey.FieldLogChangeToken     );
            D(definitions, SMBIOSStructureType.SystemEventLog, 0x10, SMBIOSFieldNameKey.FieldAccessMethodAddress);

            B(definitions, SMBIOSStructureType.SystemEventLog, 0x14, SMBIOSFieldNameKey.FieldLogHeaderFormat, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.SystemEventLog, 0x15, SMBIOSFieldNameKey.FieldNumberOfSupportedLogTypeDescriptors);
            B(definitions, SMBIOSStructureType.SystemEventLog, 0x16, SMBIOSFieldNameKey.FieldLengthOfEachLogTypeDescriptor      );
        }

        /// <summary>
        /// Processes define type 16 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType16(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.PhysicalMemoryArray, 0x04, SMBIOSFieldNameKey.FieldLocation             , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.PhysicalMemoryArray, 0x05, SMBIOSFieldNameKey.FieldUse                  , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.PhysicalMemoryArray, 0x06, SMBIOSFieldNameKey.FieldMemoryErrorCorrection, SMBIOSStructureFieldKind.Enumeration);

            D(definitions, SMBIOSStructureType.PhysicalMemoryArray, 0x07, SMBIOSFieldNameKey.FieldMaximumCapacity);

            H(definitions, SMBIOSStructureType.PhysicalMemoryArray, 0x0B, SMBIOSFieldNameKey.FieldMemoryErrorInformationHandle);

            W(definitions, SMBIOSStructureType.PhysicalMemoryArray, 0x0D, SMBIOSFieldNameKey.FieldNumberOfMemoryDevices);

            Q(definitions, SMBIOSStructureType.PhysicalMemoryArray, 0x0F, SMBIOSFieldNameKey.FieldExtendedMaximumCapacity, SMBIOSStructureFieldKind.QWord, Version27);
        }

        /// <summary>
        /// Processes define type 17 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType17(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            // Type 17 grew substantially from SMBIOS 2.1 through 3.6. Keep the definitions in byte-offset order so
            // the parser can validate each field against both structure length and its first supported version.
            H(definitions, SMBIOSStructureType.MemoryDevice, 0x04, SMBIOSFieldNameKey.FieldPhysicalMemoryArrayHandle   );
            H(definitions, SMBIOSStructureType.MemoryDevice, 0x06, SMBIOSFieldNameKey.FieldMemoryErrorInformationHandle);

            W(definitions, SMBIOSStructureType.MemoryDevice, 0x08, SMBIOSFieldNameKey.FieldTotalWidth);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x0A, SMBIOSFieldNameKey.FieldDataWidth );
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x0C, SMBIOSFieldNameKey.FieldSize, SMBIOSStructureFieldKind.Flags);

            B(definitions, SMBIOSStructureType.MemoryDevice, 0x0E, SMBIOSFieldNameKey.FieldFormFactor, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.MemoryDevice, 0x0F, SMBIOSFieldNameKey.FieldDeviceSet);

            S(definitions, SMBIOSStructureType.MemoryDevice, 0x10, SMBIOSFieldNameKey.FieldDeviceLocator);
            S(definitions, SMBIOSStructureType.MemoryDevice, 0x11, SMBIOSFieldNameKey.FieldBankLocator  );

            B(definitions, SMBIOSStructureType.MemoryDevice, 0x12, SMBIOSFieldNameKey.FieldMemoryType, SMBIOSStructureFieldKind.Enumeration);

            W(definitions, SMBIOSStructureType.MemoryDevice, 0x13, SMBIOSFieldNameKey.FieldTypeDetail, SMBIOSStructureFieldKind.Flags);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x15, SMBIOSFieldNameKey.FieldSpeed, SMBIOSStructureFieldKind.Word, Version23);

            S(definitions, SMBIOSStructureType.MemoryDevice, 0x17, SMBIOSFieldNameKey.FieldManufacturer, Version23);
            S(definitions, SMBIOSStructureType.MemoryDevice, 0x18, SMBIOSFieldNameKey.FieldSerialNumber, Version23);
            S(definitions, SMBIOSStructureType.MemoryDevice, 0x19, SMBIOSFieldNameKey.FieldAssetTag    , Version23);
            S(definitions, SMBIOSStructureType.MemoryDevice, 0x1A, SMBIOSFieldNameKey.FieldPartNumber  , Version23);

            B(definitions, SMBIOSStructureType.MemoryDevice, 0x1B, SMBIOSFieldNameKey.FieldAttributes, SMBIOSStructureFieldKind.Flags, Version26);

            D(definitions, SMBIOSStructureType.MemoryDevice, 0x1C, SMBIOSFieldNameKey.FieldExtendedSize, SMBIOSStructureFieldKind.DWord, Version27);

            W(definitions, SMBIOSStructureType.MemoryDevice, 0x20, SMBIOSFieldNameKey.FieldConfiguredMemorySpeed, SMBIOSStructureFieldKind.Word, Version27);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x22, SMBIOSFieldNameKey.FieldMinimumVoltage       , SMBIOSStructureFieldKind.Word, Version28);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x24, SMBIOSFieldNameKey.FieldMaximumVoltage       , SMBIOSStructureFieldKind.Word, Version28);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x26, SMBIOSFieldNameKey.FieldConfiguredVoltage    , SMBIOSStructureFieldKind.Word, Version28);

            B(definitions, SMBIOSStructureType.MemoryDevice, 0x28, SMBIOSFieldNameKey.FieldMemoryTechnology, SMBIOSStructureFieldKind.Enumeration, Version32);

            W(definitions, SMBIOSStructureType.MemoryDevice, 0x29, SMBIOSFieldNameKey.FieldMemoryOperatingModeCapability, SMBIOSStructureFieldKind.Flags, Version32);

            S(definitions, SMBIOSStructureType.MemoryDevice, 0x2B, SMBIOSFieldNameKey.FieldFirmwareVersion, Version32);

            W(definitions, SMBIOSStructureType.MemoryDevice, 0x2C, SMBIOSFieldNameKey.FieldModuleManufacturerID                   , SMBIOSStructureFieldKind.Identifier, Version32);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x2E, SMBIOSFieldNameKey.FieldModuleProductID                        , SMBIOSStructureFieldKind.Identifier, Version32);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x30, SMBIOSFieldNameKey.FieldMemorySubsystemControllerManufacturerID, SMBIOSStructureFieldKind.Identifier, Version32);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x32, SMBIOSFieldNameKey.FieldMemorySubsystemControllerProductID     , SMBIOSStructureFieldKind.Identifier, Version32);

            Q(definitions, SMBIOSStructureType.MemoryDevice, 0x34, SMBIOSFieldNameKey.FieldNonvolatileSize, SMBIOSStructureFieldKind.QWord, Version32);
            Q(definitions, SMBIOSStructureType.MemoryDevice, 0x3C, SMBIOSFieldNameKey.FieldVolatileSize   , SMBIOSStructureFieldKind.QWord, Version32);
            Q(definitions, SMBIOSStructureType.MemoryDevice, 0x44, SMBIOSFieldNameKey.FieldCacheSize      , SMBIOSStructureFieldKind.QWord, Version32);
            Q(definitions, SMBIOSStructureType.MemoryDevice, 0x4C, SMBIOSFieldNameKey.FieldLogicalSize    , SMBIOSStructureFieldKind.QWord, Version32);

            D(definitions, SMBIOSStructureType.MemoryDevice, 0x54, SMBIOSFieldNameKey.FieldExtendedSpeed                , SMBIOSStructureFieldKind.DWord, Version33);
            D(definitions, SMBIOSStructureType.MemoryDevice, 0x58, SMBIOSFieldNameKey.FieldExtendedConfiguredMemorySpeed, SMBIOSStructureFieldKind.DWord, Version33);

            W(definitions, SMBIOSStructureType.MemoryDevice, 0x5C, SMBIOSFieldNameKey.FieldPMIC0ManufacturerID, SMBIOSStructureFieldKind.Identifier, Version37);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x5E, SMBIOSFieldNameKey.FieldPMIC0RevisionNumber, SMBIOSStructureFieldKind.Identifier, Version37);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x60, SMBIOSFieldNameKey.FieldRCDManufacturerID  , SMBIOSStructureFieldKind.Identifier, Version37);
            W(definitions, SMBIOSStructureType.MemoryDevice, 0x62, SMBIOSFieldNameKey.FieldRCDRevisionNumber  , SMBIOSStructureFieldKind.Identifier, Version37);
        }

        /// <summary>
        /// Processes define type 18 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType18(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.MemoryErrorInformation32Bit, 0x04, SMBIOSFieldNameKey.FieldErrorType       , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.MemoryErrorInformation32Bit, 0x05, SMBIOSFieldNameKey.FieldErrorGranularity, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.MemoryErrorInformation32Bit, 0x06, SMBIOSFieldNameKey.FieldErrorOperation  , SMBIOSStructureFieldKind.Enumeration);

            D(definitions, SMBIOSStructureType.MemoryErrorInformation32Bit, 0x07, SMBIOSFieldNameKey.FieldVendorSyndrome         );
            D(definitions, SMBIOSStructureType.MemoryErrorInformation32Bit, 0x0B, SMBIOSFieldNameKey.FieldMemoryArrayErrorAddress);
            D(definitions, SMBIOSStructureType.MemoryErrorInformation32Bit, 0x0F, SMBIOSFieldNameKey.FieldDeviceErrorAddress     );
            D(definitions, SMBIOSStructureType.MemoryErrorInformation32Bit, 0x13, SMBIOSFieldNameKey.FieldErrorResolution        );
        }

        /// <summary>
        /// Processes define type 19 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType19(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            D(definitions, SMBIOSStructureType.MemoryArrayMappedAddress, 0x04, SMBIOSFieldNameKey.FieldStartingAddress);
            D(definitions, SMBIOSStructureType.MemoryArrayMappedAddress, 0x08, SMBIOSFieldNameKey.FieldEndingAddress  );

            H(definitions, SMBIOSStructureType.MemoryArrayMappedAddress, 0x0C, SMBIOSFieldNameKey.FieldMemoryArrayHandle);

            B(definitions, SMBIOSStructureType.MemoryArrayMappedAddress, 0x0E, SMBIOSFieldNameKey.FieldPartitionWidth);

            Q(definitions, SMBIOSStructureType.MemoryArrayMappedAddress, 0x0F, SMBIOSFieldNameKey.FieldExtendedStartingAddress, SMBIOSStructureFieldKind.QWord, Version27);
            Q(definitions, SMBIOSStructureType.MemoryArrayMappedAddress, 0x17, SMBIOSFieldNameKey.FieldExtendedEndingAddress  , SMBIOSStructureFieldKind.QWord, Version27);
        }

        /// <summary>
        /// Processes define type 20 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType20(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            D(definitions, SMBIOSStructureType.MemoryDeviceMappedAddress, 0x04, SMBIOSFieldNameKey.FieldStartingAddress);
            D(definitions, SMBIOSStructureType.MemoryDeviceMappedAddress, 0x08, SMBIOSFieldNameKey.FieldEndingAddress  );

            H(definitions, SMBIOSStructureType.MemoryDeviceMappedAddress, 0x0C, SMBIOSFieldNameKey.FieldMemoryDeviceHandle            );
            H(definitions, SMBIOSStructureType.MemoryDeviceMappedAddress, 0x0E, SMBIOSFieldNameKey.FieldMemoryArrayMappedAddressHandle);

            B(definitions, SMBIOSStructureType.MemoryDeviceMappedAddress, 0x10, SMBIOSFieldNameKey.FieldPartitionRowPosition);
            B(definitions, SMBIOSStructureType.MemoryDeviceMappedAddress, 0x11, SMBIOSFieldNameKey.FieldInterleavePosition  );
            B(definitions, SMBIOSStructureType.MemoryDeviceMappedAddress, 0x12, SMBIOSFieldNameKey.FieldInterleavedDataDepth);

            Q(definitions, SMBIOSStructureType.MemoryDeviceMappedAddress, 0x13, SMBIOSFieldNameKey.FieldExtendedStartingAddress, SMBIOSStructureFieldKind.QWord, Version27);
            Q(definitions, SMBIOSStructureType.MemoryDeviceMappedAddress, 0x1B, SMBIOSFieldNameKey.FieldExtendedEndingAddress  , SMBIOSStructureFieldKind.QWord, Version27);
        }

        /// <summary>
        /// Processes define type 21 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType21(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.BuiltInPointingDevice, 0x04, SMBIOSFieldNameKey.FieldType     , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.BuiltInPointingDevice, 0x05, SMBIOSFieldNameKey.FieldInterface, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.BuiltInPointingDevice, 0x06, SMBIOSFieldNameKey.FieldButtons);
        }

        /// <summary>
        /// Processes define type 22 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType22(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.PortableBattery, 0x04, SMBIOSFieldNameKey.FieldLocation       );
            S(definitions, SMBIOSStructureType.PortableBattery, 0x05, SMBIOSFieldNameKey.FieldManufacturer   );
            S(definitions, SMBIOSStructureType.PortableBattery, 0x06, SMBIOSFieldNameKey.FieldManufactureDate);
            S(definitions, SMBIOSStructureType.PortableBattery, 0x07, SMBIOSFieldNameKey.FieldSerialNumber   );
            S(definitions, SMBIOSStructureType.PortableBattery, 0x08, SMBIOSFieldNameKey.FieldDeviceName     );

            B(definitions, SMBIOSStructureType.PortableBattery, 0x09, SMBIOSFieldNameKey.FieldDeviceChemistry, SMBIOSStructureFieldKind.Enumeration);

            W(definitions, SMBIOSStructureType.PortableBattery, 0x0A, SMBIOSFieldNameKey.FieldDesignCapacity);
            W(definitions, SMBIOSStructureType.PortableBattery, 0x0C, SMBIOSFieldNameKey.FieldDesignVoltage );

            S(definitions, SMBIOSStructureType.PortableBattery, 0x0E, SMBIOSFieldNameKey.FieldSBDSVersionNumber);

            B(definitions, SMBIOSStructureType.PortableBattery, 0x0F, SMBIOSFieldNameKey.FieldMaximumError);

            W(definitions, SMBIOSStructureType.PortableBattery, 0x10, SMBIOSFieldNameKey.FieldSBDSSerialNumber   , SMBIOSStructureFieldKind.Word, Version22);
            W(definitions, SMBIOSStructureType.PortableBattery, 0x12, SMBIOSFieldNameKey.FieldSBDSManufactureDate, SMBIOSStructureFieldKind.Word, Version22);

            S(definitions, SMBIOSStructureType.PortableBattery, 0x14, SMBIOSFieldNameKey.FieldSBDSDeviceChemistry, Version22);

            B(definitions, SMBIOSStructureType.PortableBattery, 0x15, SMBIOSFieldNameKey.FieldDesignCapacityMultiplier, SMBIOSStructureFieldKind.Byte, Version22);

            D(definitions, SMBIOSStructureType.PortableBattery, 0x16, SMBIOSFieldNameKey.FieldOEMspecific, SMBIOSStructureFieldKind.DWord, Version22);
        }

        /// <summary>
        /// Processes define type 23 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType23(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.SystemReset, 0x04, SMBIOSFieldNameKey.FieldCapabilities, SMBIOSStructureFieldKind.Flags);

            W(definitions, SMBIOSStructureType.SystemReset, 0x05, SMBIOSFieldNameKey.FieldResetCount   );
            W(definitions, SMBIOSStructureType.SystemReset, 0x07, SMBIOSFieldNameKey.FieldResetLimit   );
            W(definitions, SMBIOSStructureType.SystemReset, 0x09, SMBIOSFieldNameKey.FieldTimerInterval);
            W(definitions, SMBIOSStructureType.SystemReset, 0x0B, SMBIOSFieldNameKey.FieldTimeout      );
        }

        /// <summary>
        /// Processes define type 24 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType24(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.HardwareSecurity, 0x04, SMBIOSFieldNameKey.FieldHardwareSecuritySettings, SMBIOSStructureFieldKind.Flags);
        }

        /// <summary>
        /// Processes define type 25 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType25(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.SystemPowerControls, 0x04, SMBIOSFieldNameKey.FieldNextScheduledPowerOnMonth     );
            B(definitions, SMBIOSStructureType.SystemPowerControls, 0x05, SMBIOSFieldNameKey.FieldNextScheduledPowerOnDayOfMonth);
            B(definitions, SMBIOSStructureType.SystemPowerControls, 0x06, SMBIOSFieldNameKey.FieldNextScheduledPowerOnHour      );
            B(definitions, SMBIOSStructureType.SystemPowerControls, 0x07, SMBIOSFieldNameKey.FieldNextScheduledPowerOnMinute    );
            B(definitions, SMBIOSStructureType.SystemPowerControls, 0x08, SMBIOSFieldNameKey.FieldNextScheduledPowerOnSecond    );
        }

        /// <summary>
        /// Processes define probe type for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="structureType">The structure type used by the operation.</param>
        private static void DefineProbeType(
            IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions,
            SMBIOSStructureType structureType)
        {
            S(definitions, structureType, 0x04, SMBIOSFieldNameKey.FieldDescription);

            B(definitions, structureType, 0x05, SMBIOSFieldNameKey.FieldLocationAndStatus, SMBIOSStructureFieldKind.Flags);

            W(definitions, structureType, 0x06, SMBIOSFieldNameKey.FieldMaximumValue);
            W(definitions, structureType, 0x08, SMBIOSFieldNameKey.FieldMinimumValue);
            W(definitions, structureType, 0x0A, SMBIOSFieldNameKey.FieldResolution  );
            W(definitions, structureType, 0x0C, SMBIOSFieldNameKey.FieldTolerance   );
            W(definitions, structureType, 0x0E, SMBIOSFieldNameKey.FieldAccuracy    );

            D(definitions, structureType, 0x10, SMBIOSFieldNameKey.FieldOEMDefined);

            W(definitions, structureType, 0x14, SMBIOSFieldNameKey.FieldNominalValue, SMBIOSStructureFieldKind.Word, Version23);
        }

        /// <summary>
        /// Processes define cooling device for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineCoolingDevice(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            H(definitions, SMBIOSStructureType.CoolingDevice, 0x04, SMBIOSFieldNameKey.FieldTemperatureProbeHandle);

            B(definitions, SMBIOSStructureType.CoolingDevice, 0x06, SMBIOSFieldNameKey.FieldDeviceTypeAndStatus, SMBIOSStructureFieldKind.Flags);
            B(definitions, SMBIOSStructureType.CoolingDevice, 0x07, SMBIOSFieldNameKey.FieldCoolingUnitGroup);

            D(definitions, SMBIOSStructureType.CoolingDevice, 0x08, SMBIOSFieldNameKey.FieldOEMDefined);

            W(definitions, SMBIOSStructureType.CoolingDevice, 0x0C, SMBIOSFieldNameKey.FieldNominalSpeed);

            S(definitions, SMBIOSStructureType.CoolingDevice, 0x0E, SMBIOSFieldNameKey.FieldDescription, Version27);
        }

        /// <summary>
        /// Processes define type 30 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType30(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.OutOfBandRemoteAccess, 0x04, SMBIOSFieldNameKey.FieldManufacturerName);

            B(definitions, SMBIOSStructureType.OutOfBandRemoteAccess, 0x05, SMBIOSFieldNameKey.FieldConnections, SMBIOSStructureFieldKind.Flags);
        }

        /// <summary>
        /// Processes define type 32 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType32(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            F(definitions, SMBIOSStructureType.SystemBootInformation, 0x04, 6, SMBIOSFieldNameKey.FieldReserved, SMBIOSStructureFieldKind.Bytes);

            B(definitions, SMBIOSStructureType.SystemBootInformation, 0x0A, SMBIOSFieldNameKey.FieldBootStatus, SMBIOSStructureFieldKind.Enumeration);
        }

        /// <summary>
        /// Processes define type 33 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType33(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.MemoryErrorInformation64Bit, 0x04, SMBIOSFieldNameKey.FieldErrorType       , SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.MemoryErrorInformation64Bit, 0x05, SMBIOSFieldNameKey.FieldErrorGranularity, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.MemoryErrorInformation64Bit, 0x06, SMBIOSFieldNameKey.FieldErrorOperation  , SMBIOSStructureFieldKind.Enumeration);

            D(definitions, SMBIOSStructureType.MemoryErrorInformation64Bit, 0x07, SMBIOSFieldNameKey.FieldVendorSyndrome);

            Q(definitions, SMBIOSStructureType.MemoryErrorInformation64Bit, 0x0B, SMBIOSFieldNameKey.FieldMemoryArrayErrorAddress);
            Q(definitions, SMBIOSStructureType.MemoryErrorInformation64Bit, 0x13, SMBIOSFieldNameKey.FieldDeviceErrorAddress     );

            D(definitions, SMBIOSStructureType.MemoryErrorInformation64Bit, 0x1B, SMBIOSFieldNameKey.FieldErrorResolution);
        }

        /// <summary>
        /// Processes define type 34 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType34(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.ManagementDevice, 0x04, SMBIOSFieldNameKey.FieldDescription);

            B(definitions, SMBIOSStructureType.ManagementDevice, 0x05, SMBIOSFieldNameKey.FieldType, SMBIOSStructureFieldKind.Enumeration);

            D(definitions, SMBIOSStructureType.ManagementDevice, 0x06, SMBIOSFieldNameKey.FieldAddress);

            B(definitions, SMBIOSStructureType.ManagementDevice, 0x0A, SMBIOSFieldNameKey.FieldAddressType, SMBIOSStructureFieldKind.Enumeration);
        }

        /// <summary>
        /// Processes define type 35 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType35(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.ManagementDeviceComponent, 0x04, SMBIOSFieldNameKey.FieldDescription);

            H(definitions, SMBIOSStructureType.ManagementDeviceComponent, 0x05, SMBIOSFieldNameKey.FieldManagementDeviceHandle);
            H(definitions, SMBIOSStructureType.ManagementDeviceComponent, 0x07, SMBIOSFieldNameKey.FieldComponentHandle       );
            H(definitions, SMBIOSStructureType.ManagementDeviceComponent, 0x09, SMBIOSFieldNameKey.FieldThresholdHandle       );
        }

        /// <summary>
        /// Processes define type 36 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType36(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            W(definitions, SMBIOSStructureType.ManagementDeviceThresholdData, 0x04, SMBIOSFieldNameKey.FieldLowerNoncriticalThreshold   );
            W(definitions, SMBIOSStructureType.ManagementDeviceThresholdData, 0x06, SMBIOSFieldNameKey.FieldUpperNoncriticalThreshold   );
            W(definitions, SMBIOSStructureType.ManagementDeviceThresholdData, 0x08, SMBIOSFieldNameKey.FieldLowerCriticalThreshold      );
            W(definitions, SMBIOSStructureType.ManagementDeviceThresholdData, 0x0A, SMBIOSFieldNameKey.FieldUpperCriticalThreshold      );
            W(definitions, SMBIOSStructureType.ManagementDeviceThresholdData, 0x0C, SMBIOSFieldNameKey.FieldLowerNonrecoverableThreshold);
            W(definitions, SMBIOSStructureType.ManagementDeviceThresholdData, 0x0E, SMBIOSFieldNameKey.FieldUpperNonrecoverableThreshold);
        }

        /// <summary>
        /// Processes define type 37 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType37(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.MemoryChannel, 0x04, SMBIOSFieldNameKey.FieldChannelType, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.MemoryChannel, 0x05, SMBIOSFieldNameKey.FieldMaximumChannelLoad);
            B(definitions, SMBIOSStructureType.MemoryChannel, 0x06, SMBIOSFieldNameKey.FieldMemoryDeviceCount );
        }

        /// <summary>
        /// Processes define type 38 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType38(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.IPMIDeviceInformation, 0x04, SMBIOSFieldNameKey.FieldInterfaceType, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.IPMIDeviceInformation, 0x05, SMBIOSFieldNameKey.FieldSpecificationRevision );
            B(definitions, SMBIOSStructureType.IPMIDeviceInformation, 0x06, SMBIOSFieldNameKey.FieldI2CSlaveAddress       );
            B(definitions, SMBIOSStructureType.IPMIDeviceInformation, 0x07, SMBIOSFieldNameKey.FieldNVStorageDeviceAddress);

            Q(definitions, SMBIOSStructureType.IPMIDeviceInformation, 0x08, SMBIOSFieldNameKey.FieldBaseAddress, SMBIOSStructureFieldKind.Flags);

            B(definitions, SMBIOSStructureType.IPMIDeviceInformation, 0x10, SMBIOSFieldNameKey.FieldBaseAddressModifierInterruptInfo, SMBIOSStructureFieldKind.Flags);
            B(definitions, SMBIOSStructureType.IPMIDeviceInformation, 0x11, SMBIOSFieldNameKey.FieldInterruptNumber);
        }

        /// <summary>
        /// Processes define type 39 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType39(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.SystemPowerSupply, 0x04, SMBIOSFieldNameKey.FieldPowerUnitGroup);

            S(definitions, SMBIOSStructureType.SystemPowerSupply, 0x05, SMBIOSFieldNameKey.FieldLocation       );
            S(definitions, SMBIOSStructureType.SystemPowerSupply, 0x06, SMBIOSFieldNameKey.FieldDeviceName     );
            S(definitions, SMBIOSStructureType.SystemPowerSupply, 0x07, SMBIOSFieldNameKey.FieldManufacturer   );
            S(definitions, SMBIOSStructureType.SystemPowerSupply, 0x08, SMBIOSFieldNameKey.FieldSerialNumber   );
            S(definitions, SMBIOSStructureType.SystemPowerSupply, 0x09, SMBIOSFieldNameKey.FieldAssetTagNumber );
            S(definitions, SMBIOSStructureType.SystemPowerSupply, 0x0A, SMBIOSFieldNameKey.FieldModelPartNumber);
            S(definitions, SMBIOSStructureType.SystemPowerSupply, 0x0B, SMBIOSFieldNameKey.FieldRevisionLevel  );

            W(definitions, SMBIOSStructureType.SystemPowerSupply, 0x0C, SMBIOSFieldNameKey.FieldMaximumPowerCapacity);
            W(definitions, SMBIOSStructureType.SystemPowerSupply, 0x0E, SMBIOSFieldNameKey.FieldPowerSupplyCharacteristics, SMBIOSStructureFieldKind.Flags);

            H(definitions, SMBIOSStructureType.SystemPowerSupply, 0x10, SMBIOSFieldNameKey.FieldInputVoltageProbeHandle);
            H(definitions, SMBIOSStructureType.SystemPowerSupply, 0x12, SMBIOSFieldNameKey.FieldCoolingDeviceHandle    );
            H(definitions, SMBIOSStructureType.SystemPowerSupply, 0x14, SMBIOSFieldNameKey.FieldInputCurrentProbeHandle);
        }

        /// <summary>
        /// Processes define type 40 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType40(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.AdditionalInformation, 0x04, SMBIOSFieldNameKey.FieldNumberOfAdditionalInformationEntries);
        }

        /// <summary>
        /// Processes define type 41 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType41(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.OnboardDevicesExtendedInformation, 0x04, SMBIOSFieldNameKey.FieldReferenceDesignation);

            B(definitions, SMBIOSStructureType.OnboardDevicesExtendedInformation, 0x05, SMBIOSFieldNameKey.FieldDeviceType, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.OnboardDevicesExtendedInformation, 0x06, SMBIOSFieldNameKey.FieldDeviceTypeInstance);

            W(definitions, SMBIOSStructureType.OnboardDevicesExtendedInformation, 0x07, SMBIOSFieldNameKey.FieldSegmentGroupNumber);

            B(definitions, SMBIOSStructureType.OnboardDevicesExtendedInformation, 0x09, SMBIOSFieldNameKey.FieldBusNumber           );
            B(definitions, SMBIOSStructureType.OnboardDevicesExtendedInformation, 0x0A, SMBIOSFieldNameKey.FieldDeviceFunctionNumber);
        }

        /// <summary>
        /// Processes define type 42 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType42(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            B(definitions, SMBIOSStructureType.ManagementControllerHostInterface, 0x04, SMBIOSFieldNameKey.FieldHostInterfaceType, SMBIOSStructureFieldKind.Enumeration);
            B(definitions, SMBIOSStructureType.ManagementControllerHostInterface, 0x05, SMBIOSFieldNameKey.FieldHostInterfaceDataLength);
        }

        /// <summary>
        /// Processes define type 43 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType43(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            F(definitions, SMBIOSStructureType.TPMDevice, 0x04, 4, SMBIOSFieldNameKey.FieldVendorID, SMBIOSStructureFieldKind.Identifier, Version31);

            B(definitions, SMBIOSStructureType.TPMDevice, 0x08, SMBIOSFieldNameKey.FieldMajorSpecificationVersion, SMBIOSStructureFieldKind.Byte, Version31);
            B(definitions, SMBIOSStructureType.TPMDevice, 0x09, SMBIOSFieldNameKey.FieldMinorSpecificationVersion, SMBIOSStructureFieldKind.Byte, Version31);

            D(definitions, SMBIOSStructureType.TPMDevice, 0x0A, SMBIOSFieldNameKey.FieldFirmwareVersion1, SMBIOSStructureFieldKind.DWord, Version31);
            D(definitions, SMBIOSStructureType.TPMDevice, 0x0E, SMBIOSFieldNameKey.FieldFirmwareVersion2, SMBIOSStructureFieldKind.DWord, Version31);

            S(definitions, SMBIOSStructureType.TPMDevice, 0x12, SMBIOSFieldNameKey.FieldDescription, Version31);

            Q(definitions, SMBIOSStructureType.TPMDevice, 0x13, SMBIOSFieldNameKey.FieldCharacteristics, SMBIOSStructureFieldKind.Flags, Version31);

            D(definitions, SMBIOSStructureType.TPMDevice, 0x1B, SMBIOSFieldNameKey.FieldOEMDefined, SMBIOSStructureFieldKind.DWord, Version31);
        }

        /// <summary>
        /// Processes define type 44 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType44(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            H(definitions, SMBIOSStructureType.ProcessorAdditionalInformation, 0x04, SMBIOSFieldNameKey.FieldReferencedHandle, Version33);

            B(definitions, SMBIOSStructureType.ProcessorAdditionalInformation, 0x06, SMBIOSFieldNameKey.FieldProcessorSpecificBlockLength, SMBIOSStructureFieldKind.Byte       , Version33);
            B(definitions, SMBIOSStructureType.ProcessorAdditionalInformation, 0x07, SMBIOSFieldNameKey.FieldProcessorSpecificBlockType  , SMBIOSStructureFieldKind.Enumeration, Version33);
        }

        /// <summary>
        /// Processes define type 45 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType45(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            S(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x04, SMBIOSFieldNameKey.FieldFirmwareComponentName, Version35);
            S(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x05, SMBIOSFieldNameKey.FieldFirmwareVersion      , Version35);

            B(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x06, SMBIOSFieldNameKey.FieldVersionFormat, SMBIOSStructureFieldKind.Enumeration, Version35);

            S(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x07, SMBIOSFieldNameKey.FieldFirmwareID, Version35);

            B(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x08, SMBIOSFieldNameKey.FieldFirmwareIDFormat, SMBIOSStructureFieldKind.Enumeration, Version35);

            S(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x09, SMBIOSFieldNameKey.FieldReleaseDate                   , Version35);
            S(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x0A, SMBIOSFieldNameKey.FieldManufacturer                  , Version35);
            S(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x0B, SMBIOSFieldNameKey.FieldLowestSupportedFirmwareVersion, Version35);

            Q(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x0C, SMBIOSFieldNameKey.FieldImageSize, SMBIOSStructureFieldKind.QWord, Version35);

            W(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x14, SMBIOSFieldNameKey.FieldCharacteristics, SMBIOSStructureFieldKind.Flags, Version35);

            B(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x16, SMBIOSFieldNameKey.FieldState                       , SMBIOSStructureFieldKind.Enumeration, Version35);
            B(definitions, SMBIOSStructureType.FirmwareInventoryInformation, 0x17, SMBIOSFieldNameKey.FieldNumberOfAssociatedComponents, SMBIOSStructureFieldKind.Byte       , Version35);
        }

        /// <summary>
        /// Processes define type 46 for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        private static void DefineType46(IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions)
        {
            W(definitions, SMBIOSStructureType.StringProperty, 0x04, SMBIOSFieldNameKey.FieldStringPropertyID, SMBIOSStructureFieldKind.Identifier, Version35);

            S(definitions, SMBIOSStructureType.StringProperty, 0x06, SMBIOSFieldNameKey.FieldStringPropertyValue, Version35);

            H(definitions, SMBIOSStructureType.StringProperty, 0x07, SMBIOSFieldNameKey.FieldParentHandle, Version35);
        }

        /// <summary>
        /// Processes B for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        private static void B(
            IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions,
            SMBIOSStructureType structureType,
            int offset,
            SMBIOSFieldNameKey nameKey,
            SMBIOSStructureFieldKind fieldKind = SMBIOSStructureFieldKind.Byte,
            SMBIOSVersion? minimumVersion = null)
        {
            F(definitions, structureType, offset, 1, nameKey, fieldKind, minimumVersion);
        }

        /// <summary>
        /// Processes D for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        private static void D(
            IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions,
            SMBIOSStructureType structureType,
            int offset,
            SMBIOSFieldNameKey nameKey,
            SMBIOSStructureFieldKind fieldKind = SMBIOSStructureFieldKind.DWord,
            SMBIOSVersion? minimumVersion = null)
        {
            F(definitions, structureType, offset, 4, nameKey, fieldKind, minimumVersion);
        }

        /// <summary>
        /// Processes F for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        private static void F(
            IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions,
            SMBIOSStructureType structureType,
            int offset,
            int length,
            SMBIOSFieldNameKey nameKey,
            SMBIOSStructureFieldKind fieldKind,
            SMBIOSVersion? minimumVersion = null)
        {
            AddDefinition(
                definitions,
                structureType,
                offset,
                length,
                nameKey,
                fieldKind,
                minimumVersion ?? GetStructureMinimumVersion(structureType));
        }

        /// <summary>
        /// Retrieves structure minimum version.
        /// </summary>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <returns>The requested structure minimum version.</returns>
        private static SMBIOSVersion GetStructureMinimumVersion(SMBIOSStructureType structureType)
        {
            switch (structureType)
            {
                case SMBIOSStructureType.PhysicalMemoryArray:
                case SMBIOSStructureType.MemoryDevice:
                case SMBIOSStructureType.MemoryErrorInformation32Bit:
                case SMBIOSStructureType.MemoryArrayMappedAddress:
                case SMBIOSStructureType.MemoryDeviceMappedAddress:
                case SMBIOSStructureType.BuiltInPointingDevice:
                case SMBIOSStructureType.PortableBattery:
                    return Version21;
                case SMBIOSStructureType.SystemReset:
                case SMBIOSStructureType.HardwareSecurity:
                case SMBIOSStructureType.SystemPowerControls:
                case SMBIOSStructureType.VoltageProbe:
                case SMBIOSStructureType.CoolingDevice:
                case SMBIOSStructureType.TemperatureProbe:
                case SMBIOSStructureType.ElectricalCurrentProbe:
                case SMBIOSStructureType.OutOfBandRemoteAccess:
                case SMBIOSStructureType.Inactive:
                case SMBIOSStructureType.EndOfTable:
                    return Version22;
                case SMBIOSStructureType.BootIntegrityServicesEntryPoint:
                case SMBIOSStructureType.SystemBootInformation:
                case SMBIOSStructureType.MemoryErrorInformation64Bit:
                case SMBIOSStructureType.ManagementDevice:
                case SMBIOSStructureType.ManagementDeviceComponent:
                case SMBIOSStructureType.ManagementDeviceThresholdData:
                case SMBIOSStructureType.MemoryChannel:
                case SMBIOSStructureType.IPMIDeviceInformation:
                case SMBIOSStructureType.SystemPowerSupply:
                    return Version23;
                case SMBIOSStructureType.AdditionalInformation:
                case SMBIOSStructureType.OnboardDevicesExtendedInformation:
                    return Version26;
                case SMBIOSStructureType.ManagementControllerHostInterface:
                    return Version27;
                case SMBIOSStructureType.TPMDevice:
                    return Version31;
                case SMBIOSStructureType.ProcessorAdditionalInformation:
                    return Version33;
                case SMBIOSStructureType.FirmwareInventoryInformation:
                case SMBIOSStructureType.StringProperty:
                    return Version35;
                default:
                    return Version20;
            }
        }

        /// <summary>
        /// Processes H for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        private static void H(
            IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions,
            SMBIOSStructureType structureType,
            int offset,
            SMBIOSFieldNameKey nameKey,
            SMBIOSVersion? minimumVersion = null)
        {
            W(definitions, structureType, offset, nameKey, SMBIOSStructureFieldKind.Handle, minimumVersion);
        }

        /// <summary>
        /// Processes Q for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        private static void Q(
            IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions,
            SMBIOSStructureType structureType,
            int offset,
            SMBIOSFieldNameKey nameKey,
            SMBIOSStructureFieldKind fieldKind = SMBIOSStructureFieldKind.QWord,
            SMBIOSVersion? minimumVersion = null)
        {
            F(definitions, structureType, offset, 8, nameKey, fieldKind, minimumVersion);
        }

        /// <summary>
        /// Processes S for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        private static void S(
            IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions,
            SMBIOSStructureType structureType,
            int offset,
            SMBIOSFieldNameKey nameKey,
            SMBIOSVersion? minimumVersion = null)
        {
            B(definitions, structureType, offset, nameKey, SMBIOSStructureFieldKind.String, minimumVersion);
        }

        /// <summary>
        /// Processes W for the SMBIOS structure field component.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        private static void W(
            IDictionary<byte, List<SMBIOSStructureFieldDefinition>> definitions,
            SMBIOSStructureType structureType,
            int offset,
            SMBIOSFieldNameKey nameKey,
            SMBIOSStructureFieldKind fieldKind = SMBIOSStructureFieldKind.Word,
            SMBIOSVersion? minimumVersion = null)
        {
            F(definitions, structureType, offset, 2, nameKey, fieldKind, minimumVersion);
        }

        /// <summary>
        /// Formats bytes.
        /// </summary>
        /// <param name="bytes">The bytes used by the operation.</param>
        /// <returns>The formatted bytes text.</returns>
        private static string FormatBytes(IReadOnlyList<byte> bytes)
        {
            return string.Join(" ", bytes.Select(value => value.ToString("X2", CultureInfo.InvariantCulture)).ToArray());
        }

        /// <summary>
        /// Formats field raw value.
        /// </summary>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="definition">The definition used by the operation.</param>
        /// <returns>The formatted field raw value text.</returns>
        private static string FormatFieldRawValue(SMBIOSStructure structure, SMBIOSStructureFieldDefinition definition)
        {
            var bytes = structure.ReadBytes(definition.Offset, definition.Length);

            return FormatBytes(bytes);
        }

        /// <summary>
        /// Formats field value.
        /// </summary>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="definition">The definition used by the operation.</param>
        /// <returns>The formatted field value text.</returns>
        private static string FormatFieldValue(SMBIOSStructure structure, SMBIOSStructureFieldDefinition definition)
        {
            // SMBIOS integers are little-endian. Select the reader by both declared kind and encoded field width so
            // flags/enumerations retain their full numeric range.
            switch (definition.FieldKind)
            {
                case SMBIOSStructureFieldKind.String:
                    return FormatStringField(structure, definition.Offset);
                case SMBIOSStructureFieldKind.Handle:
                    return StringUtilities.FormatHex(structure.ReadUInt16(definition.Offset));
                case SMBIOSStructureFieldKind.UUID:
                    return FormatUUID(structure.ReadBytes(definition.Offset, definition.Length));
                case SMBIOSStructureFieldKind.Bytes:
                    return FormatBytes(structure.ReadBytes(definition.Offset, definition.Length));
                case SMBIOSStructureFieldKind.QWord:
                case SMBIOSStructureFieldKind.Flags when definition.Length == 8:
                    return FormatInteger(structure.ReadUInt64(definition.Offset));
                case SMBIOSStructureFieldKind.DWord:
                case SMBIOSStructureFieldKind.Flags when definition.Length == 4:
                    return FormatInteger(structure.ReadUInt32(definition.Offset));
                case SMBIOSStructureFieldKind.Word:
                case SMBIOSStructureFieldKind.Enumeration when definition.Length == 2:
                case SMBIOSStructureFieldKind.Flags when definition.Length == 2:
                    return FormatInteger(structure.ReadUInt16(definition.Offset));
                default:
                    return FormatInteger(structure.ReadByte(definition.Offset));
            }
        }

        /// <summary>
        /// Formats integer.
        /// </summary>
        /// <param name="value">The value to use for format integer.</param>
        /// <returns>The formatted integer text.</returns>
        private static string FormatInteger(ulong value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats offset.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The formatted offset text.</returns>
        private static string FormatOffset(int offset)
        {
            return "0x" + offset.ToString("X2", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats string field.
        /// </summary>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The formatted string field text.</returns>
        private static string FormatStringField(SMBIOSStructure structure, int offset)
        {
            var stringIndex = structure.ReadByte(offset);
            var value       = structure.GetString(stringIndex);

            // Retain the original index when firmware references a missing string; an empty value alone would hide
            // whether the field was deliberately zero or corrupt.
            return string.IsNullOrEmpty(value)
                 ? "(string " + stringIndex.ToString(CultureInfo.InvariantCulture) + ")"
                 : value;
        }

        /// <summary>
        /// Formats UUID.
        /// </summary>
        /// <param name="bytes">The bytes used by the operation.</param>
        /// <returns>The formatted UUID text.</returns>
        private static string FormatUUID(byte[] bytes)
        {
            if (bytes == null || bytes.Length != 16)
            {
                return FormatBytes(bytes ?? Array.Empty<byte>());
            }

            var allZero = bytes.All(value => value == 0x00);
            var allOne  = bytes.All(value => value == 0xFF);

            if (allZero)
            {
                // SMBIOS defines all-zero and all-ones UUIDs as distinct sentinel states.
                return "(not present)";
            }

            if (allOne)
            {
                return "(not settable)";
            }

            return new Guid(bytes).ToString();
        }

        /// <summary>
        /// Processes mark covered for the SMBIOS structure field component.
        /// </summary>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        private static void MarkCovered(ISet<int> coveredOffsets, int offset, int length)
        {
            // Byte-level coverage handles adjacent and partially variable layouts without interval bookkeeping.
            for (int index = 0; index < length; ++index)
            {
                coveredOffsets.Add(offset + index);
            }
        }

        /// <summary>
        /// Attempts to add field.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="coveredOffsets">The covered offsets used by the operation.</param>
        /// <param name="definition">The definition used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryAddField(
            List<SMBIOSStructureField> fields,
            SMBIOSStructure structure,
            ISet<int> coveredOffsets,
            SMBIOSStructureFieldDefinition definition,
            SMBIOSVersion version)
        {
            // Require the complete declared field. Partial reads would decode plausible but incorrect values from
            // truncated firmware structures.
            if (!IsSupportedVersion(version, definition.MinimumVersion)
             || definition.Offset < 0
             || definition.Length <= 0
             || definition.Offset > structure.FormattedData.Count - definition.Length)
            {
                return false;
            }

            fields.Add(
                new SMBIOSStructureField(
                    definition.NameKey,
                    definition.Offset,
                    definition.Length,
                    definition.FieldKind,
                    FormatFieldValue(structure, definition),
                    FormatFieldRawValue(structure, definition),
                    definition.MinimumVersion));

            // Mark coverage only after formatting succeeds and the field is committed to the result.
            MarkCovered(coveredOffsets, definition.Offset, definition.Length);

            return true;
        }

        /// <summary>
        /// Determines whether supported version.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSupportedVersion(SMBIOSVersion version, SMBIOSVersion minimumVersion)
        {
            return version >= minimumVersion;
        }

        #endregion
    }
}
