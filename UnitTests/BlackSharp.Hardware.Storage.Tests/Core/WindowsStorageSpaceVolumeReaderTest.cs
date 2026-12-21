// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.StorageSpaces;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies volume-to-space association with synthetic disk numbers and volume extents.
    /// </summary>
    [TestClass]
    public sealed class WindowsStorageSpaceVolumeReaderTest
    {
        #region Public

        /// <summary>
        /// Sums each matching volume once and never queries the host file system.
        /// </summary>
        [TestMethod]
        public void PopulatesOnlyTheMatchingSpaceFromSyntheticVolumes()
        {
            // Arrange
            var poolID  = new Guid("00000000-0000-0000-0000-000000000001");
            var spaceID = new Guid("00000000-0000-0000-0000-000000000002");
            var otherID = new Guid("00000000-0000-0000-0000-000000000003");

            var space      = new StorageSpace(poolID, spaceID, "Test space"      , string.Empty, 1000);
            var otherSpace = new StorageSpace(poolID, otherID, "Other test space", string.Empty, 1000);

            var pool = new StoragePool(poolID, "Test pool", string.Empty, false, 2000, 1000, 3, 3);

            pool.SetSpaces(new List<StorageSpace> { space, otherSpace });

            var catalog = new FixtureWindowsStorageVolumeCatalog();
            catalog.Capacities.Add("synthetic-volume-a", new FixtureWindowsStorageVolumeCatalog.VolumeCapacity(400UL, 300UL));
            catalog.Capacities.Add("synthetic-volume-b", new FixtureWindowsStorageVolumeCatalog.VolumeCapacity(200UL, 50UL));

            // Act
            WindowsStorageSpaceVolumeReader.PopulateFromVolumeExtents(
                new[] { pool },
                new Dictionary<Guid, uint> { [spaceID] = 7, [otherID] = 8 },
                new Dictionary<string, IReadOnlyList<uint>>
                {
                    ["synthetic-volume-a"] = new uint[] { 7, 7 },
                    ["synthetic-volume-b"] = new uint[] { 7 },
                    ["synthetic-spanned"] = new uint[] { 7, 8 }
                }, catalog);

            // Assert
            CollectionAssert.AreEquivalent(new[] { "synthetic-volume-a", "synthetic-volume-b" }, catalog.CapacityQueries);

            Assert.AreEqual((ulong)600, space.MountedVolumeSizeBytes);
            Assert.AreEqual((ulong)350, space.MountedVolumeFreeBytes);
            Assert.AreEqual((ulong)250, space.MountedVolumeUsedBytes);
            Assert.AreEqual(2, space.MountedVolumeCount);

            Assert.IsNull(otherSpace.MountedVolumeSizeBytes);
        }

        /// <summary>
        /// Associates multiple spaces independently from the caller's physical-disk list.
        /// </summary>
        [TestMethod]
        public void PopulatesMultipleSpacesWithoutAggregateDisks()
        {
            // Arrange
            var poolID   = Guid.NewGuid();
            var firstID  = Guid.NewGuid();
            var secondID = Guid.NewGuid();
            var firstSpace  = new StorageSpace(poolID, firstID, "First space", string.Empty, 1000);
            var secondSpace = new StorageSpace(poolID, secondID, "Second space", string.Empty, 1000);
            var pool = new StoragePool(poolID, "Test pool", string.Empty, false, 2000, 1000, 3, 3);
            pool.SetSpaces(new List<StorageSpace> { firstSpace, secondSpace });

            var diskNumbersBySpaceID = new Dictionary<Guid, uint> { [firstID] = 11, [secondID] = 12 };
            var volumeDiskNumbers = new Dictionary<string, IReadOnlyList<uint>>
            {
                ["synthetic-volume-a"] = new uint[] { 11 },
                ["synthetic-volume-b"] = new uint[] { 11, 11 },
                ["synthetic-volume-c"] = new uint[] { 12 },
                ["spanning-volume"]    = new uint[] { 11, 12 },
                ["unrelated-volume"]   = new uint[] { 20 }
            };
            var catalog = new FixtureWindowsStorageVolumeCatalog();
            catalog.Capacities.Add("synthetic-volume-a", new FixtureWindowsStorageVolumeCatalog.VolumeCapacity(400UL, 300UL));
            catalog.Capacities.Add("synthetic-volume-b", new FixtureWindowsStorageVolumeCatalog.VolumeCapacity(200UL, 50UL));
            catalog.Capacities.Add("synthetic-volume-c", new FixtureWindowsStorageVolumeCatalog.VolumeCapacity(500UL, 125UL));

            // Act
            WindowsStorageSpaceVolumeReader.PopulateFromVolumeExtents(
                new[] { pool }, diskNumbersBySpaceID, volumeDiskNumbers, catalog);

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "synthetic-volume-a", "synthetic-volume-b", "synthetic-volume-c" }, catalog.CapacityQueries);
            Assert.AreEqual((ulong)600, firstSpace.MountedVolumeSizeBytes);
            Assert.AreEqual((ulong)350, firstSpace.MountedVolumeFreeBytes);
            Assert.AreEqual((ulong)250, firstSpace.MountedVolumeUsedBytes);
            Assert.AreEqual(2, firstSpace.MountedVolumeCount);
            Assert.AreEqual((ulong)500, secondSpace.MountedVolumeSizeBytes);
            Assert.AreEqual((ulong)125, secondSpace.MountedVolumeFreeBytes);
            Assert.AreEqual((ulong)375, secondSpace.MountedVolumeUsedBytes);
            Assert.AreEqual(1, secondSpace.MountedVolumeCount);
        }

        /// <summary>
        /// Verifies that a volume with more extents than fit in 4 KB is read completely.
        /// </summary>
        [TestMethod]
        public void VolumeExtentReaderRetriesAndValidatesLargeSyntheticTable()
        {
            // Arrange
            const int count = 200;
            int offset     = (int)Marshal.OffsetOf<VOLUME_DISK_EXTENTS_RAW>(nameof(VOLUME_DISK_EXTENTS_RAW.FirstExtent));
            int size       = Marshal.SizeOf<DISK_EXTENT_RAW>();
            int diskOffset = (int)Marshal.OffsetOf<DISK_EXTENT_RAW>(nameof(DISK_EXTENT_RAW.DiskNumber));
            int calls      = 0;

            // Act
            bool read = WindowsVolumeDiskExtentReader.TryReadResponse(buffer =>
            {
                ++calls;

                BitConverter.GetBytes((uint)count).CopyTo(buffer, 0);

                if (buffer.Length < offset + count * size)
                {
                    return new WindowsVolumeDiskExtentReader.IoctlResponse(false, sizeof(uint));
                }

                for (int i = 0; i < count; ++i)
                {
                    BitConverter.GetBytes((uint)9).CopyTo(buffer, offset + i * size + diskOffset);
                }

                return new WindowsVolumeDiskExtentReader.IoctlResponse(true, offset + count * size);
            }, out var extents);

            // Assert
            Assert.IsTrue(read);

            Assert.AreEqual(2, calls);
            Assert.AreEqual(count, extents.Count);

            Assert.IsTrue(extents.All(extent => extent.DiskNumber == 9));
        }

        /// <summary>
        /// Leaves volume capacity unavailable when two spaces claim one temporary disk number.
        /// </summary>
        [TestMethod]
        public void DoesNotAssignAmbiguousDiskNumber()
        {
            // Arrange
            var poolID = new Guid("00000000-0000-0000-0000-000000000011");
            var firstSpace = new StorageSpace(poolID, Guid.NewGuid(), "First", string.Empty, 1000);
            var secondSpace = new StorageSpace(poolID, Guid.NewGuid(), "Second", string.Empty, 1000);
            var pool = new StoragePool(poolID, "Test pool", string.Empty, false, 2000, 1000, 2, 2);
            pool.SetSpaces(new List<StorageSpace> { firstSpace, secondSpace });
            var catalog = new FixtureWindowsStorageVolumeCatalog();

            // Act
            WindowsStorageSpaceVolumeReader.PopulateFromVolumeExtents(
                new[] { pool },
                new Dictionary<Guid, uint> { [firstSpace.ID] = 11, [secondSpace.ID] = 11 },
                new Dictionary<string, IReadOnlyList<uint>> { ["synthetic-volume"] = new uint[] { 11 } },
                catalog);

            // Assert
            Assert.IsNull(firstSpace.MountedVolumeSizeBytes);
            Assert.IsNull(secondSpace.MountedVolumeSizeBytes);
            Assert.IsEmpty(catalog.CapacityQueries);
        }

        /// <summary>
        /// Verifies that validated disk identities link volumes to their Storage Spaces.
        /// Aliases count the same volume only once. Ambiguous disk mappings are ignored.
        /// </summary>
        [TestMethod]
        public void PopulateResolvesDescriptorsAndSkipsOpticalAndDuplicateVolumes()
        {
            // Arrange
            const string volumeFirst    = @"\\?\Volume{first}\";
            const string volumeAlias    = @"\\?\Volume{alias}\";
            const string volumeFallback = @"\\?\Volume{fallback}\";
            const string volumeMissing  = @"\\?\Volume{missing}\";
            const string volumeOptical  = @"\\?\Volume{optical}\";

            var poolID    = Guid.NewGuid();
            var first     = new StorageSpace(poolID, Guid.NewGuid(), "First space"   , string.Empty, 1000);
            var ambiguous = new StorageSpace(poolID, Guid.NewGuid(), "Ambiguous"     , string.Empty, 1000);
            var fallback  = new StorageSpace(poolID, Guid.NewGuid(), "Fallback space", string.Empty, 1000);
            var pool      = new StoragePool(poolID, "Fixture pool", string.Empty, false, 3000, 1000, 3, 3);
            pool.SetSpaces(new List<StorageSpace> { first, ambiguous, fallback });

            var catalog = new FixtureWindowsStorageVolumeCatalog();
            catalog.Disks.Add(new PnpDiskNode { DevicePath = "descriptor-fallback", DeviceInstanceID = "unexpected-prefix" });
            catalog.Disks.Add(CreateDiskInterface("ambiguous-old", ambiguous.ID));
            catalog.Disks.Add(CreateDiskInterface("first", first.ID));
            catalog.Disks.Add(CreateDiskInterface("ambiguous-new", ambiguous.ID));
            catalog.Disks.Add(CreateDiskInterface("sata-identity-mimic", fallback.ID));

            catalog.Volumes.AddRange(new[] { volumeOptical, volumeFirst, volumeAlias, volumeFallback, volumeMissing });
            catalog.DeviceNames.Add("Volume{first}", @"\Device\MockFirst");
            catalog.DeviceNames.Add("Volume{alias}", @"\Device\MockFirst");
            catalog.DeviceNames.Add("Volume{optical}", @"\Device\CdRom0");
            catalog.Capacities.Add(volumeFirst, new FixtureWindowsStorageVolumeCatalog.VolumeCapacity(800UL, 200UL));
            catalog.Capacities.Add(volumeAlias, new FixtureWindowsStorageVolumeCatalog.VolumeCapacity(800UL, 200UL));
            catalog.Capacities.Add(volumeFallback, new FixtureWindowsStorageVolumeCatalog.VolumeCapacity(900UL, 450UL));

            var io = new StorageProbeTestIoControl
            {
                StorageDeviceDescriptorSucceeds = true,
                StorageDeviceNumberSucceeds     = true,
            };

            var openedPaths = new List<string>();
            io.OpenDeviceHandler = path =>
            {
                openedPaths.Add(path);

                var spaceID = path.StartsWith("ambiguous-", StringComparison.Ordinal) ? ambiguous.ID
                    : path == "first" ? first.ID : fallback.ID;
                var diskNumber = path switch
                {
                    "first"               => 11u,
                    "ambiguous-old"       => 12u,
                    "ambiguous-new"       => 13u,
                    "descriptor-fallback" => 14u,
                    _                     => 15u,
                };
                io.StorageDeviceDescriptor = new StorageDeviceDescriptorInfo
                {
                    BusType      = path == "sata-identity-mimic" ? StorageBusType.Sata : StorageBusType.Spaces,
                    SerialNumber = spaceID.ToString("D"),
                };
                io.StorageDeviceNumber = new StorageDeviceNumberInfo { DeviceNumber = diskNumber };

                return path == volumeMissing.TrimEnd('\\') ? null : new SafeFileHandle(new IntPtr(1), false);
            };

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int count) =>
            {
                var diskNumber = io.LastOpenedPath == volumeFirst.TrimEnd('\\') ? 11u : 14u;
                count = WriteSingleExtent(response, diskNumber);

                return true;
            };

            // Act
            WindowsStorageSpaceVolumeReader.Populate(new[] { pool }, io, catalog);

            // Assert
            Assert.AreEqual(800UL, first.MountedVolumeSizeBytes);
            Assert.AreEqual(200UL, first.MountedVolumeFreeBytes);
            Assert.AreEqual(1, first.MountedVolumeCount);

            Assert.IsNull(ambiguous.MountedVolumeSizeBytes);

            Assert.AreEqual(900UL, fallback.MountedVolumeSizeBytes);
            Assert.AreEqual(450UL, fallback.MountedVolumeFreeBytes);
            Assert.AreEqual(1, catalog.SearchCount);
            Assert.AreEqual(1, catalog.CloseCount);

            CollectionAssert.AreEquivalent(new[] { volumeFirst, volumeFallback }, catalog.CapacityQueries);

            Assert.IsFalse(openedPaths.Contains(volumeAlias.TrimEnd('\\')));
            Assert.IsFalse(openedPaths.Contains(volumeOptical.TrimEnd('\\')));
            Assert.IsTrue(openedPaths.IndexOf("first") < openedPaths.IndexOf("descriptor-fallback"));
        }

        /// <summary>
        /// Verifies unavailable disk or volume enumeration leaves mounted capacity unknown.
        /// </summary>
        /// <param name="diskEnumerationFails">Whether disk inventory fails before a volume search can start.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void PopulateLeavesCapacityUnknownWhenEnumerationIsUnavailable(bool diskEnumerationFails)
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var space  = new StorageSpace(poolID, Guid.NewGuid(), "Fixture space", string.Empty, 1000);
            var pool   = new StoragePool(poolID, "Fixture pool", string.Empty, false, 2000, 1000, 3, 3);
            pool.SetSpaces(new List<StorageSpace> { space });

            var catalog = new FixtureWindowsStorageVolumeCatalog { FailDiskEnumeration = diskEnumerationFails };
            catalog.Disks.Add(CreateDiskInterface("available-space", space.ID));

            var io = new StorageProbeTestIoControl
            {
                StorageDeviceDescriptorSucceeds = true,
                StorageDeviceNumberSucceeds     = true,
                StorageDeviceDescriptor = new StorageDeviceDescriptorInfo { BusType = StorageBusType.Spaces, SerialNumber = space.ID.ToString("D") },
                StorageDeviceNumber     = new StorageDeviceNumberInfo { DeviceNumber = 11 },
            };

            // Act
            WindowsStorageSpaceVolumeReader.Populate(new[] { pool }, io, catalog);

            // Assert
            Assert.IsNull(space.MountedVolumeSizeBytes);
            Assert.IsEmpty(catalog.CapacityQueries);
            Assert.AreEqual(diskEnumerationFails ? 0 : 1, catalog.SearchCount);
            Assert.AreEqual(0, catalog.CloseCount);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a disk interface whose instance identifier names a requested storage space.
        /// </summary>
        /// <param name="path">The synthetic device path.</param>
        /// <param name="spaceID">The space identifier to place in the instance path.</param>
        /// <returns>A disk interface entry.</returns>
        private static PnpDiskNode CreateDiskInterface(string path, Guid spaceID)
        {
            return new PnpDiskNode { DevicePath = path, DeviceInstanceID = @"STORAGE\DISK\" + spaceID.ToString("D") };
        }

        /// <summary>
        /// Encodes a volume extent linking the volume to one synthetic disk number.
        /// </summary>
        /// <param name="response">The buffer returned by the synthetic extent query.</param>
        /// <param name="diskNumber">The disk number contained in the extent.</param>
        /// <returns>The number of response bytes.</returns>
        private static int WriteSingleExtent(byte[] response, uint diskNumber)
        {
            var offset     = (int)Marshal.OffsetOf<VOLUME_DISK_EXTENTS_RAW>(nameof(VOLUME_DISK_EXTENTS_RAW.FirstExtent));
            var diskOffset = (int)Marshal.OffsetOf<DISK_EXTENT_RAW>(nameof(DISK_EXTENT_RAW.DiskNumber));
            BitConverter.GetBytes(1u).CopyTo(response, 0);
            BitConverter.GetBytes(diskNumber).CopyTo(response, offset + diskOffset);

            return offset + Marshal.SizeOf<DISK_EXTENT_RAW>();
        }

        #endregion
    }
}
