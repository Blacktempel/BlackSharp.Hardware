// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Generated;
using System.Globalization;

namespace BlackSharp.Hardware.Memory.Decoding
{
    /// <summary>
    /// Provides reusable operations for SPD decoder.
    /// </summary>
    internal static class SPDDecoderUtilities
    {
        #region Public

        /// <summary>
        /// Validates a JEP106 continuation byte and manufacturer code.
        /// </summary>
        /// <param name="continuation">The continuation count with its parity bit.</param>
        /// <param name="manufacturer">The manufacturer code with its parity bit.</param>
        /// <returns><see langword="true"/> when both bytes have odd parity and the code is not reserved.</returns>
        public static bool IsValidJEP106ManufacturerID(byte continuation, byte manufacturer)
        {
            return HasOddParity(continuation)
                && HasOddParity(manufacturer)
                && (manufacturer & 0x7F) is not (0 or 0x7F);
        }

        /// <summary>
        /// Processes decode manufacturer ID for the SPD decoder component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The value produced by decode manufacturer ID.</returns>
        public static string DecodeManufacturerID(byte[] data, int offset)
        {
            if (!ByteArrayExtensions.HasRange(data, offset, 2))
            {
                return string.Empty;
            }

            var  continuationCount = NormalizeJEP106ContinuationCode(data[offset]);
            byte code              = data[offset + 1];
            var  bank              = (byte)(continuationCount + 1);

            return "JEP106(Bank " +
                bank.ToString(CultureInfo.InvariantCulture) +
                ", Code 0x" +
                code.ToString("X2", CultureInfo.InvariantCulture) +
                ")";
        }

        /// <summary>
        /// Processes decode manufacturer name for the SPD decoder component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The value produced by decode manufacturer name.</returns>
        public static string DecodeManufacturerName(byte[] data, int offset)
        {
            if (!ByteArrayExtensions.HasRange(data, offset, 2))
            {
                return string.Empty;
            }

            var  continuationCount = NormalizeJEP106ContinuationCode(data[offset]);
            byte code              = data[offset + 1];

            return TryGetKnownManufacturerName(continuationCount, code);
        }

        /// <summary>
        /// Processes decode manufacturing date for the SPD decoder component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The value produced by decode manufacturing date.</returns>
        public static string DecodeManufacturingDate(byte[] data, int offset)
        {
            if (!ByteArrayExtensions.HasRange(data, offset, 2))
            {
                return string.Empty;
            }

            int year = NormalizeBcd(data[offset]) + 2000;
            var week = NormalizeBcd(data[offset + 1]);

            // All-zero manufacturing dates denote an unprogrammed field rather than week zero of the year 2000.
            if (year == 2000 && week == 0)
            {
                return string.Empty;
            }

            return year.ToString("0000", CultureInfo.InvariantCulture) +
                "-W" +
                week.ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Processes decode revision for the SPD decoder component.
        /// </summary>
        /// <param name="revision">The revision used by the operation.</param>
        /// <returns>The value produced by decode revision.</returns>
        public static string DecodeRevision(byte revision)
        {
            return ((revision >> 4) & 0x0F).ToString(CultureInfo.InvariantCulture) +
                "." +
                (revision & 0x0F).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Processes decode serial number for the SPD decoder component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>The value produced by decode serial number.</returns>
        public static string DecodeSerialNumber(byte[] data, int offset, int length)
        {
            return StringUtilities.ToHexString(data, offset, length, string.Empty);
        }

        /// <summary>
        /// Processes decode SPD memory type for the SPD decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode SPD memory type.</param>
        /// <returns>The value produced by decode SPD memory type.</returns>
        public static string DecodeSPDMemoryType(byte value)
        {
            // Preserve unknown JEDEC codes as hexadecimal text so reports retain the original diagnostic value.
            switch (value)
            {
                case 0x0B:
                    return "DDR3 SDRAM";
                case 0x0C:
                    return "DDR4 SDRAM";
                case 0x0E:
                    return "DDR4E SDRAM";
                case 0x0F:
                    return "LPDDR3 SDRAM";
                case 0x10:
                    return "LPDDR4 SDRAM";
                case 0x11:
                    return "LPDDR4X SDRAM";
                case 0x12:
                    return "DDR5 SDRAM";
                case 0x13:
                    return "LPDDR5 SDRAM";
                default:
                    return "0x" + value.ToString("X2", CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// Processes to portable memory type for the SPD decoder component.
        /// </summary>
        /// <param name="SPDMemoryTypeCode">The SPD memory type code used by the operation.</param>
        /// <returns>The value produced by to portable memory type.</returns>
        public static MemoryType ToPortableMemoryType(byte SPDMemoryTypeCode)
        {
            // Collapse low-power and extended variants into the generation used by page selection and live telemetry.
            switch (SPDMemoryTypeCode)
            {
                case 0x0B:
                case 0x0F:
                    return MemoryType.DDR3;
                case 0x0C:
                case 0x0E:
                case 0x10:
                case 0x11:
                    return MemoryType.DDR4;
                case 0x12:
                case 0x13:
                    return MemoryType.DDR5;
                default:
                    return MemoryType.Other;
            }
        }

        /// <summary>
        /// Reads a little-endian UInt16 value from the underlying device or platform.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The little-endian UInt16 value read from the underlying device or platform.</returns>
        public static ushort ReadUInt16LittleEndian(byte[] data, int offset)
        {
            if (!ByteArrayExtensions.HasRange(data, offset, 2))
            {
                return 0;
            }

            return data.ToUInt16LittleEndian(offset);
        }

        /// <summary>
        /// Calculates CRC-16.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>The calculated CRC-16 value.</returns>
        public static ushort CalculateCRC16(byte[] data, int offset, int length)
        {
            if (!ByteArrayExtensions.HasRange(data, offset, length))
            {
                return 0;
            }

            int crc = 0;

            // SPD uses CRC-16/CCITT with polynomial 0x1021 and an all-zero initial value.
            for (int i = 0; i < length; ++i)
            {
                crc ^= data[offset + i] << 8;

                for (int bit = 0; bit < 8; ++bit)
                {
                    crc = (crc & 0x8000) != 0
                        ? ((crc << 1) ^ 0x1021)
                        : (crc << 1);
                }
            }

            return (ushort)(crc & 0xFFFF);
        }

        #endregion

        #region Private

        /// <summary>
        /// Checks the JEP106 odd-parity bit against the remaining bits.
        /// </summary>
        /// <param name="value">The manufacturer ID byte.</param>
        /// <returns><see langword="true"/> when an odd number of bits is set.</returns>
        private static bool HasOddParity(int value)
        {
            value ^= value >> 4;
            value ^= value >> 2;
            value ^= value >> 1;

            return (value & 1) != 0;
        }

        /// <summary>
        /// Normalizes bcd.
        /// </summary>
        /// <param name="value">The value to use for normalize bcd.</param>
        /// <returns>The normalized bcd value.</returns>
        private static int NormalizeBcd(byte value)
        {
            int high = (value >> 4) & 0x0F;
            int low  = value & 0x0F;

            if (high > 9 || low > 9)
            {
                return value;
            }

            return high * 10 + low;
        }

        /// <summary>
        /// Normalizes JEP106 continuation code.
        /// </summary>
        /// <param name="continuationCode">The continuation code used by the operation.</param>
        /// <returns>The normalized JEP106 continuation code value.</returns>
        private static byte NormalizeJEP106ContinuationCode(byte continuationCode)
        {
            return (byte)(continuationCode & 0x7F);
        }

        /// <summary>
        /// Attempts to get known manufacturer name.
        /// </summary>
        /// <param name="continuationCount">The continuation count used by the operation.</param>
        /// <param name="code">The code used by the operation.</param>
        /// <returns>The value produced by try get known manufacturer name.</returns>
        private static string TryGetKnownManufacturerName(byte continuationCount, byte code)
        {
            return JEP106ManufacturerMapping.TryGetName(continuationCount, code, out var name)
                 ? name
                 : string.Empty;
        }

        #endregion
    }
}
