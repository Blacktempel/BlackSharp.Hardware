// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Display.Colorimetry;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Models;
using System.Text;

namespace BlackSharp.Hardware.Display.Parsing
{
    /// <summary>
    /// Parses platform data into EDID values.
    /// </summary>
    public static class EdidParser
    {
        #region Fields

        /// <summary>
        /// Defines the fixed AMD panel technology source value used by this component.
        /// </summary>
        private const string AmdPanelTechnologySource = "CTA-861 AMD Vendor-Specific Data Block";

        /// <summary>
        /// Defines the expected size of block length.
        /// </summary>
        private const int    BlockLength              = 128;

        /// <summary>
        /// Stores the known header entries used by this component.
        /// </summary>
        private static readonly byte[] s_header = { 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x00 };

        #endregion

        #region Public

        /// <summary>
        /// Processes parse for the EDID component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>The value produced by parse.</returns>
        /// <exception cref="FormatException">Thrown when the operation cannot be completed.</exception>
        public static EdidData Parse(IReadOnlyList<byte> data)
        {
            if (!TryParse(data, out var result))
            {
                throw new FormatException("The data does not contain a complete EDID base block.");
            }

            return result;
        }

        /// <summary>
        /// Attempts to parse.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="result">When this method returns, contains the result result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryParse(IReadOnlyList<byte> data, out EdidData result)
        {
            result = null;

            if (data == null || data.Count < BlockLength)
            {
                return false;
            }

            // Trust only complete blocks that are actually present, even when the extension byte overstates them.
            int availableBlockCount    = data.Count / BlockLength;
            int declaredExtensionCount = data[126];
            var parsedExtensionCount   = Math.Min(declaredExtensionCount, availableBlockCount - 1                   );
            var copiedLength           = Math.Min(data.Count            , (declaredExtensionCount + 1) * BlockLength);
            var rawData                = new byte[copiedLength];

            for (int index = 0; index < copiedLength; ++index)
            {
                rawData[index] = data[index];
            }

            // Preserve validation results alongside parsed fields so callers can diagnose imperfect EDID data.
            var hasValidHeader = HasValidHeader(rawData);
            var checksums      = new List<bool>();

            for (int blockIndex = 0; blockIndex <= parsedExtensionCount; ++blockIndex)
            {
                checksums.Add(HasValidChecksum(rawData, blockIndex * BlockLength));
            }

            result = new EdidData(rawData, hasValidHeader, checksums.AsReadOnly(), declaredExtensionCount, parsedExtensionCount);

            // Real displays sometimes ship bad checksums; parse the base block and report validity separately.
            ParseBaseBlock(rawData, result);

            return true;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Adds mode.
        /// </summary>
        /// <param name="modes">The modes used by the operation.</param>
        /// <param name="mode">The mode used by the operation.</param>
        internal static void AddMode(ICollection<DisplayMode> modes, DisplayMode mode)
        {
            if (mode == null)
            {
                return;
            }

            var exists = modes.Any(
                current => current.Width == mode.Width
                        && current.Height == mode.Height
                        && current.IsInterlaced == mode.IsInterlaced
                        && NullableRatesEqual(current.RefreshRateHz, mode.RefreshRateHz));

            if (!exists)
            {
                modes.Add(mode);
            }
        }

        /// <summary>
        /// Processes decode manufacturer ID for the EDID component.
        /// </summary>
        /// <param name="high">The high used by the operation.</param>
        /// <param name="low">The low used by the operation.</param>
        /// <returns>The value produced by decode manufacturer ID.</returns>
        internal static string DecodeManufacturerID(byte high, byte low)
        {
            return DisplayManufacturerResolver.DecodePNPID((ushort)(high << 8 | low));
        }

        /// <summary>
        /// Processes decode text descriptor for the EDID component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The value produced by decode text descriptor.</returns>
        internal static string DecodeTextDescriptor(byte[] data, int offset)
        {
            // EDID text fields occupy a fixed 13-byte payload but may terminate early with either NUL or line feed.
            int length = 0;

            // Locate the end of the fixed-width descriptor text without reading beyond its 13-byte payload.
            while (length < 13)
            {
                byte value = data[offset + 5 + length];

                if (value == 0 || value == 0x0A)
                {
                    break;
                }

                ++length;
            }

            return Encoding.ASCII.GetString(data, offset + 5, length).Trim();
        }

        /// <summary>
        /// Retrieves cta video mode.
        /// </summary>
        /// <param name="videoIdentificationCode">The video identification code used by the operation.</param>
        /// <returns>The requested cta video mode.</returns>
        internal static DisplayMode GetCtaVideoMode(int videoIdentificationCode)
        {
            // CTA video identification codes are table entries rather than calculated timings. Codes sharing a timing
            // differ only in aspect-ratio metadata that is not represented by DisplayMode.
            switch (videoIdentificationCode)
            {
                case 1:   return Mode( 640,  480, 59.94, false,    25_175_000);
                case 2:
                case 3:   return Mode( 720,  480, 59.94, false,    27_000_000);
                case 4:   return Mode(1280,  720,    60, false,    74_250_000);
                case 5:   return Mode(1920, 1080,    60, true ,    74_250_000);
                case 16:  return Mode(1920, 1080,    60, false,   148_500_000);
                case 17:
                case 18:  return Mode( 720,  576,    50, false,    27_000_000);
                case 19:  return Mode(1280,  720,    50, false,    74_250_000);
                case 20:  return Mode(1920, 1080,    50, true ,    74_250_000);
                case 31:  return Mode(1920, 1080,    50, false,   148_500_000);
                case 32:  return Mode(1920, 1080,    24, false,    74_250_000);
                case 33:  return Mode(1920, 1080,    25, false,    74_250_000);
                case 34:  return Mode(1920, 1080,    30, false,    74_250_000);
                case 60:  return Mode(1280,  720,    24, false,    59_400_000);
                case 61:  return Mode(1280,  720,    25, false,    74_250_000);
                case 62:  return Mode(1280,  720,    30, false,    74_250_000);
                case 63:  return Mode(1920, 1080,   120, false,   297_000_000);
                case 64:  return Mode(1920, 1080,   100, false,   297_000_000);
                case 93:  return Mode(3840, 2160,    24, false,   297_000_000);
                case 94:  return Mode(3840, 2160,    25, false,   297_000_000);
                case 95:  return Mode(3840, 2160,    30, false,   297_000_000);
                case 96:  return Mode(3840, 2160,    50, false,   594_000_000);
                case 97:  return Mode(3840, 2160,    60, false,   594_000_000);
                case 98:  return Mode(4096, 2160,    24, false,   297_000_000);
                case 99:  return Mode(4096, 2160,    25, false,   297_000_000);
                case 100: return Mode(4096, 2160,    30, false,   297_000_000);
                case 101: return Mode(4096, 2160,    50, false,   594_000_000);
                case 102: return Mode(4096, 2160,    60, false,   594_000_000);
                case 117: return Mode(3840, 2160,   100, false, 1_188_000_000);
                case 118: return Mode(3840, 2160,   120, false, 1_188_000_000);
                case 119: return Mode(3840, 2160,   100, false, 1_188_000_000);
                case 120: return Mode(3840, 2160,   120, false, 1_188_000_000);
                default:  return null;
            }
        }

        /// <summary>
        /// Determines whether valid checksum.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool HasValidChecksum(byte[] data, int offset)
        {
            int checksum = 0;

            for (int index = 0; index < BlockLength; ++index)
            {
                checksum += data[offset + index];
            }

            return (checksum & 0xFF) == 0;
        }

        /// <summary>
        /// Determines whether valid header.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool HasValidHeader(byte[] data)
        {
            for (int index = 0; index < s_header.Length; ++index)
            {
                if (data[index] != s_header[index])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Processes mode for the EDID component.
        /// </summary>
        /// <param name="width">The width used by the operation.</param>
        /// <param name="height">The height used by the operation.</param>
        /// <param name="refreshRateHz">The refresh rate hz used by the operation.</param>
        /// <param name="isInterlaced">The is interlaced used by the operation.</param>
        /// <param name="pixelClockHz">The pixel clock hz used by the operation.</param>
        /// <returns>The value produced by mode.</returns>
        internal static DisplayMode Mode(int width, int height, double refreshRateHz, bool isInterlaced, long pixelClockHz)
        {
            return new DisplayMode(width, height, refreshRateHz, isInterlaced, pixelClockHz, DisplayModeSource.EDID);
        }

        /// <summary>
        /// Processes nullable rates equal for the EDID component.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool NullableRatesEqual(double? left, double? right)
        {
            if (!left.HasValue || !right.HasValue)
            {
                return left.HasValue == right.HasValue;
            }

            return Math.Abs(left.Value - right.Value) < 0.01;
        }

        /// <summary>
        /// Parses base block.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="result">The result produced by the operation.</param>
        internal static void ParseBaseBlock(byte[] data, EdidData result)
        {
            result.ManufacturerID   = DecodeManufacturerID(data[8], data[9]);
            result.ManufacturerName = DisplayManufacturerResolver.Resolve(result.ManufacturerID);
            result.ProductCode      = data.ToUInt16LittleEndian(10);

            var numericSerial = data.ToUInt32LittleEndian(12);

            result.NumericSerialNumber = numericSerial == 0 ? (uint?)null : numericSerial;

            // EDID uses week 0xFF to mark a model year rather than an actual manufacturing week.
            int week = data[16];
            int year = data[17] + 1990;

            if (week == 0xFF)
            {
                result.ManufactureYear            = year;
                result.ManufactureYearIsModelYear = true;
            }
            else
            {
                result.ManufactureWeek = week >= 1 && week <= 53 ? week : (int?)null;
                result.ManufactureYear = data[17] == 0 ? (int?)null : year;
            }

            result.Version   = data[18] + "." + data[19];
            result.IsDigital = (data[20] & 0x80) != 0;

            ParseDigitalInput(data[20], data[19], result);

            result.MaximumHorizontalSizeMillimeters = data[21] == 0 ? (int?)null : data[21] * 10;
            result.MaximumVerticalSizeMillimeters   = data[22] == 0 ? (int?)null : data[22] * 10;
            result.Gamma                            = data[23] == 0xFF ? (double?)null : (data[23] + 100) / 100.0;

            ParseChromaticity(data, result);

            var modes = new List<DisplayMode>();

            ParseEstablishedTimings(data, modes);

            ParseStandardTimings(data, modes);

            for (int descriptorIndex = 0; descriptorIndex < 4; ++descriptorIndex)
            {
                ParseDescriptor(data, 54 + descriptorIndex * 18, result, modes);
            }

            // Dispatch each parsed extension block to its CTA or DisplayID decoder.
            for (int extensionIndex = 0; extensionIndex < result.ParsedExtensionCount; ++extensionIndex)
            {
                int offset = (extensionIndex + 1) * BlockLength;

                if (data[offset] == 0x02)
                {
                    ParseCtaExtension(data, offset, result, modes);
                }
                else if (data[offset] == 0x70)
                {
                    ParseDisplayIDExtension(data, offset, result);
                }
                else
                {
                    ++result.UnknownExtensionCount;
                }
            }

            DisplayPanelTechnologyResolver.Resolve(result);

            if (string.IsNullOrWhiteSpace(result.SerialNumber) && result.NumericSerialNumber.HasValue)
            {
                result.SerialNumber = result.NumericSerialNumber.Value.ToString();
            }

            result.AdvertisedModes = modes
                .OrderBy(mode => mode.Width)
                .ThenBy(mode => mode.Height)
                .ThenBy(mode => mode.RefreshRateHz ?? 0)
                .ToArray();
        }

        /// <summary>
        /// Parses cta extension.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="modes">The modes used by the operation.</param>
        internal static void ParseCtaExtension(byte[] data, int offset, EdidData result, ICollection<DisplayMode> modes)
        {
            int detailedTimingOffset = data[offset + 2];

            // A zero offset means the CTA block has no detailed-timing section and data blocks may extend to the checksum byte.
            if (detailedTimingOffset == 0)
            {
                detailedTimingOffset = 127;
            }

            detailedTimingOffset = MathEx.Clamp(detailedTimingOffset, 4, 127);

            int index = 4;

            // Walk the CTA data-block collection while validating every declared payload boundary.
            while (index < detailedTimingOffset)
            {
                byte header = data[offset + index];
                int  tag    = header >> 5;
                int  length = header & 0x1F;
                ++index;

                if (index + length > detailedTimingOffset)
                {
                    break;
                }

                if (tag == 2)
                {
                    for (int videoIndex = 0; videoIndex < length; ++videoIndex)
                    {
                        int videoIdentificationCode = data[offset + index + videoIndex] & 0x7F;

                        AddMode(modes, GetCtaVideoMode(videoIdentificationCode));
                    }
                }
                else if (tag == 3)
                {
                    ParseAmdVendorSpecificDataBlock(data, offset + index, length, result);
                }

                index += length;
            }

            for (int descriptorOffset = detailedTimingOffset;
                descriptorOffset + 18 <= 127;
                descriptorOffset += 18)
            {
                AddMode(modes, ParseDetailedTiming(data, offset + descriptorOffset, null));
            }
        }

        /// <summary>
        /// Processes coordinate for the EDID component.
        /// </summary>
        /// <param name="x">The x used by the operation.</param>
        /// <param name="y">The y used by the operation.</param>
        /// <returns>The value produced by coordinate.</returns>
        internal static ChromaticityCoordinate Coordinate(int x, int y)
        {
            return new ChromaticityCoordinate(x / 1024.0, y / 1024.0);
        }

        /// <summary>
        /// Processes decode chromaticity for the EDID component.
        /// </summary>
        /// <param name="highBits">The high bits used by the operation.</param>
        /// <param name="lowBits">The low bits used by the operation.</param>
        /// <returns>The value produced by decode chromaticity.</returns>
        internal static int DecodeChromaticity(byte highBits, int lowBits)
        {
            return highBits << 2 | lowBits;
        }

        /// <summary>
        /// Maps display ID panel technology.
        /// </summary>
        /// <param name="technology">The technology used by the operation.</param>
        /// <returns>The value produced by map display ID panel technology.</returns>
        internal static DisplayPanelTechnology MapDisplayIDPanelTechnology(byte technology)
        {
            if (technology <= 0x02)
            {
                // DisplayID reserves its first legacy codes for CRT variants before the family-encoded values.
                return DisplayPanelTechnology.CathodeRayTube;
            }

            // The high nibble identifies the broad panel family; low bits carry technology-specific detail.
            switch (technology & 0xF0)
            {
                case 0x10: return DisplayPanelTechnology.LiquidCrystal;
                case 0x20: return DisplayPanelTechnology.Plasma;
                case 0x50: return DisplayPanelTechnology.OrganicLightEmittingDiode;
                case 0x60: return DisplayPanelTechnology.FieldEmission;
                case 0x90: return DisplayPanelTechnology.MicroElectromechanical;
                default:   return DisplayPanelTechnology.Unknown;
            }
        }

        /// <summary>
        /// Parses AMD vendor specific data block.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="payloadOffset">The payload offset used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="result">The result produced by the operation.</param>
        internal static void ParseAmdVendorSpecificDataBlock(byte[] data, int payloadOffset, int length, EdidData result)
        {
            // Treat the AMD block as optional extension data and reject truncated revisions before reading feature-specific offsets.
            const int MinimumPayloadLength = 15;
            const int MaximumPayloadLength = 20;

            if (length < MinimumPayloadLength
             || length > MaximumPayloadLength
             || data[payloadOffset    ] != 0x1A
             || data[payloadOffset + 1] != 0x00
             || data[payloadOffset + 2] != 0x00)
            {
                return;
            }

            if (data[payloadOffset + 3] != 3)
            {
                return;
            }

            int panelType = (data[payloadOffset + 8] & 0xC0) >> 6;
            DisplayPanelTechnology technology;

            switch (panelType)
            {
                case 1:
                {
                    technology = DisplayPanelTechnology.MiniLED;
                } break;
                case 2:
                {
                    technology = DisplayPanelTechnology.OrganicLightEmittingDiode;
                } break;
                default:
                    return;
            }

            result.PanelTechnology       = technology;
            result.PanelTechnologySource = AmdPanelTechnologySource;
        }

        /// <summary>
        /// Parses chromaticity.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="result">The result produced by the operation.</param>
        internal static void ParseChromaticity(byte[] data, EdidData result)
        {
            // EDID stores the two least-significant bits for all coordinates in bytes 25 and 26;
            // their remaining eight bits live in the following component bytes.
            var redX   = DecodeChromaticity(data[27], (data[25] >> 6) & 0x03);
            var redY   = DecodeChromaticity(data[28], (data[25] >> 4) & 0x03);
            var greenX = DecodeChromaticity(data[29], (data[25] >> 2) & 0x03);
            var greenY = DecodeChromaticity(data[30],  data[25] & 0x03      );
            var blueX  = DecodeChromaticity(data[31], (data[26] >> 6) & 0x03);
            var blueY  = DecodeChromaticity(data[32], (data[26] >> 4) & 0x03);
            var whiteX = DecodeChromaticity(data[33], (data[26] >> 2) & 0x03);
            var whiteY = DecodeChromaticity(data[34],  data[26] & 0x03      );

            if ((redX | redY | greenX | greenY | blueX | blueY | whiteX | whiteY) == 0)
            {
                return;
            }

            result.ChromaticityCoordinates = new DisplayChromaticityCoordinates(
                Coordinate(redX, redY),
                Coordinate(greenX, greenY),
                Coordinate(blueX, blueY),
                Coordinate(whiteX, whiteY));

            result.ColorGamutCoverage =
                ColorGamutCalculator.Calculate(result.ChromaticityCoordinates);
        }

        /// <summary>
        /// Parses display ID extension.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="result">The result produced by the operation.</param>
        internal static void ParseDisplayIDExtension(byte[] data, int offset, EdidData result)
        {
            // DisplayID consists of length-prefixed data blocks; clamp the advertised payload to the 128-byte extension.
            int payloadLength = data[offset + 2];
            var end           = Math.Min(offset + 127, offset + 5 + payloadLength);
            int blockOffset   = offset + 5;

            // Decode each complete DisplayID data block and advance by its declared payload length.
            while (blockOffset + 3 <= end)
            {
                int tag           = data[blockOffset];
                int blockLength   = data[blockOffset + 2];
                int payloadOffset = blockOffset + 3;

                if (payloadOffset + blockLength > end)
                {
                    break;
                }

                if (tag == 0x0C && blockLength >= 1)
                {
                    var technology =
                        MapDisplayIDPanelTechnology(data[payloadOffset]);

                    if (technology != DisplayPanelTechnology.Unknown
                     && result.PanelTechnologySourceText != AmdPanelTechnologySource)
                    {
                        result.PanelTechnology = technology;
                        result.PanelTechnologySource =
                            "DisplayID Display Device Data Block";
                    }
                }
                else if (data[offset + 1] >= 0x20
                      && tag == 0x21
                      && blockLength >= 29)
                {
                    var panelType = (data[blockOffset + 30] & 0x70) >> 4;
                    DisplayPanelTechnology technology;

                    if (panelType == 1)
                    {
                        technology = DisplayPanelTechnology.LiquidCrystal;
                    }
                    else if (panelType == 2)
                    {
                        technology = DisplayPanelTechnology.OrganicLightEmittingDiode;
                    }
                    else
                    {
                        technology = DisplayPanelTechnology.Unknown;
                    }

                    if (technology != DisplayPanelTechnology.Unknown
                     && result.PanelTechnologySourceText != AmdPanelTechnologySource)
                    {
                        result.PanelTechnology       = technology;
                        result.PanelTechnologySource = "DisplayID Display Parameters Data Block";
                    }
                }

                blockOffset = payloadOffset + blockLength;
            }
        }

        /// <summary>
        /// Parses descriptor.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="modes">The modes used by the operation.</param>
        internal static void ParseDescriptor(byte[] data, int offset, EdidData result, ICollection<DisplayMode> modes)
        {
            if (data[offset] != 0 || data[offset + 1] != 0)
            {
                // Nonzero pixel-clock bytes identify a detailed timing descriptor rather than a text record.
                AddMode(modes, ParseDetailedTiming(data, offset, result));

                return;
            }

            if (data[offset + 2] != 0)
            {
                return;
            }

            // Byte three is the descriptor tag once the three-byte monitor-descriptor prefix is confirmed.
            switch (data[offset + 3])
            {
                case 0xFC:
                {
                    result.DisplayName = DecodeTextDescriptor(data, offset);
                } break;
                case 0xFF:
                {
                    result.SerialNumber = DecodeTextDescriptor(data, offset);
                } break;
                case 0xFD:
                {
                    result.FrequencyRange = ParseFrequencyRange(data, offset);
                } break;
            }
        }

        /// <summary>
        /// Parses detailed timing.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="result">The result produced by the operation.</param>
        /// <returns>The parsed detailed timing value.</returns>
        internal static DisplayMode ParseDetailedTiming(byte[] data, int offset, EdidData result)
        {
            // EDID stores the pixel clock in 10 kHz units and splits active/blanking dimensions
            // across low bytes and high nibbles.
            long pixelClockHz = data.ToUInt16LittleEndian(offset) * 10000L;

            if (pixelClockHz == 0)
            {
                return null;
            }

            int horizontalActive   = data[offset + 2] | (data[offset + 4] & 0xF0) << 4;
            int horizontalBlanking = data[offset + 3] | (data[offset + 4] & 0x0F) << 8;
            int verticalActive     = data[offset + 5] | (data[offset + 7] & 0xF0) << 4;
            int verticalBlanking   = data[offset + 6] | (data[offset + 7] & 0x0F) << 8;

            int horizontalTotal    = horizontalActive + horizontalBlanking;
            int verticalTotal      = verticalActive   + verticalBlanking;

            if (horizontalActive <= 0 || verticalActive <= 0 || horizontalTotal <= 0 || verticalTotal <= 0)
            {
                return null;
            }

            if (result != null)
            {
                // A detailed timing descriptor can supply millimeter dimensions when the base
                // descriptor left the coarse centimeter values unset.
                int horizontalSize = data[offset + 12] | (data[offset + 14] & 0xF0) << 4;
                int verticalSize   = data[offset + 13] | (data[offset + 14] & 0x0F) << 8;

                if (!result.MaximumHorizontalSizeMillimeters.HasValue && horizontalSize > 0)
                {
                    result.MaximumHorizontalSizeMillimeters = horizontalSize;
                }

                if (!result.MaximumVerticalSizeMillimeters.HasValue && verticalSize > 0)
                {
                    result.MaximumVerticalSizeMillimeters = verticalSize;
                }
            }

            // Refresh rate includes blanking intervals, not just the visible pixel area.
            double refreshRate = pixelClockHz / (double)(horizontalTotal * verticalTotal);

            return new DisplayMode(
                horizontalActive,
                verticalActive,
                refreshRate,
                (data[offset + 17] & 0x80) != 0,
                pixelClockHz,
                DisplayModeSource.EDID);
        }

        /// <summary>
        /// Parses digital input.
        /// </summary>
        /// <param name="input">The input used by the operation.</param>
        /// <param name="revision">The revision used by the operation.</param>
        /// <param name="result">The result produced by the operation.</param>
        internal static void ParseDigitalInput(byte input, byte revision, EdidData result)
        {
            if (!result.IsDigital || revision < 4)
            {
                return;
            }

            // EDID 1.4 assigns the upper input-definition bits to digital color depth and interface type.
            switch ((input >> 4) & 0x07)
            {
                case 1:
                {
                    result.BitDepth = 6;
                } break;
                case 2:
                {
                    result.BitDepth = 8;
                } break;
                case 3:
                {
                    result.BitDepth = 10;
                } break;
                case 4:
                {
                    result.BitDepth = 12;
                } break;
                case 5:
                {
                    result.BitDepth = 14;
                } break;
                case 6:
                {
                    result.BitDepth = 16;
                } break;
            }

            switch (input & 0x0F)
            {
                case 1:
                {
                    result.DigitalInterface = DisplayConnectionType.DVI;
                } break;
                case 2:
                case 3:
                {
                    result.DigitalInterface = DisplayConnectionType.HDMI;
                } break;
                case 5:
                {
                    result.DigitalInterface = DisplayConnectionType.DisplayPort;
                } break;
            }
        }

        /// <summary>
        /// Parses established timings.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="modes">The modes used by the operation.</param>
        internal static void ParseEstablishedTimings(byte[] data, ICollection<DisplayMode> modes)
        {
            AddEstablishedMode(data[35], 0x80, modes,  720,  400, 70);
            AddEstablishedMode(data[35], 0x40, modes,  720,  400, 88);
            AddEstablishedMode(data[35], 0x20, modes,  640,  480, 60);
            AddEstablishedMode(data[35], 0x10, modes,  640,  480, 67);
            AddEstablishedMode(data[35], 0x08, modes,  640,  480, 72);
            AddEstablishedMode(data[35], 0x04, modes,  640,  480, 75);
            AddEstablishedMode(data[35], 0x02, modes,  800,  600, 56);
            AddEstablishedMode(data[35], 0x01, modes,  800,  600, 60);
            AddEstablishedMode(data[36], 0x80, modes,  800,  600, 72);
            AddEstablishedMode(data[36], 0x40, modes,  800,  600, 75);
            AddEstablishedMode(data[36], 0x20, modes,  832,  624, 75);
            AddEstablishedMode(data[36], 0x10, modes, 1024,  768, 87, true);
            AddEstablishedMode(data[36], 0x08, modes, 1024,  768, 60);
            AddEstablishedMode(data[36], 0x04, modes, 1024,  768, 70);
            AddEstablishedMode(data[36], 0x02, modes, 1024,  768, 75);
            AddEstablishedMode(data[36], 0x01, modes, 1280, 1024, 75);
            AddEstablishedMode(data[37], 0x80, modes, 1152,  870, 75);
        }

        /// <summary>
        /// Adds established mode.
        /// </summary>
        /// <param name="timings">The timings used by the operation.</param>
        /// <param name="mask">The mask used by the operation.</param>
        /// <param name="modes">The modes used by the operation.</param>
        /// <param name="width">The width used by the operation.</param>
        /// <param name="height">The height used by the operation.</param>
        /// <param name="refreshRate">The refresh rate used by the operation.</param>
        /// <param name="isInterlaced">The is interlaced used by the operation.</param>
        internal static void AddEstablishedMode(
            byte timings,
            byte mask,
            ICollection<DisplayMode> modes,
            int width,
            int height,
            double refreshRate,
            bool isInterlaced = false)
        {
            if ((timings & mask) != 0)
            {
                AddMode(modes, new DisplayMode(width, height, refreshRate, isInterlaced, null, DisplayModeSource.EDID));
            }
        }

        /// <summary>
        /// Parses frequency range.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The parsed frequency range value.</returns>
        internal static DisplayFrequencyRange ParseFrequencyRange(byte[] data, int offset)
        {
            int verticalOffset   = 0;
            int horizontalOffset = 0;

            // EDID encodes extended maxima by adding 255 to the vertical and/or horizontal byte ranges.
            switch (data[offset + 4])
            {
                case 0x02:
                {
                    horizontalOffset = 255;
                } break;
                case 0x04:
                {
                    verticalOffset = 255;
                } break;
                case 0x06:
                {
                    verticalOffset   = 255;
                    horizontalOffset = 255;
                } break;
            }

            return new DisplayFrequencyRange(
                data[offset + 5] + verticalOffset,
                data[offset + 6] + verticalOffset,
                data[offset + 7] + horizontalOffset,
                data[offset + 8] + horizontalOffset,
                data[offset + 9] == 0 ? (double?)null : data[offset + 9] * 10.0);
        }

        /// <summary>
        /// Parses standard timings.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="modes">The modes used by the operation.</param>
        internal static void ParseStandardTimings(byte[] data, ICollection<DisplayMode> modes)
        {
            // Decode each two-byte timing slot independently and skip EDID filler values that do not describe a real mode.
            for (int offset = 38; offset < 54; offset += 2)
            {
                byte first  = data[offset];
                byte second = data[offset + 1];

                if (first == 0x01 && second == 0x01)
                {
                    continue;
                }

                int width = (first + 31) * 8;
                int height;

                switch ((second >> 6) & 0x03)
                {
                    case 0:
                    {
                        height = width * 10 / 16;
                    } break;
                    case 1:
                    {
                        height = width * 3 / 4;
                    } break;
                    case 2:
                    {
                        height = width * 4 / 5;
                    } break;
                    default:
                    {
                        height = width * 9 / 16;
                    } break;
                }

                AddMode(modes, new DisplayMode(width, height, (second & 0x3F) + 60, false, null, DisplayModeSource.EDID));
            }
        }

        #endregion
    }
}
