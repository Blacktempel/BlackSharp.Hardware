// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Utilities;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Monitors storage media presence state and reports relevant changes.
    /// </summary>
    public static class StorageMediaPresenceMonitor
    {
        #region Public

        /// <summary>
        /// Processes extract media watch devices for the storage media presence component.
        /// </summary>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <returns>The extract media watch devices entries.</returns>
        public static List<StorageDevice> ExtractMediaWatchDevices(List<StorageDevice> devices)
        {
            return ExtractMediaWatchDevices(devices, SystemStoragePlatform.Instance);
        }

        /// <summary>
        /// Builds state snapshot.
        /// </summary>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <returns>The constructed state snapshot value.</returns>
        public static Dictionary<string, bool?> BuildStateSnapshot(List<StorageDevice> devices)
        {
            return BuildStateSnapshot(devices, SystemStoragePlatform.Instance);
        }

        /// <summary>
        /// Processes filter no media devices for the storage media presence component.
        /// </summary>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <param name="mediaStates">The media states used by the operation.</param>
        public static void FilterNoMediaDevices(List<StorageDevice> devices, Dictionary<string, bool?> mediaStates)
        {
            FilterNoMediaDevices(devices, mediaStates, SystemStoragePlatform.Instance);
        }

        /// <summary>
        /// Determines whether media watch candidate.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsMediaWatchCandidate(StorageDevice device)
        {
            if (device == null || StorageDeviceFilter.IsExcluded(device))
            {
                return false;
            }

            // A Storage Space is a virtual disk. Presence checks on its member media belong
            // to the already detected physical disks, not to the aggregate device.
            if (device.BusType == StorageBusType.Spaces)
            {
                return false;
            }

            if (device.TransportKind == StorageTransportKind.Sd || device.TransportKind == StorageTransportKind.Mmc)
            {
                return true;
            }

            // Optical and removable USB media need polling; fixed disks are intentionally excluded from this lightweight watcher.
            if (device.BusType == StorageBusType.Sd || device.BusType == StorageBusType.Mmc)
            {
                return true;
            }

            if (device.Controller.Family == StorageControllerFamily.RealtekSd)
            {
                return true;
            }

            if (OS.IsLinux() && IsLinuxRemovableOrCardReaderBlockDevice(device))
            {
                return true;
            }

            if (IsUsbMassStorageDevice(device))
            {
                return IsUsbMassStorageCardReaderCandidate(device);
            }

            if (device.IsRemovable)
            {
                return true;
            }

            var service = StringUtilities.TrimNullPadding(device.Controller.Service);

            if (service.Equals(ControllerServiceNames.RtsUer, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.SdStor, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return IsUsbMassStorageCardReaderCandidate(device);
        }

        /// <summary>
        /// Retrieves media present state.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested media present state.</returns>
        public static bool? GetMediaPresentState(StorageDevice device)
        {
            if (!IsMediaWatchCandidate(device))
            {
                return null;
            }

            // Linux sysfs exposes removable-media state cheaply; native handle queries are retained as the portable fallback.
            if (OS.IsLinux())
            {
                var linuxMediaState = GetLinuxMediaPresentState(device);

                if (linuxMediaState.HasValue)
                {
                    return linuxMediaState.Value;
                }
            }

            if (string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return false;
            }

            return ReadMediaPresentState(device, StorageIoControlFactory.Create());
        }

        #endregion

        #region Internal

        /// <summary>
        /// Clones the devices selected for media monitoring by the platform.
        /// </summary>
        /// <param name="devices">The detected devices, or null for an empty list.</param>
        /// <param name="platform">The platform that classifies media-watch candidates.</param>
        /// <returns>The selected devices.</returns>
        internal static List<StorageDevice> ExtractMediaWatchDevices(List<StorageDevice> devices, IStoragePlatform platform)
        {
            var result = new List<StorageDevice>();

            if (devices == null)
            {
                return result;
            }

            // Key each media-sensitive device by stable identity so snapshots can be compared across rediscovery.
            foreach (var device in devices)
            {
                if (!platform.IsMediaWatchCandidate(device))
                {
                    continue;
                }

                result.Add(StorageDeviceCloneHelper.Clone(device));
            }

            return result;
        }

        /// <summary>
        /// Reads media-presence states for the watched devices.
        /// </summary>
        /// <param name="devices">The devices to poll, or null for an empty snapshot.</param>
        /// <param name="platform">The media classifier plus probe source.</param>
        /// <returns>The detected states keyed by device identity.</returns>
        internal static Dictionary<string, bool?> BuildStateSnapshot(List<StorageDevice> devices, IStoragePlatform platform)
        {
            var result = new Dictionary<string, bool?>(StringComparer.OrdinalIgnoreCase);

            if (devices == null)
            {
                return result;
            }

            // Record the current media state of every removable-device candidate under its stable identity.
            foreach (var device in devices)
            {
                if (!platform.IsMediaWatchCandidate(device))
                {
                    continue;
                }

                var key = StorageDeviceIdentityMatcher.GetStableKey(device);

                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                // Nullable state distinguishes an unknown probe result from definitely absent media.
                result[key] = platform.GetMediaPresentState(device);
            }

            return result;
        }

        /// <summary>
        /// Removes devices with absent media from the visible topology.
        /// </summary>
        /// <param name="devices">The mutable visible topology, or null.</param>
        /// <param name="mediaStates">The media states already read for this scan, if any.</param>
        /// <param name="platform">The media probe source for uncached states plus platform-specific filtering.</param>
        internal static void FilterNoMediaDevices(List<StorageDevice> devices, Dictionary<string, bool?> mediaStates, IStoragePlatform platform)
        {
            // Separate transient empty readers from present media without dropping fixed disks that report incomplete removable-media metadata.
            if (devices == null)
            {
                return;
            }

            // Reconcile devices in reverse so entries without media can be removed safely in place.
            for (int i = devices.Count - 1; i >= 0; --i)
            {
                var device = devices[i];

                bool? mediaPresent;
                var   key = StorageDeviceIdentityMatcher.GetStableKey(device);

                if (mediaStates != null
                 && !string.IsNullOrWhiteSpace(key)
                 && mediaStates.TryGetValue(key, out var cachedState))
                {
                    mediaPresent = cachedState;
                }
                else
                {
                    mediaPresent = platform.GetMediaPresentState(device);
                }

                if (platform.ShouldHideNoMediaDevice(device))
                {
                    devices.RemoveAt(i);
                    continue;
                }

                if (mediaPresent.HasValue && !mediaPresent.Value)
                {
                    devices.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Checks media presence through the portable device I/O fallback chain.
        /// </summary>
        /// <param name="device">The media-watch device with a device path.</param>
        /// <param name="ioControl">The corresponding device I/O access.</param>
        /// <returns>Whether any of the supported queries reports media.</returns>
        internal static bool ReadMediaPresentState(StorageDevice device, IStorageIoControl ioControl)
        {

            // Attribute-only access and full sharing keep this presence check nonintrusive for mounted media.
            var handle = ioControl.OpenDevice(
                device.DevicePath,
                DesiredAccess.FileReadAttributes,
                FileShareMode.All,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                var outBuffer = new byte[sizeof(uint)];

                if (ioControl.SendRawIoControl(handle, IoControlCodes.IOCTL_STORAGE_CHECK_VERIFY2, null, outBuffer, out var bytesReturned))
                {
                    return true;
                }

                if (ioControl.SendRawIoControl(handle, IoControlCodes.IOCTL_STORAGE_CHECK_VERIFY, null, outBuffer, out bytesReturned))
                {
                    return true;
                }

                if (ioControl.TryGetDriveGeometryEx(handle, out var geometryInfo) && geometryInfo.DiskSize > 0)
                {
                    return true;
                }

                if (ioControl.TryGetDriveLayout(handle, out var rawLayout)
                 && rawLayout != null
                 && rawLayout.Length >= Marshal.SizeOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>())
                {
                    var layoutHeader = MarshalExtensions.FromBytes<DRIVE_LAYOUT_INFORMATION_EX_RAW>(rawLayout);

                    var partitionOffset = (int)Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation));
                    var partitionSize   = Marshal.SizeOf<PARTITION_INFORMATION_EX_RAW>();

                    // Inspect complete partition records for a non-empty extent.
                    for (int i = 0; i < layoutHeader.PartitionCount; ++i)
                    {
                        int offset = partitionOffset + (i * partitionSize);

                        if (offset < 0 || offset + partitionSize > rawLayout.Length)
                        {
                            break;
                        }

                        var partitionBytes = new byte[partitionSize];

                        Buffer.BlockCopy(rawLayout, offset, partitionBytes, 0, partitionSize);

                        var partition = MarshalExtensions.FromBytes<PARTITION_INFORMATION_EX_RAW>(partitionBytes);

                        if (partition.PartitionLength > 0)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Checks the Linux media state for a removable block device.
        /// </summary>
        /// <param name="device">The device to classify.</param>
        /// <returns>
        /// Whether the device is removable and has no media.
        /// </returns>
        [ExcludeFromCodeCoverage]
        internal static bool ShouldHideLinuxNoMediaDevice(StorageDevice device)
        {
            if (device == null || !IsLinuxRemovableOrCardReaderBlockDevice(device))
            {
                return false;
            }

            var mediaPresent = GetLinuxMediaPresentState(device);

            return mediaPresent.HasValue && !mediaPresent.Value;
        }

        /// <summary>
        /// Retrieves Linux device path.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested Linux device path.</returns>
        [ExcludeFromCodeCoverage]
        internal static string GetLinuxDevicePath(StorageDevice device)
        {
            if (device == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(device.DevicePath) && File.Exists(device.DevicePath))
            {
                // Prefer the path selected by probing, then fall back to alternate and reconstructed /dev paths. A path
                // is returned only while it still exists to avoid querying a device removed during enumeration.
                return device.DevicePath;
            }

            if (!string.IsNullOrWhiteSpace(device.AlternateDevicePath) && File.Exists(device.AlternateDevicePath))
            {
                return device.AlternateDevicePath;
            }

            var blockName = GetLinuxBlockName(device);

            if (!string.IsNullOrWhiteSpace(blockName))
            {
                var path = Path.Combine("/dev", blockName);

                if (File.Exists(path))
                {
                    return path;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Retrieves Linux block name from device path.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <returns>The requested Linux block name from device path.</returns>
        [ExcludeFromCodeCoverage]
        internal static string GetLinuxBlockNameFromDevicePath(string devicePath)
        {
            if (string.IsNullOrWhiteSpace(devicePath))
            {
                return string.Empty;
            }

            var name = Path.GetFileName(devicePath);

            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            if (Directory.Exists(Path.Combine("/sys/block", name)))
            {
                return name;
            }

            var parentName = TrimLinuxPartitionSuffix(name);

            // A caller may hold a partition path even though media state belongs to the parent block device.
            return Directory.Exists(Path.Combine("/sys/block", parentName)) ? parentName : string.Empty;
        }

        /// <summary>
        /// Retrieves Linux block name from sysfs path.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The requested Linux block name from sysfs path.</returns>
        [ExcludeFromCodeCoverage]
        internal static string GetLinuxBlockNameFromSysfsPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            const string marker = "/block/";
            var index = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

            if (index < 0)
            {
                return string.Empty;
            }

            var tail = path.Substring(index + marker.Length);

            // The first component after /block/ is the whole-disk name; any following components describe partitions or
            // nested sysfs nodes.
            var slashIndex = tail.IndexOf('/');

            var name = slashIndex >= 0 ? tail.Substring(0, slashIndex) : tail;

            return Directory.Exists(Path.Combine("/sys/block", name)) ? name : string.Empty;
        }

        /// <summary>
        /// Processes trim Linux partition suffix for the storage media presence component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by trim Linux partition suffix.</returns>
        internal static string TrimLinuxPartitionSuffix(string name)
        {
            return LinuxStoragePathUtilities.TrimPartitionSuffix(name);
        }

        /// <summary>
        /// Determines whether Linux partition with size.
        /// </summary>
        /// <param name="blockDirectory">The block directory used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        [ExcludeFromCodeCoverage]
        internal static bool HasLinuxPartitionWithSize(string blockDirectory)
        {
            // A Linux block device counts as populated only when sysfs exposes a partition marker
            // with non-zero sectors; empty removable readers often retain the parent block node.
            if (string.IsNullOrWhiteSpace(blockDirectory) || !Directory.Exists(blockDirectory))
            {
                return false;
            }

            try
            {
                // Check every partition directory until one reports a non-zero Linux block size.
                foreach (var childDirectory in Directory.EnumerateDirectories(blockDirectory))
                {
                    if (!File.Exists(Path.Combine(childDirectory, "partition")))
                    {
                        continue;
                    }

                    if (TryReadLinuxUnsignedInteger(Path.Combine(childDirectory, "size"), out var size) && size > 0)
                    {
                        return true;
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        /// <summary>
        /// Attempts to read Linux unsigned integer.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        [ExcludeFromCodeCoverage]
        internal static bool TryReadLinuxUnsignedInteger(string path, out ulong value)
        {
            value = 0;

            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    return false;
                }

                var text = File.ReadAllText(path).Trim();

                return ulong.TryParse(text, out value);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Determines whether USB mass storage device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsUsbMassStorageDevice(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            if (device.TransportKind != StorageTransportKind.Usb && device.BusType != StorageBusType.Usb)
            {
                return false;
            }

            return device.Usb != null && device.Usb.IsMassStorageLike;
        }

        /// <summary>
        /// Determines whether USB mass storage card reader candidate.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsUsbMassStorageCardReaderCandidate(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            if (device.TransportKind != StorageTransportKind.Usb && device.BusType != StorageBusType.Usb)
            {
                return false;
            }

            if (device.Usb == null || !device.Usb.IsMassStorageLike)
            {
                return false;
            }

            var service = StringUtilities.TrimNullPadding(device.Controller.Service);

            if (!service.Equals(ControllerServiceNames.UsbStor, StringComparison.OrdinalIgnoreCase)
             && !service.Equals(ControllerServiceNames.UsbStorWithTrailingSpace, StringComparison.OrdinalIgnoreCase)
             && !service.Equals(ControllerServiceNames.UaspStor, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            //Important: do not filter on properties that change depending on whether media is inserted.
            //The same reader must remain a media-watch candidate both when empty and when a card is present.

            //Some card readers expose themselves as a disk device with no media, no partitions and no volume.
            //This is a strong indicator of a card reader, even if the driver doesn't follow typical patterns.
            if (HasEmptyPseudoVolumeSignature(device))
            {
                return true;
            }

            //Final fallback to look for "card reader" indicators in the various string properties.
            //This is not ideal but may catch some card readers that don't follow usual conventions.
            return HasCardReaderIndicator(device);
        }

        /// <summary>
        /// Determines whether card reader indicator.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool HasCardReaderIndicator(StorageDevice device)
        {
            var combined = string.Join(string.Empty,
                device.DisplayName           ?? string.Empty,
                device.DeviceDescription     ?? string.Empty,
                device.ProductName           ?? string.Empty,
                device.DevicePath            ?? string.Empty,
                device.AlternateDevicePath   ?? string.Empty,
                device.DeviceInstanceID      ?? string.Empty,
                device.ParentInstanceID      ?? string.Empty,
                device.Controller.HardwareID ?? string.Empty);

            return combined.IndexOf("card reader", StringComparison.OrdinalIgnoreCase) >= 0
                || combined.IndexOf("sd card"    , StringComparison.OrdinalIgnoreCase) >= 0
                || combined.IndexOf("sd_card"    , StringComparison.OrdinalIgnoreCase) >= 0
                || combined.IndexOf("mmc"        , StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Determines whether empty pseudo volume signature.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool HasEmptyPseudoVolumeSignature(StorageDevice device)
        {
            if (device.Partitions == null || device.Partitions.Count == 0)
            {
                return false;
            }

            bool hasVolumeMarker = false;

            // Empty pseudo-volumes carry filesystem markers but no usable extent; distinguish them from genuinely partitionless media.
            foreach (var partition in device.Partitions)
            {
                if (!(partition.DriveLetter == null || char.IsWhiteSpace(partition.DriveLetter.Value))
                 || !string.IsNullOrWhiteSpace(partition.VolumePath))
                {
                    hasVolumeMarker = true;
                }

                if (partition.PartitionLength > 0)
                {
                    return false;
                }

                if (partition.PartitionNumber != 0)
                {
                    return false;
                }

                if (partition.MbrPartitionType != 0)
                {
                    return false;
                }

                if (partition.GptPartitionType.HasValue || partition.GptPartitionID.HasValue)
                {
                    return false;
                }
            }

            return hasVolumeMarker;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves Linux media present state.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested Linux media present state.</returns>
        [ExcludeFromCodeCoverage]
        private static bool? GetLinuxMediaPresentState(StorageDevice device)
        {
            var blockName = GetLinuxBlockName(device);

            if (string.IsNullOrWhiteSpace(blockName))
            {
                return null;
            }

            var blockDirectory = Path.Combine("/sys/block", blockName);

            if (!Directory.Exists(blockDirectory))
            {
                return false;
            }

            if (IsLinuxRemovableOrCardReaderBlockDevice(device))
            {
                if (TryGetLinuxDeviceSizeByIoctl(device, out var deviceSize))
                {
                    return deviceSize > 0 || HasLinuxPartitionWithSize(blockDirectory);
                }

                //For removable card-reader slots an open/BLKGETSIZE64 failure often means "no medium".
                //As a non-root fallback, accept explicit partition data, but do not trust a stale raw size alone for USB-style readers.
                if (HasLinuxPartitionWithSize(blockDirectory))
                {
                    return true;
                }

                if (TryReadLinuxUnsignedInteger(Path.Combine(blockDirectory, "size"), out var removableSectorCount)
                 && removableSectorCount > 0
                 && (blockName.StartsWith("mmcblk", StringComparison.OrdinalIgnoreCase)
                  || device.TransportKind == StorageTransportKind.Sd
                  || device.TransportKind == StorageTransportKind.Mmc
                  || device.BusType == StorageBusType.Sd
                  || device.BusType == StorageBusType.Mmc))
                {
                    return true;
                }

                return false;
            }

            if (TryReadLinuxUnsignedInteger(Path.Combine(blockDirectory, "size"), out var sectorCount))
            {
                if (sectorCount > 0)
                {
                    return true;
                }

                return HasLinuxPartitionWithSize(blockDirectory);
            }

            if (device.DiskSizeBytes.HasValue && device.DiskSizeBytes.Value > 0)
            {
                return true;
            }

            return HasLinuxPartitionWithSize(blockDirectory);
        }

        /// <summary>
        /// Determines whether Linux removable or card reader block device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        [ExcludeFromCodeCoverage]
        private static bool IsLinuxRemovableOrCardReaderBlockDevice(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            var blockName = GetLinuxBlockName(device);

            if (string.IsNullOrWhiteSpace(blockName))
            {
                return false;
            }

            if (blockName.StartsWith("mmcblk", StringComparison.OrdinalIgnoreCase))
            {
                // MMC block devices are media-bearing by definition even when a driver omits the removable sysfs flag.
                return true;
            }

            if (device.TransportKind == StorageTransportKind.Sd
             || device.TransportKind == StorageTransportKind.Mmc
             || device.BusType == StorageBusType.Sd
             || device.BusType == StorageBusType.Mmc
             || device.Controller.Family == StorageControllerFamily.RealtekSd)
            {
                return true;
            }

            if (TryReadLinuxUnsignedInteger(Path.Combine("/sys/block", blockName, "removable"), out var removable))
            {
                // For generic sdX devices, let the kernel's removable flag decide after protocol and controller evidence
                // failed to classify the device as a card reader.
                return removable != 0;
            }

            return false;
        }

        /// <summary>
        /// Attempts to get Linux device size by IOCTL.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="diskSize">When this method returns, contains the disk size result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        [ExcludeFromCodeCoverage]
        private static bool TryGetLinuxDeviceSizeByIoctl(StorageDevice device, out ulong diskSize)
        {
            diskSize = 0;

            var devicePath = GetLinuxDevicePath(device);

            if (string.IsNullOrWhiteSpace(devicePath))
            {
                return false;
            }

            var ioControl = StorageIoControlFactory.Create();

            var handle = ioControl.OpenDevice(
                devicePath,
                DesiredAccess.FileReadAttributes,
                FileShareMode.All,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                // A successful geometry query provides the block device's current media size atomically.
                if (!ioControl.TryGetDriveGeometryEx(handle, out var geometryInfo))
                {
                    return false;
                }

                diskSize = geometryInfo.DiskSize;

                return true;
            }
        }

        /// <summary>
        /// Retrieves Linux block name.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested Linux block name.</returns>
        [ExcludeFromCodeCoverage]
        private static string GetLinuxBlockName(StorageDevice device)
        {
            if (device == null)
            {
                return string.Empty;
            }

            var blockName = GetLinuxBlockNameFromDevicePath(device.DevicePath);

            // Resolve concrete device paths first, then fall back to sysfs instance paths retained by enumeration.
            if (!string.IsNullOrWhiteSpace(blockName))
            {
                return blockName;
            }

            blockName = GetLinuxBlockNameFromDevicePath(device.AlternateDevicePath);

            if (!string.IsNullOrWhiteSpace(blockName))
            {
                return blockName;
            }

            blockName = GetLinuxBlockNameFromSysfsPath(device.DeviceInstanceID);

            if (!string.IsNullOrWhiteSpace(blockName))
            {
                return blockName;
            }

            return GetLinuxBlockNameFromSysfsPath(device.ParentInstanceID);
        }

        #endregion
    }
}
