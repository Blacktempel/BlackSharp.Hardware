// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Monitoring;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Partitions
{
    /// <summary>
    /// Reads complete disk layouts and resolves their drive letters from volume extents.
    /// </summary>
    internal static class StoragePartitionReader
    {
        #region Fields

        /// <summary>
        /// Defines the fixed partition ldm mbr value used by this component.
        /// </summary>
        private const int PartitionLdmMbr = 0x42;

        /// <summary>
        /// Stores the shared partition ldm metadata guid state used across component instances.
        /// </summary>
        private static readonly Guid PartitionLdmMetadataGuid = new("5808C8AA-7E8F-42E0-85D2-E1E90434CFB3");

        /// <summary>
        /// Stores the shared partition ldm data guid state used across component instances.
        /// </summary>
        private static readonly Guid PartitionLdmDataGuid = new("AF9B60A0-1431-4F62-BC68-3311714A69AD");

        #endregion

        #region Public

        /// <summary>
        /// Refreshes the partition snapshot while retaining the last complete snapshot on read failure.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="volumeExtents">An optional volume extent cache shared by one scan.</param>
        /// <param name="resolveVolumeInfo">Whether volume paths may be opened to resolve mount points and free space.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool PopulatePartitions(StorageDevice device, IStorageIoControl ioControl, WindowsVolumeExtentMap volumeExtents = null, bool resolveVolumeInfo = true)
        {
            if (device == null || ioControl == null)
            {
                return false;
            }

            if (ioControl is LinuxStorageIoControl)
            {
                return LinuxStoragePartitionReader.PopulatePartitions(device);
            }

            volumeExtents ??= new WindowsVolumeExtentMap(ioControl);

            if (ioControl is WindowsStorageIoControl windowsIo)
            {
                windowsIo.RegisterDeviceAliases(device);
            }

            device.PartitionsLastCheckedUtc = DateTime.UtcNow;

            // Resolve mount points after the disk read has released its I/O scope.
            if (TryReadDiskLayout(device, ioControl, out var partitions)
             && (!resolveVolumeInfo || AssignDriveLettersAndFreeSpace(partitions, device, volumeExtents)))
            {
                var changed = device.PartitionsAreStale || StorageDeviceSnapshotComparer.AreDifferent(
                    new StorageDevice { Partitions = StorageDeviceCloneHelper.Clone(device).Partitions },
                    new StorageDevice { Partitions = partitions });

                device.Partitions            = partitions;
                device.PartitionsLastReadUtc = DateTime.UtcNow;
                device.PartitionsAreStale    = false;
                device.LastUpdatedUtc        = DateTime.UtcNow;

                return changed;
            }

            // Failure is not an empty layout: preserve the last complete snapshot.
            bool becameStale = !device.PartitionsAreStale;
            device.PartitionsAreStale = true;

            return becameStale;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads the first complete disk layout. A severe error stops further attempts for this disk.
        /// </summary>
        /// <param name="device">The disk whose partition layout is requested.</param>
        /// <param name="ioControl">The I/O instance used to open the disk and read its layout.</param>
        /// <param name="partitions">Receives the parsed partitions, or <see langword="null"/> on failure.</param>
        /// <returns>Whether a complete layout was read.</returns>
        private static bool TryReadDiskLayout(StorageDevice device, IStorageIoControl ioControl, out List<StoragePartitionInfo> partitions)
        {
            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);

            // Try the available paths for the same disk until a layout is read or its I/O scope stops.
            foreach (var path in GetPartitionReadPaths(device))
            {
                if (StorageProbeIoScope.ShouldStop(ioControl))
                {
                    break;
                }

                using var handle = ioControl.OpenDevice(
                    path,
                    DesiredAccess.FileReadAttributes,
                    FileShareMode.All,
                    FileCreationDisposition.OpenExisting,
                    FileFlagsAndAttributes.Normal);

                if (handle != null && !handle.IsInvalid && TryReadPartitions(handle, ioControl, out partitions))
                {
                    return true;
                }
            }

            partitions = null;

            return false;
        }

        /// <summary>
        /// Retrieves partition read paths.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested partition read paths entries.</returns>
        private static IEnumerable<string> GetPartitionReadPaths(StorageDevice device)
        {
            var yielded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            //If we have a storage device number, we can try to read partitions from the physical drive path
            if (device?.StorageDeviceNumber.HasValue == true)
            {
                var physicalDrivePath = $@"\\.\PhysicalDrive{device.StorageDeviceNumber.Value}";

                if (yielded.Add(physicalDrivePath))
                {
                    yield return physicalDrivePath;
                }
            }

            //Try to read from device path
            var devicePath = StringUtilities.FirstNonEmpty(device?.DevicePath);

            if (!string.IsNullOrWhiteSpace(devicePath) && yielded.Add(devicePath))
            {
                yield return devicePath;
            }

            //Try alternate device path
            var alternateDevicePath = StringUtilities.FirstNonEmpty(device?.AlternateDevicePath);

            if (!string.IsNullOrWhiteSpace(alternateDevicePath) && yielded.Add(alternateDevicePath))
            {
                yield return alternateDevicePath;
            }
        }

        /// <summary>
        /// Resolves drive letters and free space from complete volume lookup data.
        /// </summary>
        /// <param name="partitions">The partitions used by the operation.</param>
        /// <param name="device">The disk being refreshed.</param>
        /// <param name="volumeExtents">The extent cache shared by this scan.</param>
        /// <returns>Whether the volume lookups are complete enough to publish the layout.</returns>
        private static bool AssignDriveLettersAndFreeSpace(
            List<StoragePartitionInfo> partitions,
            StorageDevice device,
            WindowsVolumeExtentMap volumeExtents)
        {
            if (partitions == null || partitions.Count == 0 || !device.StorageDeviceNumber.HasValue)
            {
                return true;
            }

            uint diskNumber = device.StorageDeviceNumber.Value;

            //Go through all drive letters and query their disk extents to find matches with the partitions we have read
            for (char driveLetter = 'A'; driveLetter <= 'Z'; ++driveLetter)
            {
                if (!volumeExtents.TryGet(driveLetter, out var extents, out bool severeFailure, out bool queryFailed))
                {
                    bool previousVolumeStillExpected = queryFailed
                        && device.Partitions?.Any(old => old.DriveLetter == driveLetter
                            && partitions.Any(current => current.StartingOffset == old.StartingOffset)) == true;

                    if (severeFailure || previousVolumeStillExpected)
                    {
                        return false;
                    }

                    continue;
                }

                // Iterate through the complete disk extent table for this volume. The shared
                // reader retries an insufficient buffer before any partition is assigned a letter.
                foreach (var extent in extents)
                {
                    foreach (var partition in partitions)
                    {
                        // Match by disk number and starting offset because a volume may expose
                        // several extents, potentially on different disks.
                        if (extent.DiskNumber == diskNumber && extent.StartingOffset == partition.StartingOffset)
                        {
                            partition.DriveLetter            = driveLetter;
                            partition.VolumePath             = $@"{driveLetter}:\";
                            partition.HasSharedVolumeExtents = extents.Count > 1;

                            // Query free space only after the partition has a usable volume path.
                            if (volumeExtents.TryGetAvailableFreeSpace(partition.VolumePath, out var freeBytes))
                            {
                                partition.AvailableFreeSpaceBytes = freeBytes;
                            }
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Converts partition style.
        /// </summary>
        /// <param name="rawStyle">The raw style used by the operation.</param>
        /// <returns>The converted partition style value.</returns>
        private static DiskPartitionStyle ConvertPartitionStyle(int rawStyle)
        {
            switch (rawStyle)
            {
                case 0:
                    return DiskPartitionStyle.Mbr;
                case 1:
                    return DiskPartitionStyle.Gpt;
                default:
                    return DiskPartitionStyle.Raw;
            }
        }

        /// <summary>
        /// Processes decode gpt name for the storage partition component.
        /// </summary>
        /// <param name="rawGpt">The raw gpt used by the operation.</param>
        /// <returns>The value produced by decode gpt name.</returns>
        private static string DecodeGptName(PARTITION_INFORMATION_GPT_RAW rawGpt)
        {
            return StringUtilities.TrimNullPadding(rawGpt.NameStr);
        }

        /// <summary>
        /// Parses a complete drive layout, distinguishing an empty layout from a failed read.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="result">The parsed partitions when the read succeeds.</param>
        /// <returns>Whether the complete layout was read and validated.</returns>
        private static bool TryReadPartitions(SafeFileHandle handle, IStorageIoControl ioControl, out List<StoragePartitionInfo> result)
        {
            result = new List<StoragePartitionInfo>();

            var partitionOffset = (int)Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation));

            if (!ioControl.TryGetDriveLayout(handle, out var rawLayout) || rawLayout == null || rawLayout.Length < partitionOffset)
            {
                return false;
            }

            // DRIVE_LAYOUT_INFORMATION_EX stores a variable array; validate every entry boundary before decoding GPT or MBR metadata.
            var partitionCount = BitConverter.ToUInt32(rawLayout, sizeof(uint));
            var partitionSize  = Marshal.SizeOf<PARTITION_INFORMATION_EX_RAW>();

            if (partitionCount > (rawLayout.Length - partitionOffset) / partitionSize)
            {
                return false;
            }

            // Decode every partition entry that fits in the layout and project its GPT or MBR metadata.
            for (int i = 0; i < partitionCount; ++i)
            {
                int offset = partitionOffset + (i * partitionSize);

                var entryBytes = new byte[partitionSize];

                Buffer.BlockCopy(rawLayout, offset, entryBytes, 0, partitionSize);

                var entry = MarshalExtensions.FromBytes<PARTITION_INFORMATION_EX_RAW>(entryBytes);

                var partition = new StoragePartitionInfo();

                partition.PartitionStyle     = ConvertPartitionStyle(entry.PartitionStyle);
                partition.StartingOffset     = entry.StartingOffset;
                partition.PartitionLength    = entry.PartitionLength;
                partition.PartitionNumber    = entry.PartitionNumber;
                partition.RewritePartition   = entry.RewritePartition != 0;
                partition.IsServicePartition = entry.IsServicePartition != 0;

                if (partition.PartitionStyle == DiskPartitionStyle.Mbr)
                {
                    partition.MbrPartitionType       = entry.Layout.Mbr.PartitionType;
                    partition.MbrBootIndicator       = entry.Layout.Mbr.BootIndicator != 0;
                    partition.MbrRecognizedPartition = entry.Layout.Mbr.RecognizedPartition != 0;
                    partition.MbrPartitionID         = entry.Layout.Mbr.PartitionID;
                    partition.IsDynamicDiskPartition = entry.Layout.Mbr.PartitionType == PartitionLdmMbr;
                }
                else if (partition.PartitionStyle == DiskPartitionStyle.Gpt)
                {
                    partition.GptPartitionType = entry.Layout.Gpt.PartitionType;
                    partition.GptPartitionID   = entry.Layout.Gpt.PartitionID;
                    partition.GptAttributes    = entry.Layout.Gpt.Attributes;
                    partition.GptName          = DecodeGptName(entry.Layout.Gpt);
                    partition.IsDynamicDiskPartition =
                        entry.Layout.Gpt.PartitionType == PartitionLdmMetadataGuid
                     || entry.Layout.Gpt.PartitionType == PartitionLdmDataGuid;
                }

                result.Add(partition);
            }

            return true;
        }

        #endregion
    }
}
