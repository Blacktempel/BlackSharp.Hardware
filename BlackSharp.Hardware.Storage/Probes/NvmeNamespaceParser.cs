// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Parses platform data into NVMe namespace values.
    /// </summary>
    public static class NvmeNamespaceParser
    {
        #region Fields

        /// <summary>
        /// The minimum byte count required in the Identify Namespace page.
        /// </summary>
        internal const int MinimumDataLength = 128;

        /// <summary>
        /// The byte offset of the zero-based common LBA format count.
        /// </summary>
        private const int CommonFormatCountOffset = 25;

        /// <summary>
        /// The byte offset of the Formatted LBA Size field.
        /// </summary>
        private const int FormattedLbaSizeOffset = 26;

        /// <summary>
        /// The byte offset of the number of LBA formats with unique attributes.
        /// </summary>
        private const int UniqueFormatCountOffset = 82;

        /// <summary>
        /// The number of LBA formats addressable by the lower format index bits.
        /// </summary>
        private const int LegacyFormatCount = 16;

        /// <summary>
        /// Selects the four low index bits in the Formatted LBA Size field.
        /// </summary>
        private const uint LowerFormatIndexMask = 0x0F;

        /// <summary>
        /// Selects the two high index bits in the Formatted LBA Size field.
        /// </summary>
        private const uint UpperFormatIndexMask = 0x60;

        /// <summary>
        /// Shifts the high index bits past the metadata flag.
        /// </summary>
        private const int UpperFormatIndexShift = 1;

        /// <summary>
        /// The fixed byte width of an LBA format descriptor.
        /// </summary>
        private const int LbaFormatSize = 4;

        /// <summary>
        /// The byte offset of the data size exponent within an LBA format descriptor.
        /// </summary>
        private const int LbaDataSizeExponentOffset = 2;

        /// <summary>
        /// The smallest supported power-of-two LBA data size exponent.
        /// </summary>
        private const int MinimumLbaDataSizeExponent = 9;

        /// <summary>
        /// The largest exponent representable as a 32-bit unsigned byte count.
        /// </summary>
        private const int MaximumLbaDataSizeExponent = 31;

        #endregion

        #region Public

        /// <summary>
        /// Applies namespace data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="data">The raw data to process.</param>
        public static void ApplyNamespaceData(StorageDevice device, byte[] data)
        {
            if (device == null || data == null || data.Length < MinimumDataLength)
            {
                return;
            }

            // NSZE, NCAP, and NUSE are 64-bit little-endian counters at the beginning of every identify-namespace page.
            device.Nvme.NamespaceSize        = data.ToUInt64LittleEndian(0);
            device.Nvme.NamespaceCapacity    = data.ToUInt64LittleEndian(8);
            device.Nvme.NamespaceUtilization = data.ToUInt64LittleEndian(16);

            var commonFormatCount = data[CommonFormatCountOffset] + 1;
            var uniqueFormatCount = data[UniqueFormatCountOffset];
            var flbas             = (uint)data[FormattedLbaSizeOffset];
            var formattedIndex    = flbas & LowerFormatIndexMask;

            if (commonFormatCount + uniqueFormatCount > LegacyFormatCount)
            {
                formattedIndex |= (flbas & UpperFormatIndexMask) >> UpperFormatIndexShift;
            }

            device.Nvme.NamespaceFormattedLbaIndex = formattedIndex;
            device.Nvme.NamespaceLbaDataSize       = null;

            // This Identify page contains the descriptors for common LBA formats.
            if (formattedIndex >= commonFormatCount)
            {
                return;
            }

            int lbafOffset = MinimumDataLength + (int)formattedIndex * LbaFormatSize;

            // Read the data size exponent from the selected LBA format entry.
            if (lbafOffset + LbaFormatSize <= data.Length)
            {
                var lbads = data[lbafOffset + LbaDataSizeExponentOffset];

                if (lbads >= MinimumLbaDataSizeExponent && lbads <= MaximumLbaDataSizeExponent)
                {
                    device.Nvme.NamespaceLbaDataSize = 1u << lbads;
                }
            }
        }

        #endregion
    }
}
