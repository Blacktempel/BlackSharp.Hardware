// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SMBIOS.Parsing;
using BlackSharp.Hardware.SMBIOS.Reader;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.SMBIOS.Reporting
{
    /// <summary>
    /// Provides the SMBIOS report builder implementation used by the hardware monitoring system.
    /// </summary>
    public static class SMBIOSReportBuilder
    {
        #region Fields

        /// <summary>
        /// Defines the fixed empty value value used by this component.
        /// </summary>
        private const string EmptyValue     = "(empty)";

        /// <summary>
        /// Defines the fixed null value value used by this component.
        /// </summary>
        private const string NullValue      = "(null)";

        /// <summary>
        /// Defines the fixed hex bytes per row value used by this component.
        /// </summary>
        private const int    HexBytesPerRow = 16;

        #endregion

        #region Public

        /// <summary>
        /// Formats the supplied SMBIOS data as a standalone report.
        /// </summary>
        /// <param name="data">The SMBIOS data, or <see langword="null"/> to render an empty table.</param>
        /// <returns>The formatted SMBIOS report.</returns>
        public static string Build(SMBIOSData data)
        {
            var builder = new StringBuilder();

            Append(builder, data);

            return builder.ToString();
        }

        /// <summary>
        /// Reads the system SMBIOS data and formats it as a standalone report.
        /// </summary>
        /// <returns>The formatted SMBIOS report.</returns>
        public static string BuildCurrent()
        {
            return Build(SMBIOSReaderFactory.Instance.GetSMBIOSData());
        }

        /// <summary>
        /// Appends an SMBIOS section to an existing report buffer.
        /// </summary>
        /// <param name="builder">The destination report buffer.</param>
        /// <param name="data">The SMBIOS data, or <see langword="null"/> to render an empty table.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder"/> is <see langword="null"/>.</exception>
        public static void Append(StringBuilder builder, SMBIOSData data)
        {
            if (builder == null)
            {
                throw new ArgumentNullException(nameof(builder));
            }

            data ??= SMBIOSData.Empty;

            builder.AppendLine("SMBIOS");

            StringBuilderUtilities.AppendLine(builder, 1, nameof(data.Version            ) + ": " + data.Version                           );
            StringBuilderUtilities.AppendLine(builder, 1, "DMIRevision: 0x" + data.DMIRevision.ToString("X2", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(data.Used20CallingMethod) + ": " + data.Used20CallingMethod               );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(data.IsEmpty            ) + ": " + data.IsEmpty                           );
            StringBuilderUtilities.AppendLine(builder, 1, "TableLength: "    + data.TableData.Count .ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, "StructureCount: " + data.Structures.Count.ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, "BaseboardCount: " + data.Baseboards.Count.ToString(CultureInfo.InvariantCulture));

            AppendBaseboards(builder, data);

            StringBuilderUtilities.AppendLine(builder, 1, "TableData");

            AppendHexDump(builder, data.TableData, 2);

            AppendUnstructuredSMBIOSData(builder, data);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes append unstructured SMBIOS data for the SMBIOS report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        private static void AppendUnstructuredSMBIOSData(StringBuilder builder, SMBIOSData data)
        {
            var unstructuredStructures = data.Structures
                .Select((structure, index) => new KeyValuePair<int, SMBIOSStructure>(index, structure))
                .Where(item => !SMBIOSStructureFieldParser.IsStandardizedStructureType(item.Value.Type))
                .ToList();

            if (unstructuredStructures.Count == 0)
            {
                return;
            }

            StringBuilderUtilities.AppendLine(builder, 1, "UnstructuredSMBIOSData");

            foreach (var item in unstructuredStructures)
            {
                AppendUnstructuredStructure(builder, item.Value, item.Key, 2);
            }
        }

        /// <summary>
        /// Processes append baseboard for the SMBIOS report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="baseboard">The baseboard used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendBaseboard(StringBuilder builder, SMBIOSBaseboardInformation baseboard, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel    , "- Baseboard"                                                                                       );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.Handle                ) + ": " + StringUtilities.FormatHex(baseboard.Handle       ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.Manufacturer          ) + ": " + FormatText(baseboard.Manufacturer     )           );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.ProductName           ) + ": " + FormatText(baseboard.ProductName      )           );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.Version               ) + ": " + FormatText(baseboard.Version          )           );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.SerialNumber          ) + ": " + FormatText(baseboard.SerialNumber     )           );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.AssetTag              ) + ": " + FormatText(baseboard.AssetTag         )           );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.FeatureFlags          ) + ": " + baseboard.FeatureFlags                            );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.LocationInChassis     ) + ": " + FormatText(baseboard.LocationInChassis)           );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.ChassisHandle         ) + ": " + StringUtilities.FormatHex(baseboard.ChassisHandle));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.BoardType             ) + ": " + baseboard.BoardType                               );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.IsHostingBoard        ) + ": " + baseboard.IsHostingBoard                          );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(baseboard.ContainedObjectHandles) + ": " + FormatHandles(baseboard.ContainedObjectHandles)   );
        }

        /// <summary>
        /// Processes append baseboards for the SMBIOS report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        private static void AppendBaseboards(StringBuilder builder, SMBIOSData data)
        {
            // Report the selected primary board separately for quick diagnostics, then retain the complete firmware
            // list because systems can legitimately describe multiple daughterboards.
            StringBuilderUtilities.AppendLine(builder, 1, "PrimaryBaseboard");

            if (data.PrimaryBaseboard == null)
            {
                StringBuilderUtilities.AppendLine(builder, 2, NullValue);
            }
            else
            {
                AppendBaseboard(builder, data.PrimaryBaseboard, 2);
            }

            StringBuilderUtilities.AppendLine(builder, 1, "Baseboards");

            if (data.Baseboards.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, 2, EmptyValue);

                return;
            }

            foreach (var baseboard in data.Baseboards)
            {
                AppendBaseboard(builder, baseboard, 2);
            }
        }

        /// <summary>
        /// Processes append hex dump for the SMBIOS report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendHexDump(StringBuilder builder, IReadOnlyList<byte> data, int indentationLevel)
        {
            if (data == null || data.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel, EmptyValue);

                return;
            }

            // Format fixed-width hexadecimal rows and preserve indentation for nested SMBIOS report sections.
            for (int rowOffset = 0; rowOffset < data.Count; rowOffset += HexBytesPerRow)
            {
                builder.Append(' ', Math.Max(0, indentationLevel) * 2);
                builder.Append(rowOffset.ToString("X4", CultureInfo.InvariantCulture));
                builder.Append(':');

                // Append the hexadecimal byte columns and pad an incomplete final row.
                for (int column = 0; column < HexBytesPerRow; ++column)
                {
                    var index = rowOffset + column;

                    builder.Append(' ');

                    if (index < data.Count)
                    {
                        builder.Append(data[index].ToString("X2", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append("  ");
                    }
                }

                builder.Append("  ");

                // Append the printable ASCII representation for each byte present in the row.
                for (int column = 0; column < HexBytesPerRow; ++column)
                {
                    var index = rowOffset + column;

                    if (index >= data.Count)
                    {
                        break;
                    }

                    byte value = data[index];

                    builder.Append(value >= 0x20 && value <= 0x7E ? (char)value : '.');
                }

                builder.AppendLine();
            }
        }

        /// <summary>
        /// Processes append unstructured structure for the SMBIOS report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="structureIndex">The structure index used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendUnstructuredStructure(
            StringBuilder builder,
            SMBIOSStructure structure,
            int structureIndex,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel    , "- Structure #" + structureIndex.ToString(CultureInfo.InvariantCulture)                         );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(structure.Type         ) + ": " + structure.Type  .ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(structure.StructureType) + ": " + structure.StructureType                                );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(structure.Handle       ) + ": " + StringUtilities.FormatHex(structure.Handle)            );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(structure.Length       ) + ": " + structure.Length.ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "FormattedLength: " + structure.FormattedData.Count.ToString(CultureInfo.InvariantCulture)      );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RawLength: "       + structure.RawData      .Count.ToString(CultureInfo.InvariantCulture)      );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "StringCount: "     + structure.Strings      .Count.ToString(CultureInfo.InvariantCulture)      );

            AppendUnstructuredStructureData(builder, structure, indentationLevel + 1);
        }

        /// <summary>
        /// Processes append strings for the SMBIOS report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="strings">The strings used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendStrings(StringBuilder builder, IReadOnlyList<string> strings, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "Strings");

            if (strings == null || strings.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, EmptyValue);

                return;
            }

            for (int index = 0; index < strings.Count; ++index)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "[" + (index + 1).ToString(CultureInfo.InvariantCulture) + "]: " + FormatText(strings[index]));
            }
        }

        /// <summary>
        /// Processes append unstructured structure data for the SMBIOS report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendUnstructuredStructureData(StringBuilder builder, SMBIOSStructure structure, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "UnstructuredData");

            AppendStrings(builder, structure.Strings, indentationLevel + 1);

            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "FormattedData");

            AppendHexDump(builder, structure.FormattedData, indentationLevel + 2);

            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RawData");

            AppendHexDump(builder, structure.RawData, indentationLevel + 2);
        }

        /// <summary>
        /// Processes escape text for the SMBIOS report builder component.
        /// </summary>
        /// <param name="value">The value to use for escape text.</param>
        /// <returns>The value produced by escape text.</returns>
        private static string EscapeText(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
        }

        /// <summary>
        /// Formats handles.
        /// </summary>
        /// <param name="handles">The handles used by the operation.</param>
        /// <returns>The formatted handles text.</returns>
        private static string FormatHandles(IReadOnlyList<ushort> handles)
        {
            if (handles == null || handles.Count == 0)
            {
                return EmptyValue;
            }

            return string.Join(", ", handles.Select(handle => StringUtilities.FormatHex(handle)).ToArray());
        }

        /// <summary>
        /// Formats text.
        /// </summary>
        /// <param name="value">The value to use for format text.</param>
        /// <returns>The formatted text text.</returns>
        private static string FormatText(string value)
        {
            if (value == null)
            {
                return NullValue;
            }

            return value.Length == 0 ? EmptyValue : EscapeText(value);
        }

        #endregion
    }
}
