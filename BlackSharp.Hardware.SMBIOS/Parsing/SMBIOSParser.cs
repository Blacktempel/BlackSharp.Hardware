// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Models;
using System.Collections.ObjectModel;
using System.Text;

namespace BlackSharp.Hardware.SMBIOS.Parsing
{
    /// <summary>
    /// Parses platform data into SMBIOS values.
    /// </summary>
    public static class SMBIOSParser
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of raw SMBIOS data header length.
        /// </summary>
        const int RawSMBIOSDataHeaderLength = 8;

        #endregion

        #region Public

        /// <summary>
        /// Parses raw SMBIOS data.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <returns>The parsed raw SMBIOS data value.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="buffer"/> is <see langword="null"/>.
        /// </exception>
        public static SMBIOSData ParseRawSMBIOSData(byte[] buffer)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            return ParseRawSMBIOSData(buffer, buffer.Length);
        }

        /// <summary>
        /// Parses raw SMBIOS data.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>The parsed raw SMBIOS data value.</returns>
        /// <exception cref="FormatException">Thrown when the operation cannot be completed.</exception>
        public static SMBIOSData ParseRawSMBIOSData(byte[] buffer, int length)
        {
            if (!TryParseRawSMBIOSData(buffer, length, out var data))
            {
                throw new FormatException("The buffer does not contain valid raw SMBIOS data.");
            }

            return data;
        }

        /// <summary>
        /// Attempts to parse raw SMBIOS data.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryParseRawSMBIOSData(byte[] buffer, out SMBIOSData data)
        {
            return TryParseRawSMBIOSData(buffer, buffer?.Length ?? 0, out data);
        }

        /// <summary>
        /// Attempts to parse raw SMBIOS data.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryParseRawSMBIOSData(byte[] buffer, int length, out SMBIOSData data)
        {
            data = SMBIOSData.Empty;

            // Validate both the Windows raw-SMBIOS wrapper and its declared table length before
            // copying bytes into the platform-neutral parser.
            if (buffer == null || length < RawSMBIOSDataHeaderLength || length > buffer.Length)
            {
                return false;
            }

            var tableLength          = ReadUInt32(buffer, 4);
            var availableTableLength = length - RawSMBIOSDataHeaderLength;

            if (tableLength > availableTableLength || tableLength > int.MaxValue)
            {
                return false;
            }

            var tableData = new byte[(int)tableLength];

            Array.Copy(buffer, RawSMBIOSDataHeaderLength, tableData, 0, tableData.Length);

            if (!TryParseStructures(tableData, out var structures))
            {
                return false;
            }

            data = new SMBIOSData(new SMBIOSVersion(buffer[1], buffer[2]), buffer[3], buffer[0] != 0, tableData, structures);

            return true;
        }

        /// <summary>
        /// Parses structure table.
        /// </summary>
        /// <param name="tableData">The table data used by the operation.</param>
        /// <returns>The parsed structure table entries.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="tableData"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="FormatException">Thrown when the operation cannot be completed.</exception>
        public static IReadOnlyList<SMBIOSStructure> ParseStructureTable(byte[] tableData)
        {
            if (tableData == null)
            {
                throw new ArgumentNullException(nameof(tableData));
            }

            if (!TryParseStructures(tableData, out var structures))
            {
                throw new FormatException("The buffer does not contain a valid SMBIOS structure table.");
            }

            return structures;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to parse structures.
        /// </summary>
        /// <param name="tableData">The table data used by the operation.</param>
        /// <param name="structures">When this method returns, contains the structures result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParseStructures(byte[] tableData, out IReadOnlyList<SMBIOSStructure> structures)
        {
            var result = new List<SMBIOSStructure>();
            int offset = 0;

            // Each formatted structure is followed by a double-NUL string set; both regions must fit before advancing.
            while (offset < tableData.Length)
            {
                if (offset > tableData.Length - SMBIOSStructure.HeaderLength)
                {
                    structures = Array.Empty<SMBIOSStructure>();

                    return false;
                }

                var structureLength = tableData[offset + 1];

                if (structureLength < SMBIOSStructure.HeaderLength || offset > tableData.Length - structureLength)
                {
                    structures = Array.Empty<SMBIOSStructure>();

                    return false;
                }

                var formattedEnd = offset + structureLength;

                if (!TryFindStructureEnd(tableData, formattedEnd, out var structureEnd))
                {
                    structures = Array.Empty<SMBIOSStructure>();

                    return false;
                }

                var formattedData = tableData.CopyRange(offset, structureLength      );
                var rawData       = tableData.CopyRange(offset, structureEnd - offset);
                var strings       = ReadStrings(tableData, formattedEnd, structureEnd - 2);
                var structure     = new SMBIOSStructure(formattedData, rawData, strings);

                result.Add(structure);

                offset = structureEnd;

                if (structure.Type == (byte)SMBIOSStructureType.EndOfTable)
                {
                    break;
                }
            }

            structures = new ReadOnlyCollection<SMBIOSStructure>(result);

            return true;
        }

        /// <summary>
        /// Attempts to find structure end.
        /// </summary>
        /// <param name="tableData">The table data used by the operation.</param>
        /// <param name="formattedEnd">The formatted end used by the operation.</param>
        /// <param name="structureEnd">When this method returns, contains the structure end result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryFindStructureEnd(byte[] tableData, int formattedEnd, out int structureEnd)
        {
            for (var position = formattedEnd; position < tableData.Length - 1; ++position)
            {
                if (tableData[position] == 0 && tableData[position + 1] == 0)
                {
                    structureEnd = position + 2;

                    return true;
                }
            }

            structureEnd = 0;

            return false;
        }

        /// <summary>
        /// Reads strings from the underlying device or platform.
        /// </summary>
        /// <param name="tableData">The table data used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="stringSetEnd">The string set end used by the operation.</param>
        /// <returns>The strings entries read from the underlying device or platform.</returns>
        private static IReadOnlyList<string> ReadStrings(byte[] tableData, int offset, int stringSetEnd)
        {
            var result   = new List<string>();
            var position = offset;

            // Decode each NUL-terminated string until the structure's double terminator is reached.
            while (position < stringSetEnd)
            {
                var start = position;

                while (position < stringSetEnd && tableData[position] != 0)
                {
                    ++position;
                }

                if (position == start)
                {
                    ++position;
                    continue;
                }

                result.Add(Encoding.UTF8.GetString(tableData, start, position - start));
                ++position;
            }

            return new ReadOnlyCollection<string>(result);
        }

        /// <summary>
        /// Reads UInt32 from the underlying device or platform.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The UInt32 value read from the underlying device or platform.</returns>
        private static uint ReadUInt32(byte[] buffer, int offset)
        {
            return buffer.ToUInt32LittleEndian(offset);
        }

        #endregion
    }
}
