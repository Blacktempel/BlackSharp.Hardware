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
        #region Public

        /// <summary>
        /// Applies namespace data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="data">The raw data to process.</param>
        public static void ApplyNamespaceData(StorageDevice device, byte[] data)
        {
            if (device == null || data == null || data.Length < 128)
            {
                return;
            }

            // NSZE, NCAP, and NUSE are 64-bit little-endian counters at the beginning of every identify-namespace page.
            device.Nvme.NamespaceSize        = data.ToUInt64LittleEndian(0);
            device.Nvme.NamespaceCapacity    = data.ToUInt64LittleEndian(8);
            device.Nvme.NamespaceUtilization = data.ToUInt64LittleEndian(16);

            byte flbas          = data[26];
            var  formattedIndex = (uint)(flbas & 0x0F);

            device.Nvme.NamespaceFormattedLbaIndex = formattedIndex;

            int lbafOffset = 128 + (int)(formattedIndex * 4);

            // FLBAS selects one four-byte LBA format entry. LBADS is an exponent, so a value of 9 represents 512-byte
            // logical blocks; values above 31 cannot be represented by the public 32-bit byte count.
            if (lbafOffset + 4 <= data.Length)
            {
                var lbads = (uint)data[lbafOffset];

                if (lbads <= 31)
                {
                    device.Nvme.NamespaceLbaDataSize = 1u << (int)lbads;
                }
            }
        }

        #endregion
    }
}
