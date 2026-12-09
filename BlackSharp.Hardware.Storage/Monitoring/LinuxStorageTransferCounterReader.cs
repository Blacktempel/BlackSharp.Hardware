// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Utilities;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Reads cumulative transfer counters for Linux block devices.
    /// </summary>
    internal sealed class LinuxStorageTransferCounterReader : IStorageTransferCounterReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a reader for a directory containing whole block devices.
        /// </summary>
        /// <param name="blockDirectory">The root of the block-device statistics.</param>
        internal LinuxStorageTransferCounterReader(string blockDirectory = SysBlockPath)
        {
            _blockDirectory = blockDirectory;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Contains the sysfs directory for whole block devices.
        /// </summary>
        private const string SysBlockPath = "/sys/block";

        /// <summary>
        /// Identifies direct Linux device paths.
        /// </summary>
        private const string DevicePathPrefix = "/dev/";

        /// <summary>
        /// Contains the zero-based column of the completed read sectors.
        /// </summary>
        private const int ReadSectorsIndex = 2;

        /// <summary>
        /// Contains the zero-based column of the completed write sectors.
        /// </summary>
        private const int WriteSectorsIndex = 6;

        /// <summary>
        /// Contains the byte count for one sector in Linux block statistics.
        /// </summary>
        private const ulong SectorBytes = 512;

        /// <summary>
        /// Contains the directory for whole block devices.
        /// </summary>
        private readonly string _blockDirectory;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryRead(StorageDevice device, out StorageTransferCounters counters)
        {
            counters = default;

            var path = device?.DevicePath;
            if (path == null || !path.StartsWith(DevicePathPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            var blockName = path.Substring(DevicePathPrefix.Length);
            if (LinuxStoragePathUtilities.ShouldSkipBlockDevice(blockName)
             || blockName is "." or ".."
             || blockName.IndexOf('/') >= 0
             || blockName.IndexOf('\\') >= 0
             || blockName.IndexOf(':') >= 0
             || blockName.IndexOf('\0') >= 0)
            {
                return false;
            }

            try
            {
                // Only a matching top-level block entry can supply the device's counters.
                using var statistics = File.OpenText(Path.Combine(_blockDirectory, blockName, "stat"));

                return TryParse(statistics.ReadLine(), out counters);
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Converts the read and write sector counters from a sysfs statistics line to byte counts.
        /// </summary>
        /// <param name="statistics">The statistics line, or <see langword="null"/> for a missing line.</param>
        /// <param name="counters">The byte counts, or the default value if parsing fails.</param>
        /// <returns><see langword="true"/> if both counters fit in unsigned 64-bit byte counts.</returns>
        internal static bool TryParse(string statistics, out StorageTransferCounters counters)
        {
            counters = default;

            if (statistics == null)
            {
                return false;
            }

            int   position    = 0;
            ulong readSectors = 0;
            ulong field       = 0;

            // Read the leading columns through the write-sector count. Later columns vary by kernel version.
            for (int index = 0; index <= WriteSectorsIndex; ++index)
            {
                if (!TryReadField(statistics, ref position, out field))
                {
                    return false;
                }

                if (index == ReadSectorsIndex)
                {
                    readSectors = field;
                }
            }

            if (readSectors > ulong.MaxValue / SectorBytes || field > ulong.MaxValue / SectorBytes)
            {
                return false;
            }

            counters = new StorageTransferCounters(readSectors * SectorBytes, field * SectorBytes);

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads an unsigned decimal statistics field at the current position.
        /// </summary>
        /// <param name="statistics">The statistics line containing the field.</param>
        /// <param name="position">The current offset. A successful read advances it to the end of the field.</param>
        /// <param name="field">The parsed number on success.</param>
        /// <returns><see langword="true"/> for a valid unsigned 64-bit field.</returns>
        private static bool TryReadField(string statistics, ref int position, out ulong field)
        {
            field = 0;

            // Skip the whitespace separating this field from the previous one.
            while (position < statistics.Length && char.IsWhiteSpace(statistics[position]))
            {
                ++position;
            }

            int start = position;

            // Accumulate the decimal digits and reject overflow.
            while (position < statistics.Length && !char.IsWhiteSpace(statistics[position]))
            {
                var digit = (uint)(statistics[position] - '0');

                if (digit > 9 || field > (ulong.MaxValue - digit) / 10)
                {
                    return false;
                }

                field = field * 10 + digit;

                ++position;
            }

            return position > start;
        }

        #endregion
    }
}
