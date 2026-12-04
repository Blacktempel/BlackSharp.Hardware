// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using System.Globalization;

namespace BlackSharp.Hardware.Storage.Partitions
{
    /// <summary>
    /// Associates Linux block partitions with directly mounted filesystems.
    /// </summary>
    internal static class LinuxStoragePartitionReader
    {
        #region Fields

        /// <summary>
        /// Number of bytes represented by one Linux block-sector unit.
        /// </summary>
        private const long SectorBytes = 512;

        /// <summary>
        /// Root containing the kernels block-device and partition metadata.
        /// </summary>
        private const string BlockRoot = "/sys/class/block";

        /// <summary>
        /// Mount table in the current process' mount namespace.
        /// </summary>
        private const string MountInfoPath = "/proc/self/mountinfo";

        #endregion

        #region Public

        /// <summary>
        /// Refreshes Linux partitions and the available capacity of directly mounted filesystems.
        /// </summary>
        /// <param name="device">The physical storage device to refresh.</param>
        /// <returns><see langword="true"/> when its partition snapshot changed.</returns>
        public static bool PopulatePartitions(StorageDevice device)
        {
            return PopulatePartitions(device, BlockRoot, MountInfoPath);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Refreshes a partition snapshot using the supplied Linux metadata paths.
        /// </summary>
        /// <param name="device">The physical storage device to refresh.</param>
        /// <param name="blockRoot">The directory containing the block-device metadata.</param>
        /// <param name="mountInfoPath">The mount table to associate with discovered partitions.</param>
        /// <returns><see langword="true"/> when its partition snapshot changed.</returns>
        internal static bool PopulatePartitions(StorageDevice device, string blockRoot, string mountInfoPath)
        {
            device.PartitionsLastCheckedUtc = DateTime.UtcNow;

            var blockName = Path.GetFileName(device.DevicePath);

            if (string.IsNullOrWhiteSpace(blockName))
            {
                device.PartitionsAreStale = true;

                return false;
            }

            var blockDirectory = Path.Combine(blockRoot, blockName);

            try
            {
                if (!Directory.Exists(blockDirectory))
                {
                    device.PartitionsAreStale = true;

                    return false;
                }

                var mounts = ReadDirectMounts(mountInfoPath);

                var partitions = new List<StoragePartitionInfo>();

                // Convert valid partition metadata to byte ranges; other sysfs entries do not represent partitions.
                foreach (var directory in Directory.EnumerateDirectories(blockDirectory))
                {
                    if (!TryReadUInt32(Path.Combine(directory, "partition"), out var partitionNumber)
                     || !TryReadInt64 (Path.Combine(directory, "start"    ), out var startSectors   )
                     || !TryReadInt64 (Path.Combine(directory, "size"     ), out var lengthSectors  )
                     || startSectors  < 0
                     || lengthSectors < 0
                     || startSectors  > long.MaxValue / SectorBytes
                     || lengthSectors > long.MaxValue / SectorBytes)
                    {
                        continue;
                    }

                    var partition = new StoragePartitionInfo
                    {
                        PartitionStyle  = DiskPartitionStyle.Unknown,
                        PartitionNumber = partitionNumber,
                        StartingOffset  = startSectors  * SectorBytes,
                        PartitionLength = lengthSectors * SectorBytes,
                    };

                    var deviceNumber = File.ReadAllText(Path.Combine(directory, "dev")).Trim();

                    if (mounts.TryGetValue(deviceNumber, out var mountPoint))
                    {
                        partition.VolumePath              = mountPoint;
                        partition.AvailableFreeSpaceBytes = ReadAvailableSpace(mountPoint);
                    }

                    partitions.Add(partition);
                }

                partitions.Sort((left, right) => left.PartitionNumber.CompareTo(right.PartitionNumber));

                var changed = device.PartitionsAreStale
                           || device.Partitions.Count != partitions.Count
                           || device.Partitions.Where((partition, index) =>
                                  !partition.Equals(partitions[index])
                               || partition.VolumePath != partitions[index].VolumePath
                               || partition.AvailableFreeSpaceBytes != partitions[index].AvailableFreeSpaceBytes).Any();

                device.Partitions            = partitions;
                device.PartitionsLastReadUtc = DateTime.UtcNow;
                device.PartitionsAreStale    = false;
                device.LastUpdatedUtc        = DateTime.UtcNow;

                return changed;
            }
            catch (IOException)
            {
                device.PartitionsAreStale = true;

                return false;
            }
            catch (UnauthorizedAccessException)
            {
                device.PartitionsAreStale = true;

                return false;
            }
        }

        /// <summary>
        /// Reads eligible, directly mounted filesystems by their block-device number.
        /// </summary>
        /// <param name="path">The mountinfo file to read.</param>
        /// <returns>One mount point per directly mounted block device.</returns>
        internal static IReadOnlyDictionary<string, string> ReadDirectMounts(string path)
        {
            var mounts = new Dictionary<string, string>(StringComparer.Ordinal);

            // Keep the first directly mounted filesystem path for each unambiguous device number.
            foreach (var line in File.ReadLines(path))
            {
                var fields = line.Split(' ');
                var separator = Array.IndexOf(fields, "-");

                if (fields.Length < 10 || separator < 6 || separator + 2 >= fields.Length)
                {
                    continue;
                }

                var fileSystem = fields[separator + 1];

                // Shared or virtual filesystems do not have an unambiguous free-space owner.
                if (fileSystem == "btrfs" || fileSystem == "zfs" || fileSystem == "overlay"
                 || !fields[separator + 2].StartsWith("/dev/", StringComparison.Ordinal))
                {
                    continue;
                }

                var deviceNumber = fields[2];

                if (!mounts.ContainsKey(deviceNumber))
                {
                    mounts.Add(deviceNumber, UnescapeMountPath(fields[4]));
                }
            }

            return mounts;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads a decimal kernel metadata field.
        /// </summary>
        /// <param name="path">The sysfs metadata path.</param>
        /// <param name="value">The parsed value.</param>
        /// <returns><see langword="true"/> when the field is valid.</returns>
        private static bool TryReadInt64(string path, out long value)
        {
            value = 0;

            return File.Exists(path)
                && long.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// Reads a decimal partition number.
        /// </summary>
        /// <param name="path">The sysfs metadata path.</param>
        /// <param name="value">The parsed number.</param>
        /// <returns><see langword="true"/> when the field is valid.</returns>
        private static bool TryReadUInt32(string path, out uint value)
        {
            value = 0;

            return File.Exists(path)
                && uint.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// Reads available bytes only for a currently accessible mount.
        /// </summary>
        /// <param name="mountPoint">The mounted filesystem path.</param>
        /// <returns>Available bytes, or <see langword="null"/> if the mount disappeared.</returns>
        private static ulong? ReadAvailableSpace(string mountPoint)
        {
            try
            {
                var available = new DriveInfo(mountPoint).AvailableFreeSpace;

                return available >= 0 ? (ulong)available : null;
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        /// <summary>
        /// Decodes the octal escapes used by mountinfo for path separators and whitespace.
        /// </summary>
        /// <param name="value">The encoded mount path.</param>
        /// <returns>The decoded mount path.</returns>
        private static string UnescapeMountPath(string value)
        {
            return value.Replace("\\040", " ").Replace("\\011", "\t").Replace("\\012", "\n").Replace("\\134", "\\");
        }

        #endregion
    }
}
