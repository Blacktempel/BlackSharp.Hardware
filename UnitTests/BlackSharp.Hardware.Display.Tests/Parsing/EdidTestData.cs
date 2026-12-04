// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using System.Text;

namespace BlackSharp.Hardware.Display.Tests.Parsing
{
    /// <summary>
    /// Provides the EDID test data implementation used by the hardware monitoring system.
    /// </summary>
    internal static class EdidTestData
    {
        #region Public

        /// <summary>
        /// Verifies that create complete base EDID.
        /// </summary>
        /// <returns>The newly created complete base EDID entries.</returns>
        public static byte[] CreateCompleteBaseEdid()
        {
            var edid = CreateBaseEdid();

            SetDetailedTiming(edid, 54, 1920, 280, 1080, 45, 148500000, 598, 336);

            SetTextDescriptor(edid, 72, 0xFC, "UltraPanel");
            SetTextDescriptor(edid, 90, 0xFF, "SN-42"     );

            SetRangeDescriptor(edid, 108, 48, 144, 30, 160, 600);

            UpdateChecksum(edid, 0);

            return edid;
        }

        /// <summary>
        /// Verifies that create base EDID.
        /// </summary>
        /// <param name="extensionCount">The extension count used by the operation.</param>
        /// <returns>The newly created base EDID entries.</returns>
        public static byte[] CreateBaseEdid(int extensionCount = 0)
        {
            var edid      = new byte[(extensionCount + 1) * 128];
            byte[] header = { 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x00 };

            Array.Copy(header, edid, header.Length);

            SetManufacturerID(edid, "DEL");

            edid[10] = 0x34;
            edid[11] = 0x12;
            edid[12] = 0xDD;
            edid[13] = 0xCC;
            edid[14] = 0xBB;
            edid[15] = 0xAA;
            edid[16] = 12;
            edid[17] = 34;
            edid[18] = 1;
            edid[19] = 4;
            edid[20] = 0xA2;
            edid[21] = 60;
            edid[22] = 34;
            edid[23] = 120;
            edid[24] = 0x0A;

            SetChromaticityCoordinates(edid, 0.640, 0.330, 0.300, 0.600, 0.150, 0.060, 0.3127, 0.3290);

            edid[35] = 0x20;

            for (int offset = 38; offset < 54; offset += 2)
            {
                edid[offset]     = 0x01;
                edid[offset + 1] = 0x01;
            }

            edid[38]  = (byte)(1920 / 8 - 31);
            edid[39]  = 0xFC;
            edid[126] = (byte)extensionCount;

            UpdateChecksum(edid, 0);

            return edid;
        }

        /// <summary>
        /// Verifies that create cta EDID.
        /// </summary>
        /// <returns>The newly created cta EDID entries.</returns>
        public static byte[] CreateCtaEdid()
        {
            var edid      = CreateBaseEdid(1);
            int extension = 128;

            edid[extension]     = 0x02;
            edid[extension + 1] = 0x03;
            edid[extension + 2] = 8;
            edid[extension + 3] = 0;
            edid[extension + 4] = 0x43;
            edid[extension + 5] = 16;
            edid[extension + 6] = 97;
            edid[extension + 7] = 118;

            SetDetailedTiming(edid, extension + 8, 2560, 160, 1440, 41, 586000000, 600, 340);

            UpdateChecksum(edid, 1);

            return edid;
        }

        /// <summary>
        /// Verifies that create display ID EDID.
        /// </summary>
        /// <param name="displayTechnology">The display technology used by the operation.</param>
        /// <returns>The newly created display ID EDID entries.</returns>
        public static byte[] CreateDisplayIDEdid(byte displayTechnology)
        {
            var edid      = CreateBaseEdid(1);
            int extension = 128;

            edid[extension]     = 0x70;
            edid[extension + 1] = 0x12;
            edid[extension + 2] = 4;
            edid[extension + 3] = 3;
            edid[extension + 4] = 0;
            edid[extension + 5] = 0x0C;
            edid[extension + 6] = 0;
            edid[extension + 7] = 1;
            edid[extension + 8] = displayTechnology;

            UpdateChecksum(edid, 1);

            return edid;
        }

        /// <summary>
        /// Verifies that create display ID V 2 EDID.
        /// </summary>
        /// <param name="displayTechnology">The display technology used by the operation.</param>
        /// <returns>The newly created display ID V 2 EDID entries.</returns>
        public static byte[] CreateDisplayIDV2Edid(byte displayTechnology)
        {
            var edid      = CreateBaseEdid(1);
            int extension = 128;
            int block     = extension + 5;

            edid[extension]     = 0x70;
            edid[extension + 1] = 0x20;
            edid[extension + 2] = 32;
            edid[extension + 3] = 3;
            edid[extension + 4] = 0;
            edid[block]         = 0x21;
            edid[block + 1]     = 0;
            edid[block + 2]     = 29;
            edid[block + 30]    = (byte)((displayTechnology & 0x07) << 4);

            UpdateChecksum(edid, 1);

            return edid;
        }

        /// <summary>
        /// Verifies that create AMD vendor specific data block EDID.
        /// </summary>
        /// <param name="panelType">The panel type used by the operation.</param>
        /// <returns>The newly created AMD vendor specific data block EDID entries.</returns>
        public static byte[] CreateAmdVendorSpecificDataBlockEdid(byte panelType)
        {
            var edid      = CreateBaseEdid(1);
            int extension = 128;
            int block     = extension + 4;

            edid[extension]     = 0x02;
            edid[extension + 1] = 0x03;
            edid[extension + 2] = 20;
            edid[block]         = 0x6F;
            edid[block + 1]     = 0x1A;
            edid[block + 2]     = 0x00;
            edid[block + 3]     = 0x00;
            edid[block + 4]     = 0x03;
            edid[block + 9]     = (byte)((panelType & 0x03) << 6);

            UpdateChecksum(edid, 1);

            return edid;
        }

        /// <summary>
        /// Verifies that create conflicting panel technology EDID.
        /// </summary>
        /// <returns>The newly created conflicting panel technology EDID entries.</returns>
        public static byte[] CreateConflictingPanelTechnologyEdid()
        {
            var edid      = CreateBaseEdid(2);
            var amd       = CreateAmdVendorSpecificDataBlockEdid(2);
            var displayID = CreateDisplayIDV2Edid(1);

            Array.Copy(amd      , 128, edid, 128, 128);
            Array.Copy(displayID, 128, edid, 256, 128);

            UpdateChecksum(edid, 0);

            return edid;
        }

        /// <summary>
        /// Verifies that set chromaticity coordinates.
        /// </summary>
        /// <param name="edid">The EDID used by the operation.</param>
        /// <param name="redX">The red X used by the operation.</param>
        /// <param name="redY">The red Y used by the operation.</param>
        /// <param name="greenX">The green X used by the operation.</param>
        /// <param name="greenY">The green Y used by the operation.</param>
        /// <param name="blueX">The blue X used by the operation.</param>
        /// <param name="blueY">The blue Y used by the operation.</param>
        /// <param name="whiteX">The white X used by the operation.</param>
        /// <param name="whiteY">The white Y used by the operation.</param>
        public static void SetChromaticityCoordinates(
            byte[] edid,
            double redX,
            double redY,
            double greenX,
            double greenY,
            double blueX,
            double blueY,
            double whiteX,
            double whiteY)
        {
            var encodedRedX   = EncodeChromaticity(redX);
            var encodedRedY   = EncodeChromaticity(redY);
            var encodedGreenX = EncodeChromaticity(greenX);
            var encodedGreenY = EncodeChromaticity(greenY);
            var encodedBlueX  = EncodeChromaticity(blueX);
            var encodedBlueY  = EncodeChromaticity(blueY);
            var encodedWhiteX = EncodeChromaticity(whiteX);
            var encodedWhiteY = EncodeChromaticity(whiteY);

            edid[25] = (byte)(
                (encodedRedX & 0x03) << 6 |
                (encodedRedY & 0x03) << 4 |
                (encodedGreenX & 0x03) << 2 |
                encodedGreenY & 0x03);
            edid[26] = (byte)(
                (encodedBlueX & 0x03) << 6 |
                (encodedBlueY & 0x03) << 4 |
                (encodedWhiteX & 0x03) << 2 |
                encodedWhiteY & 0x03);
            edid[27] = (byte)(encodedRedX >> 2);
            edid[28] = (byte)(encodedRedY >> 2);
            edid[29] = (byte)(encodedGreenX >> 2);
            edid[30] = (byte)(encodedGreenY >> 2);
            edid[31] = (byte)(encodedBlueX >> 2);
            edid[32] = (byte)(encodedBlueY >> 2);
            edid[33] = (byte)(encodedWhiteX >> 2);
            edid[34] = (byte)(encodedWhiteY >> 2);
        }

        /// <summary>
        /// Verifies that set detailed timing.
        /// </summary>
        /// <param name="edid">The EDID used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="horizontalActive">The horizontal active used by the operation.</param>
        /// <param name="horizontalBlanking">The horizontal blanking used by the operation.</param>
        /// <param name="verticalActive">The vertical active used by the operation.</param>
        /// <param name="verticalBlanking">The vertical blanking used by the operation.</param>
        /// <param name="pixelClockHz">The pixel clock hz used by the operation.</param>
        /// <param name="horizontalSizeMillimeters">The horizontal size millimeters used by the operation.</param>
        /// <param name="verticalSizeMillimeters">The vertical size millimeters used by the operation.</param>
        /// <param name="interlaced">The interlaced used by the operation.</param>
        public static void SetDetailedTiming(
            byte[] edid,
            int offset,
            int horizontalActive,
            int horizontalBlanking,
            int verticalActive,
            int verticalBlanking,
            long pixelClockHz,
            int horizontalSizeMillimeters,
            int verticalSizeMillimeters,
            bool interlaced = false)
        {
            var pixelClock = (ushort)(pixelClockHz / 10000);

            edid[offset]     = (byte)pixelClock;
            edid[offset + 1] = (byte)(pixelClock >> 8);
            edid[offset + 2] = (byte)horizontalActive;
            edid[offset + 3] = (byte)horizontalBlanking;
            edid[offset + 4] = (byte)(((horizontalActive >> 8) & 0x0F) << 4 |
                (horizontalBlanking >> 8) & 0x0F);
            edid[offset + 5] = (byte)verticalActive;
            edid[offset + 6] = (byte)verticalBlanking;
            edid[offset + 7] = (byte)(((verticalActive >> 8) & 0x0F) << 4 |
                (verticalBlanking >> 8) & 0x0F);
            edid[offset + 12] = (byte)horizontalSizeMillimeters;
            edid[offset + 13] = (byte)verticalSizeMillimeters;
            edid[offset + 14] = (byte)(((horizontalSizeMillimeters >> 8) & 0x0F) << 4 |
                (verticalSizeMillimeters >> 8) & 0x0F);
            edid[offset + 17] = interlaced ? (byte)0x80 : (byte)0;
        }

        /// <summary>
        /// Verifies that set range descriptor.
        /// </summary>
        /// <param name="edid">The EDID used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="minimumVertical">The minimum vertical used by the operation.</param>
        /// <param name="maximumVertical">The maximum vertical used by the operation.</param>
        /// <param name="minimumHorizontal">The minimum horizontal used by the operation.</param>
        /// <param name="maximumHorizontal">The maximum horizontal used by the operation.</param>
        /// <param name="maximumPixelClockMHz">The maximum pixel clock M hz used by the operation.</param>
        /// <param name="offsetFlags">The offset flags used by the operation.</param>
        public static void SetRangeDescriptor(
            byte[] edid,
            int offset,
            byte minimumVertical,
            byte maximumVertical,
            byte minimumHorizontal,
            byte maximumHorizontal,
            int maximumPixelClockMHz,
            byte offsetFlags = 0)
        {
            edid[offset]     = 0;
            edid[offset + 1] = 0;
            edid[offset + 2] = 0;
            edid[offset + 3] = 0xFD;
            edid[offset + 4] = offsetFlags;
            edid[offset + 5] = minimumVertical;
            edid[offset + 6] = maximumVertical;
            edid[offset + 7] = minimumHorizontal;
            edid[offset + 8] = maximumHorizontal;
            edid[offset + 9] = (byte)(maximumPixelClockMHz / 10);
        }

        /// <summary>
        /// Verifies that set text descriptor.
        /// </summary>
        /// <param name="edid">The EDID used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="tag">The tag used by the operation.</param>
        /// <param name="text">The text used by the operation.</param>
        public static void SetTextDescriptor(byte[] edid, int offset, byte tag, string text)
        {
            edid[offset]     = 0;
            edid[offset + 1] = 0;
            edid[offset + 2] = 0;
            edid[offset + 3] = tag;
            edid[offset + 4] = 0;

            var textBytes = Encoding.ASCII.GetBytes(text ?? string.Empty);
            var length    = Math.Min(13, textBytes.Length);

            Array.Copy(textBytes, 0, edid, offset + 5, length);

            for (int index = length; index < 13; ++index)
            {
                edid[offset + 5 + index] = 0x20;
            }
        }

        /// <summary>
        /// Verifies that update checksum.
        /// </summary>
        /// <param name="edid">The EDID used by the operation.</param>
        /// <param name="blockIndex">The block index used by the operation.</param>
        public static void UpdateChecksum(byte[] edid, int blockIndex)
        {
            int offset = blockIndex * 128;
            int sum    = 0;

            for (int index = 0; index < 127; ++index)
            {
                sum += edid[offset + index];
            }

            edid[offset + 127] = (byte)((256 - (sum & 0xFF)) & 0xFF);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that encode chromaticity.
        /// </summary>
        /// <param name="value">The value to use for encode chromaticity.</param>
        /// <returns>The rounded ten-bit chromaticity code.</returns>
        private static int EncodeChromaticity(double value)
        {
            return Math.Max(0, Math.Min(1023, (int)Math.Round(value * 1024.0, MidpointRounding.AwayFromZero)));
        }

        /// <summary>
        /// Verifies that set manufacturer ID.
        /// </summary>
        /// <param name="edid">The EDID used by the operation.</param>
        /// <param name="manufacturerID">The manufacturer identifier.</param>
        private static void SetManufacturerID(byte[] edid, string manufacturerID)
        {
            var encoded = (ushort)(
                (manufacturerID[0] - 'A' + 1) << 10 |
                (manufacturerID[1] - 'A' + 1) << 5 |
                manufacturerID[2] - 'A' + 1);

            ByteArrayExtensions.WriteUInt16BigEndian(edid, 8, encoded);
        }

        #endregion
    }
}
