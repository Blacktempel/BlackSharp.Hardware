// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.StorageSpaces;
using BlackSharp.Hardware.Storage.Utilities;
using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Text;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Associates Storage Spaces virtual disks with their file-system volumes.
    /// </summary>
    internal static class WindowsStorageSpaceVolumeReader
    {
        #region Fields

        /// <summary>
        /// PnP instance prefix observed for Storage Spaces virtual disks.
        /// </summary>
        internal const string StorageSpaceInstancePrefix = @"STORAGE\DISK\";

        /// <summary>
        /// Character capacity for Windows volume GUID and device names.
        /// </summary>
        private const int VolumeNameBufferCharacters = 1024;

        /// <summary>
        /// Stores the stateless Windows catalog used for production volume queries.
        /// </summary>
        private static readonly IWindowsStorageVolumeCatalog s_nativeVolumeCatalog = new WindowsStorageVolumeCatalog();

        #endregion

        #region Internal

        /// <summary>
        /// Adds file-system usage from volumes on each present Storage Spaces virtual disk.
        /// </summary>
        /// <param name="pools">Pools returned by Spaceport.</param>
        /// <param name="ioControl">Platform IOCTL implementation.</param>
        /// <param name="volumeCatalog">The catalog to use, or null for the current Windows volume catalog.</param>
        internal static void Populate(IReadOnlyList<StoragePool> pools, IStorageIoControl ioControl, IWindowsStorageVolumeCatalog volumeCatalog = null)
        {
            if (pools == null)
                throw new ArgumentNullException(nameof(pools));

            if (ioControl == null)
                throw new ArgumentNullException(nameof(ioControl));

            var spaceIDs = new HashSet<Guid>(pools.SelectMany(pool => pool.Spaces).Select(space => space.ID));

            if (spaceIDs.Count == 0)
            {
                return;
            }

            volumeCatalog ??= s_nativeVolumeCatalog;

            // Disk numbers are temporary. Resolve them from current SetupAPI interfaces,
            // independently of a caller's possibly stale disk snapshot.
            var diskNumbersBySpaceID = ResolveVirtualDiskNumbers(spaceIDs, ioControl, volumeCatalog);

            if (diskNumbersBySpaceID.Count == 0)
            {
                return;
            }

            PopulateFromVolumeExtents(pools, diskNumbersBySpaceID, ReadVolumeDiskNumbers(ioControl, volumeCatalog), volumeCatalog);
        }

        /// <summary>
        /// Matches complete volume extents to virtual disk numbers and sums readable capacities.
        /// </summary>
        /// <param name="pools">Pools whose spaces receive capacity values.</param>
        /// <param name="diskNumbersBySpaceID">Current virtual disk number by space identifier.</param>
        /// <param name="volumeDiskNumbers">Volume GUID paths and all their extent disk numbers.</param>
        /// <param name="volumeCatalog">The source of total capacity and available bytes.</param>
        internal static void PopulateFromVolumeExtents(IReadOnlyList<StoragePool> pools,
            IReadOnlyDictionary<Guid, uint> diskNumbersBySpaceID,
            IReadOnlyDictionary<string, IReadOnlyList<uint>> volumeDiskNumbers,
            IWindowsStorageVolumeCatalog volumeCatalog)
        {
            if (pools == null)
                throw new ArgumentNullException(nameof(pools));

            if (diskNumbersBySpaceID == null)
                throw new ArgumentNullException(nameof(diskNumbersBySpaceID));

            if (volumeDiskNumbers == null)
                throw new ArgumentNullException(nameof(volumeDiskNumbers));

            if (volumeCatalog == null)
                throw new ArgumentNullException(nameof(volumeCatalog));

            // Duplicate virtual disk numbers cannot identify a unique owning space.
            var spaceCountsByDiskNumber = diskNumbersBySpaceID.Values
                .GroupBy(diskNumber => diskNumber)
                .ToDictionary(group => group.Key, group => group.Count());

            // Resolve each pool's volumes against the same topology snapshot.
            foreach (var pool in pools)
            {
                // Aggregate capacity only for spaces with an unambiguous disk number.
                foreach (var space in pool.Spaces)
                {
                    if (!diskNumbersBySpaceID.TryGetValue(space.ID, out uint diskNumber)
                     || spaceCountsByDiskNumber[diskNumber] != 1)
                    {
                        continue;
                    }

                    ulong totalBytes = 0;
                    ulong freeBytes  = 0;
                    int volumeCount  = 0;
                    bool overflow    = false;

                    // Only volumes whose every extent belongs to this virtual disk are counted.
                    // A spanning volume cannot be attributed to one space, and unreadable or
                    // unformatted volumes are absent from the aggregate capacity values.
                    foreach (var volume in volumeDiskNumbers)
                    {
                        if (volume.Value == null || volume.Value.Count == 0
                         || volume.Value.Any(extentDiskNumber => extentDiskNumber != diskNumber))
                        {
                            continue;
                        }

                        if (!volumeCatalog.TryReadCapacity(volume.Key, out var volumeCapacity, out var volumeFree)
                         || volumeFree > volumeCapacity)
                        {
                            continue;
                        }

                        try
                        {
                            totalBytes = checked(totalBytes + volumeCapacity);
                            freeBytes  = checked(freeBytes  + volumeFree    );

                            ++volumeCount;
                        }
                        catch (OverflowException)
                        {
                            overflow = true;
                            break;
                        }
                    }

                    if (!overflow && volumeCount > 0)
                    {
                        space.SetMountedVolumeCapacity(totalBytes, freeBytes, volumeCount);
                    }
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves current disk numbers from SetupAPI paths and validated storage descriptors.
        /// </summary>
        /// <param name="spaceIDs">Spaceport identifiers to resolve.</param>
        /// <param name="ioControl">Platform IOCTL implementation.</param>
        /// <param name="volumeCatalog">The source of PnP disk interfaces.</param>
        /// <returns>Unambiguous space-to-disk-number assignments.</returns>
        private static Dictionary<Guid, uint> ResolveVirtualDiskNumbers(HashSet<Guid> spaceIDs, IStorageIoControl ioControl,
            IWindowsStorageVolumeCatalog volumeCatalog)
        {
            var result = new Dictionary<Guid, uint>();

            IReadOnlyList<PnpDiskNode> diskInterfaces;

            try
            {
                diskInterfaces = volumeCatalog.EnumerateDiskInterfaces();
            }
            catch (Win32Exception)
            {
                return result;
            }

            // Volume GUIDs can refer to any disk in the current inventory.
            if (diskInterfaces.Any(StorageDeviceFilter.IsExcluded))
            {
                return result;
            }

            var ambiguousSpaceIDs = new HashSet<Guid>();

            // Prefer PnP instance IDs that name a requested space. If Windows changes the
            // instance form, the descriptor scan remains a validated fallback.
            foreach (var diskInterface in diskInterfaces.Where(node => HasStorageSpaceInstanceID(node, spaceIDs)))
            {
                TryAddVirtualDiskNumber(diskInterface, spaceIDs, ioControl, result, ambiguousSpaceIDs);
            }

            if (spaceIDs.Any(spaceID => !result.ContainsKey(spaceID) && !ambiguousSpaceIDs.Contains(spaceID)))
            {
                // Check the remaining disk interfaces for descriptor matches.
                foreach (var diskInterface in diskInterfaces.Where(node => !HasStorageSpaceInstanceID(node, spaceIDs)))
                {
                    TryAddVirtualDiskNumber(diskInterface, spaceIDs, ioControl, result, ambiguousSpaceIDs);
                }
            }

            return result;
        }

        /// <summary>
        /// Checks whether a PnP instance ID names a requested virtual disk.
        /// </summary>
        /// <param name="diskInterface">Interface reported by SetupAPI.</param>
        /// <param name="spaceIDs">Requested identifiers.</param>
        /// <returns>Whether the instance ID identifies one requested space.</returns>
        private static bool HasStorageSpaceInstanceID(PnpDiskNode diskInterface, HashSet<Guid> spaceIDs)
        {
            string instanceID = diskInterface.DeviceInstanceID;

            return !string.IsNullOrWhiteSpace(instanceID)
                && instanceID.StartsWith(StorageSpaceInstancePrefix, StringComparison.OrdinalIgnoreCase)
                && Guid.TryParse(instanceID.Substring(StorageSpaceInstancePrefix.Length), out var spaceID)
                && spaceIDs.Contains(spaceID);
        }

        /// <summary>
        /// Accepts a disk number only after bus type and GUID serial have been validated.
        /// </summary>
        /// <param name="diskInterface">Interface reported by SetupAPI.</param>
        /// <param name="spaceIDs">Requested identifiers.</param>
        /// <param name="ioControl">Platform IOCTL implementation.</param>
        /// <param name="result">Validated assignments.</param>
        /// <param name="ambiguousSpaceIDs">Identifiers with conflicting disk numbers.</param>
        private static void TryAddVirtualDiskNumber(PnpDiskNode diskInterface, HashSet<Guid> spaceIDs,
            IStorageIoControl ioControl, Dictionary<Guid, uint> result, HashSet<Guid> ambiguousSpaceIDs)
        {
            SafeFileHandle handle = ioControl.OpenDevice(
                diskInterface.DevicePath,
                DesiredAccess.None,
                FileShareMode.All,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            using (handle)
            {
                // The virtual disk exposes the Spaceport space GUID as its serial number.
                // Require its Spaces bus type, exact GUID and current disk number before
                // assigning a volume to it; a matching name alone is not sufficient.
                if (handle == null || handle.IsInvalid
                 || !ioControl.TryGetStorageDeviceDescriptor(handle, out var descriptor)
                 || descriptor.BusType != StorageBusType.Spaces
                 || !Guid.TryParse(descriptor.SerialNumber, out var spaceID)
                 || !spaceIDs.Contains(spaceID)
                 || ambiguousSpaceIDs.Contains(spaceID)
                 || !ioControl.TryGetStorageDeviceNumber(handle, out var deviceNumber))
                {
                    return;
                }

                if (result.TryGetValue(spaceID, out uint previousNumber))
                {
                    if (previousNumber != deviceNumber.DeviceNumber)
                    {
                        result.Remove(spaceID);
                        ambiguousSpaceIDs.Add(spaceID);
                    }
                }
                else
                {
                    result.Add(spaceID, deviceNumber.DeviceNumber);
                }
            }
        }

        /// <summary>
        /// Enumerates volume GUID paths and reads all disk extents once per non-optical volume device.
        /// </summary>
        /// <param name="ioControl">Platform IOCTL implementation.</param>
        /// <param name="volumeCatalog">The source of volume paths and NT device names.</param>
        /// <returns>Volume paths and their complete disk-number lists.</returns>
        private static Dictionary<string, IReadOnlyList<uint>> ReadVolumeDiskNumbers(IStorageIoControl ioControl,
            IWindowsStorageVolumeCatalog volumeCatalog)
        {
            var result = new Dictionary<string, IReadOnlyList<uint>>(StringComparer.OrdinalIgnoreCase);
            var seenVolumeDevices = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var volumeName = new StringBuilder(VolumeNameBufferCharacters);
            var findHandle = volumeCatalog.FindFirstVolume(volumeName);

            if (findHandle == IntPtr.Zero || findHandle == Kernel32.InvalidHandle)
            {
                return result;
            }

            try
            {
                var deviceNames = new WindowsVolumeDeviceNameReader(volumeCatalog);

                // Resolve each non-optical volume's device name.
                do
                {
                    string volumePath = volumeName.ToString();
                    string volumeDevice = GetVolumeDeviceName(volumePath, deviceNames);

                    // A volume can have several mount points. Count its device only once.
                    if (!WindowsVolumeDeviceNameReader.IsOptical(volumeDevice)
                     && !seenVolumeDevices.Contains(volumeDevice)
                     && WindowsVolumeDiskExtentReader.TryRead(volumePath.TrimEnd('\\'), ioControl, out var extents))
                    {
                        seenVolumeDevices.Add(volumeDevice);
                        result.Add(volumePath, extents.Select(extent => extent.DiskNumber).ToArray());
                    }

                    volumeName.Clear();
                }
                while (volumeCatalog.FindNextVolume(findHandle, volumeName));
            }
            finally
            {
                volumeCatalog.CloseVolumeSearch(findHandle);
            }

            return result;
        }

        /// <summary>
        /// Gets the NT device name so aliases for one volume are counted once.
        /// </summary>
        /// <param name="volumePath">Volume GUID path with trailing separator.</param>
        /// <param name="deviceNames">The reader for DOS device-name mappings.</param>
        /// <returns>Device name, or the original path if it cannot be resolved.</returns>
        private static string GetVolumeDeviceName(string volumePath, WindowsVolumeDeviceNameReader deviceNames)
        {
            if (string.IsNullOrWhiteSpace(volumePath) || volumePath.Length <= 5
             || !volumePath.StartsWith(@"\\?\", StringComparison.Ordinal)
             || !volumePath.EndsWith(@"\", StringComparison.Ordinal))
            {
                return volumePath;
            }

            string dosDeviceName = volumePath.Substring(4, volumePath.Length - 5);

            return deviceNames.Read(dosDeviceName) ?? volumePath;
        }

        #endregion
    }
}
