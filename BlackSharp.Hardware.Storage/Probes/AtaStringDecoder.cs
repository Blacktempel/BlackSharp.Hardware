// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using System.Text;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides the ATA string decoder implementation used by the hardware monitoring system.
    /// </summary>
    public static class AtaStringDecoder
    {
        #region Public

        /// <summary>
        /// Reads word swapped string from the underlying device or platform.
        /// </summary>
        /// <param name="identifyData">The identify data used by the operation.</param>
        /// <param name="wordOffset">The word offset used by the operation.</param>
        /// <param name="wordCount">The word count used by the operation.</param>
        /// <returns>The word swapped string value read from the underlying device or platform.</returns>
        public static string ReadWordSwappedString(byte[] identifyData, int wordOffset, int wordCount)
        {
            if (identifyData == null)
            {
                return string.Empty;
            }

            int offset = wordOffset * 2;
            int length = wordCount * 2;

            if (offset < 0 || offset + length > identifyData.Length)
            {
                return string.Empty;
            }

            var tmp = new byte[length];

            // ATA IDENTIFY stores ASCII characters with the two bytes of every 16-bit word reversed.
            Buffer.BlockCopy(identifyData, offset, tmp, 0, length);

            // Restore the order of the two ASCII bytes in each ATA word.
            for (int i = 0; i + 1 < tmp.Length; i += 2)
            {
                byte a = tmp[i];

                tmp[i]     = tmp[i + 1];
                tmp[i + 1] = a;
            }

            // Remove both NUL and fixed-field padding after restoring byte order.
            return StringUtilities.TrimNullPadding(Encoding.ASCII.GetString(tmp));
        }

        #endregion

        #region Internal

        /// <summary>
        /// Reads the serial number from the ATA IDENTIFY response.
        /// </summary>
        /// <param name="identifyData">The ATA IDENTIFY response.</param>
        /// <returns>The decoded serial number, or an empty string if the field is missing.</returns>
        internal static string ReadIdentifySerial(byte[] identifyData)
        {
            return ReadWordSwappedString(identifyData, 10, 10);
        }

        /// <summary>
        /// Reads the firmware revision from the ATA IDENTIFY response.
        /// </summary>
        /// <param name="identifyData">The ATA IDENTIFY response.</param>
        /// <returns>The decoded firmware revision, or an empty string if the field is missing.</returns>
        internal static string ReadIdentifyFirmware(byte[] identifyData)
        {
            return ReadWordSwappedString(identifyData, 23, 4);
        }

        /// <summary>
        /// Reads the model number from the ATA IDENTIFY response.
        /// </summary>
        /// <param name="identifyData">The ATA IDENTIFY response.</param>
        /// <returns>The decoded model number, or an empty string if the field is missing.</returns>
        internal static string ReadIdentifyModel(byte[] identifyData)
        {
            return ReadWordSwappedString(identifyData, 27, 20);
        }

        #endregion
    }
}
