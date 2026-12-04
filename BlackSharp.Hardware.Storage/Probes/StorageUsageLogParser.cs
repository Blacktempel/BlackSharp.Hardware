// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Decodes operating hours and drive identity from ATA and SCSI reliability logs.
    /// </summary>
    internal static class StorageUsageLogParser
    {
        #region Fields

        /// <summary>
        /// Identifies the FARM log header.
        /// </summary>
        private const ulong FarmSignature = 0x00004641524D4552;

        /// <summary>
        /// Marks a supported, valid FARM field.
        /// </summary>
        private const byte FarmValidStatus = 0xC0;

        /// <summary>
        /// Masks the FARM field payload.
        /// </summary>
        private const ulong FarmPayloadMask = 0x00FFFFFFFFFFFFFF;

        /// <summary>
        /// Locates the FARM page size field in the ATA header.
        /// </summary>
        private const int AtaFarmPageSizeOffset = 0x28;

        /// <summary>
        /// Identifies the FARM drive information page and SAS parameter code.
        /// </summary>
        private const ushort FarmDriveInformationPage = 1;

        /// <summary>
        /// The first of two FARM serial number fields, relative to the drive information payload.
        /// </summary>
        private const int FarmSerialOffset = 0x10;

        /// <summary>
        /// The first FARM firmware field, relative to the drive information payload.
        /// </summary>
        private const int FarmFirmwareOffset = 0x70;

        /// <summary>
        /// Locates the operating hours in the FARM drive information payload.
        /// </summary>
        private const int FarmHoursOffset = 0x98;

        /// <summary>
        /// The size of a FARM identity string in characters.
        /// </summary>
        internal const int FarmIdentityLength = 8;

        /// <summary>
        /// Locates the ATA General Statistics operating-hour field.
        /// </summary>
        private const int AtaStatisticsHoursOffset = 0x10;

        /// <summary>
        /// Marks supported, valid and non-normalized ATA statistics.
        /// </summary>
        private const byte AtaStatisticsStatusMask = 0xE0;

        /// <summary>
        /// Marks a supported and valid raw ATA statistic.
        /// </summary>
        private const byte AtaStatisticsValidStatus = 0xC0;

        /// <summary>
        /// Identifies the General Statistics page within ATA Device Statistics.
        /// </summary>
        internal const byte AtaStatisticsPage = 1;

        /// <summary>
        /// Identifies the SAS FARM log page.
        /// </summary>
        internal const byte ScsiFarmPage = 0x3D;

        /// <summary>
        /// Identifies the current FARM log subpage.
        /// </summary>
        internal const byte ScsiFarmSubpage = 3;

        /// <summary>
        /// Identifies the SCSI Background Scan Results page.
        /// </summary>
        internal const byte ScsiBackgroundScanPage = 0x15;

        #endregion

        #region Internal

        /// <summary>
        /// Reads the sector index of the ATA FARM drive information page.
        /// </summary>
        /// <param name="header">The first sector of the FARM log.</param>
        /// <returns>The sector index when the signature and page size are valid.</returns>
        internal static ushort? ReadAtaFarmDriveInformationSector(byte[] header)
        {
            if (header == null
             || header.Length < AtaFarmPageSizeOffset + sizeof(ulong)
             || ReadFarmMetric(header.ToUInt64LittleEndian(0)) != FarmSignature)
            {
                return null;
            }

            var size = ReadFarmMetric(header.ToUInt64LittleEndian(AtaFarmPageSizeOffset));

            if (!size.HasValue
             || size.Value < AtaProtocolConstants.SectorSize
             || size.Value % AtaProtocolConstants.SectorSize != 0
             || size.Value / AtaProtocolConstants.SectorSize > ushort.MaxValue)
            {
                return null;
            }

            return (ushort)(size.Value / AtaProtocolConstants.SectorSize);
        }

        /// <summary>
        /// Reads the hours from the ATA FARM drive information page.
        /// </summary>
        /// <param name="page">The first sector of the drive information page.</param>
        /// <returns>The hours if the page and metric are valid.</returns>
        internal static ulong? ReadAtaFarmHours(byte[] page)
        {
            if (IsAtaFarmDriveInformation(page, FarmHoursOffset + sizeof(ulong)))
            {
                return ReadFarmMetric(page.ToUInt64LittleEndian(FarmHoursOffset));
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Reads the raw operating hours from the ATA General Statistics page.
        /// </summary>
        /// <param name="page">The returned log sector.</param>
        /// <returns>The hours if the page and metric are valid.</returns>
        internal static ulong? ReadAtaStatisticsHours(byte[] page)
        {
            if (page == null
             || page.Length < AtaStatisticsHoursOffset + sizeof(ulong)
             || page[2] != AtaStatisticsPage
             || (page[0] == 0 && page[1] == 0)
             || (page[AtaStatisticsHoursOffset + 7] & AtaStatisticsStatusMask) != AtaStatisticsValidStatus)
            {
                return null;
            }

            return page.ToUInt32LittleEndian(AtaStatisticsHoursOffset);
        }

        /// <summary>
        /// Reads the hours from the SAS FARM drive information parameter.
        /// </summary>
        /// <param name="page">The LOG SENSE response.</param>
        /// <returns>The hours if the signature, page and metric are valid.</returns>
        internal static ulong? ReadScsiFarmHours(byte[] page)
        {
            int info = FindScsiFarmDriveInformation(page, FarmHoursOffset + sizeof(ulong));

            if (info < 0)
            {
                return null;
            }

            return ReadFarmMetric(page.ToUInt64BigEndian(info + FarmHoursOffset));
        }

        /// <summary>
        /// Reads the serial number and firmware revision from an ATA FARM drive information sector.
        /// </summary>
        /// <param name="page">The first sector of the drive information page.</param>
        /// <returns>The available raw identity strings; missing or invalid fields are null.</returns>
        internal static FarmIdentity ReadAtaFarmIdentity(byte[] page)
        {
            if (!IsAtaFarmDriveInformation(page, sizeof(ulong)))
            {
                return default;
            }

            return new FarmIdentity(ReadFarmIdentityField(page, FarmSerialOffset, false), ReadFarmIdentityField(page, FarmFirmwareOffset, false));
        }

        /// <summary>
        /// Reads the serial number and firmware revision from the SAS FARM drive information parameter.
        /// </summary>
        /// <param name="page">The current SAS FARM LOG SENSE response.</param>
        /// <returns>The available raw identity strings; missing or invalid fields are null.</returns>
        internal static FarmIdentity ReadScsiFarmIdentity(byte[] page)
        {
            int offset = FindScsiFarmDriveInformation(page, FarmFirmwareOffset + 2 * sizeof(ulong));

            if (offset < 0)
            {
                return default;
            }

            return new FarmIdentity(ReadFarmIdentityField(page, offset + FarmSerialOffset, true), ReadFarmIdentityField(page, offset + FarmFirmwareOffset, true));
        }

        /// <summary>
        /// Reads cumulative SCSI power-on time from the background scan status.
        /// </summary>
        /// <param name="page">The LOG SENSE response.</param>
        /// <returns>The number of complete hours, if available.</returns>
        internal static ulong? ReadScsiBackgroundHours(byte[] page)
        {
            int offset = FindScsiParameter(page, ScsiBackgroundScanPage, 0, 0, 12);

            if (offset < 0)
            {
                return null;
            }

            uint minutes = page.ToUInt32BigEndian(offset);

            return minutes == uint.MaxValue ? (ulong?)null : minutes / 60u;
        }

        #endregion

        #region Private

        /// <summary>
        /// Checks the length, status and page number of an ATA FARM drive information sector.
        /// </summary>
        /// <param name="page">The first sector of the drive information page.</param>
        /// <param name="minimumSize">The number of required payload bytes, including the page number.</param>
        /// <returns>Whether the sector contains a valid drive information page of the required size.</returns>
        private static bool IsAtaFarmDriveInformation(byte[] page, int minimumSize)
        {
            return page != null
                && page.Length >= minimumSize
                && ReadFarmMetric(page.ToUInt64LittleEndian(0)) == FarmDriveInformationPage;
        }

        /// <summary>
        /// Locates the drive information parameter in a validated SAS FARM response.
        /// </summary>
        /// <param name="page">The LOG SENSE response.</param>
        /// <param name="minimumSize">The number of required drive information payload bytes.</param>
        /// <returns>The drive information payload offset, or -1 if invalid or unavailable.</returns>
        private static int FindScsiFarmDriveInformation(byte[] page, int minimumSize)
        {
            int header = FindScsiParameter(page, ScsiFarmPage, ScsiFarmSubpage, 0, sizeof(ulong));
            int info   = FindScsiParameter(page, ScsiFarmPage, ScsiFarmSubpage, FarmDriveInformationPage, minimumSize);

            if (header < 0
             || info < 0
             || ReadFarmMetric(page.ToUInt64BigEndian(header)) != FarmSignature
             || ReadFarmMetric(page.ToUInt64BigEndian(info)) != FarmDriveInformationPage)
            {
                return -1;
            }

            return info;
        }

        /// <summary>
        /// Decodes a FARM identity string stored in two supported, valid qwords.
        /// </summary>
        /// <param name="data">The FARM drive information payload.</param>
        /// <param name="offset">The byte offset of the first qword.</param>
        /// <param name="scsi">Whether the payload uses SAS byte order.</param>
        /// <returns>The raw identity string, or <see langword="null"/> when either qword is unavailable.</returns>
        private static string ReadFarmIdentityField(byte[] data, int offset, bool scsi)
        {
            const int CharactersPerField = FarmIdentityLength / 2;

            if (offset > data.Length - 2 * sizeof(ulong))
            {
                return null;
            }

            var characters = new char[FarmIdentityLength];

            // Validate each qword, then read the four ASCII bytes in its low 32 bits.
            for (int field = 0; field < 2; ++field)
            {
                int fieldOffset = offset + field * sizeof(ulong);
                var value       = scsi ? data.ToUInt64BigEndian(fieldOffset) : data.ToUInt64LittleEndian(fieldOffset);

                if (!ReadFarmMetric(value).HasValue)
                {
                    return null;
                }

                int text = scsi ? fieldOffset + sizeof(uint) : fieldOffset;

                // SATA reverses the two ASCII bytes in each word; SAS stores them in textual order.
                for (int index = 0; index < CharactersPerField; ++index)
                {
                    int wireIndex = scsi ? index : (index ^ 1);
                    characters[field * CharactersPerField + index] = (char)data[text + wireIndex];
                }
            }

            return new string(characters);
        }

        /// <summary>
        /// Strips the status byte from a valid FARM field.
        /// </summary>
        /// <param name="value">The encoded field.</param>
        /// <returns>The field payload when supported and valid.</returns>
        private static ulong? ReadFarmMetric(ulong value)
        {
            return (value >> 56) == FarmValidStatus ? value & FarmPayloadMask : (ulong?)null;
        }

        /// <summary>
        /// Locates a complete parameter in the specified SCSI log page.
        /// </summary>
        /// <param name="data">The LOG SENSE response.</param>
        /// <param name="page">The expected page code.</param>
        /// <param name="subpage">The expected subpage code.</param>
        /// <param name="parameter">The parameter code to find.</param>
        /// <param name="minimumSize">The number of required parameter payload bytes.</param>
        /// <returns>The payload offset, or -1 if it is missing or incomplete.</returns>
        private static int FindScsiParameter(byte[] data, byte page, byte subpage, ushort parameter, int minimumSize)
        {
            const int HeaderSize = 4;
            const byte SubpageFormat = 0x40;

            if (data == null
             || data.Length < HeaderSize
             || (data[0] & 0x3F) != page
             || (subpage != 0 && (data[0] & SubpageFormat) == 0)
             || data[1] != subpage)
            {
                return -1;
            }

            int end = Math.Min(data.Length, HeaderSize + ((data[2] << 8) | data[3]));

            // Advance over each parameter header and its declared payload within the returned page.
            for (int offset = HeaderSize; offset <= end - HeaderSize;)
            {
                int code   = (data[offset] << 8) | data[offset + 1];
                int length = data[offset + 3];

                offset += HeaderSize;

                if (length > end - offset)
                {
                    return -1;
                }

                if (code == parameter)
                {
                    return length >= minimumSize ? offset : -1;
                }

                offset += length;
            }

            return -1;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores the identity fields of a FARM page.
        /// </summary>
        internal readonly struct FarmIdentity
        {
            #region Constructor

            /// <summary>
            /// Creates a value that stores the identity fields of a FARM page.
            /// </summary>
            /// <param name="serial">The serial number, or null if unavailable.</param>
            /// <param name="firmware">The firmware revision, or null if unavailable.</param>
            public FarmIdentity(string serial, string firmware)
            {
                Serial   = serial;
                Firmware = firmware;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the serial number, or null if unavailable.
            /// </summary>
            public string Serial { get; }

            /// <summary>
            /// Gets the firmware revision, or null if unavailable.
            /// </summary>
            public string Firmware { get; }

            #endregion
        }

        #endregion
    }
}
