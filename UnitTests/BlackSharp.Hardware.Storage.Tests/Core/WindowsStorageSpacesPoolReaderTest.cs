// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.StorageSpaces;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies the observed Spaceport layout and reference-only member resolution.
    /// </summary>
    [TestClass]
    public partial class WindowsStorageSpacesPoolReaderTest
    {
        #region Public

        /// <summary>
        /// Verifies pool offsets, capacities, primordial flag and the healthy status pair.
        /// </summary>
        [TestMethod]
        public void ParsesPoolInformationAndVerifiedHealthyStatus()
        {
            // Arrange
            // Construct the fixed response shape observed on spaceport.sys 10.0.26100.4202.
            var ID = Guid.NewGuid();
            var bytes = new byte[0xBA8];

            PutUInt32(bytes, 0, 0xB10);
            PutUInt32(bytes, 4, (uint)bytes.Length);
            PutGuid(bytes, 8, ID);
            PutText(bytes, 0x18, "Test Pool");
            PutText(bytes, 0x218, "Test description");

            bytes[0xA18] = 1;

            PutUInt32(bytes, 0xA20, 3);
            PutUInt32(bytes, 0xA24, 3);
            PutUInt64(bytes, 0xA38, 2000);
            PutUInt64(bytes, 0xA40, 300);

            // Act
            bool parsed = WindowsStorageSpacesPoolReader.TryParsePoolInfo(bytes, bytes.Length, ID, out var pool);

            // Assert
            Assert.IsTrue(parsed);
            Assert.AreEqual(ID, pool.ID);
            Assert.AreEqual("Test Pool", pool.Name);
            Assert.AreEqual("Test description", pool.Description);

            Assert.IsTrue(pool.IsPrimordial);

            Assert.AreEqual((ulong)2000, pool.SizeBytes);
            Assert.AreEqual((ulong)300, pool.AllocatedBytes);
            Assert.AreEqual((ulong)1700, pool.FreeBytes);
            Assert.AreEqual(StorageSpacesHealthStatus.Healthy, pool.HealthStatus);
            Assert.AreEqual((uint)3, pool.RawStatusA20);
            Assert.AreEqual((uint)3, pool.RawStatusA24);
        }

        /// <summary>
        /// Verifies the warning pair and validation of an unexpected status combination.
        /// </summary>
        [TestMethod]
        public void MapsOnlyVerifiedWarningPair()
        {
            // Arrange
            var ID = Guid.NewGuid();
            var bytes = new byte[0xBA8];

            PutUInt32(bytes, 0, 0xB10);
            PutUInt32(bytes, 4, (uint)bytes.Length);
            PutGuid(bytes, 8, ID);
            PutText(bytes, 0x18, "Test Pool");
            PutUInt32(bytes, 0xA20, 2);
            PutUInt32(bytes, 0xA24, 2);

            // Act
            bool warningParsed = WindowsStorageSpacesPoolReader.TryParsePoolInfo(bytes, bytes.Length, ID, out var pool);

            // Assert
            Assert.IsTrue(warningParsed);
            Assert.AreEqual(StorageSpacesHealthStatus.Warning, pool.HealthStatus);

            PutUInt32(bytes, 0xA20, 1);
            PutUInt32(bytes, 0xA24, 1);

            // Act
            bool unhealthyParsed = WindowsStorageSpacesPoolReader.TryParsePoolInfo(bytes, bytes.Length, ID, out pool);

            // Assert
            Assert.IsTrue(unhealthyParsed);
            Assert.AreEqual(StorageSpacesHealthStatus.Unhealthy, pool.HealthStatus);

            PutUInt32(bytes, 0xA20, 2);
            PutUInt32(bytes, 0xA24, 3);

            // Act
            bool unknownParsed = WindowsStorageSpacesPoolReader.TryParsePoolInfo(bytes, bytes.Length, ID, out pool);

            // Assert
            Assert.IsTrue(unknownParsed);
            Assert.AreEqual(StorageSpacesHealthStatus.Unknown, pool.HealthStatus);
        }

        /// <summary>
        /// Verifies rejection of responses with invalid field offsets.
        /// </summary>
        [TestMethod]
        public void RejectsUnexpectedPoolLayoutAndTruncatedList()
        {
            // Arrange
            var ID = Guid.NewGuid();
            var bytes = new byte[0xBA8];

            PutUInt32(bytes, 0, 0xB10);
            PutUInt32(bytes, 4, (uint)bytes.Length);
            PutGuid(bytes, 8, ID);
            PutText(bytes, 0x18, "Test Pool");

            // Act
            bool truncated = WindowsStorageSpacesPoolReader.TryParsePoolInfo(bytes, 0xA40, ID, out _);
            bool differentID = WindowsStorageSpacesPoolReader.TryParsePoolInfo(bytes, bytes.Length, Guid.NewGuid(), out _);

            PutUInt32(bytes, 0, 0xB14);
            bool differentLayout = WindowsStorageSpacesPoolReader.TryParsePoolInfo(bytes, bytes.Length, ID, out _);

            var list = new byte[20];
            PutUInt32(list, 0, 2);
            bool truncatedList = WindowsStorageSpacesPoolReader.TryReadGuidList(list, list.Length, out _);

            // Assert
            Assert.IsFalse(truncated);
            Assert.IsFalse(differentID);
            Assert.IsFalse(differentLayout);
            Assert.IsFalse(truncatedList);
        }

        /// <summary>
        /// Matches only a unique object from the caller's list and preserves its reference identity.
        /// </summary>
        [TestMethod]
        public void ResolvesOnlyUniqueExistingDiskReferences()
        {
            // Arrange
            var member = new StorageDevice { SerialNumber = " SOME-SERIAL-0001 " };
            var other = new StorageDevice { SerialNumber = "OTHER" };
            var disks = new[] { other, member };

            // Act
            var matched = WindowsStorageSpacesPoolReader.FindUniqueDiskBySerial(disks, "SOME-SERIAL-0001");
            var ambiguous = WindowsStorageSpacesPoolReader.FindUniqueDiskBySerial(
                new[] { member, new StorageDevice { SerialNumber = member.SerialNumber } }, "SOME-SERIAL-0001");

            // Assert
            Assert.AreSame(member, matched);
            Assert.IsNull(ambiguous);
        }

        /// <summary>
        /// Reads a terminated serial through the offset table and rejects a different member ID.
        /// </summary>
        [TestMethod]
        public void ReadsOffsetTableSerialFromDriverDiskInformation()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var diskID = Guid.NewGuid();
            var bytes = new byte[0xD30];

            PutUInt32(bytes, 0, 0xC30);
            PutUInt32(bytes, 4, (uint)bytes.Length);
            PutGuid(bytes, 8, poolID);
            PutGuid(bytes, 24, diskID);
            PutUInt32(bytes, 0xA3C, 0xBFC);
            PutText(bytes, 0xBFC, "SYNTHETIC-SERIAL-01");

            // Act
            bool parsed = WindowsStorageSpacesPoolReader.TryParseDiskSerials(bytes, bytes.Length, poolID, diskID, out var serials);
            bool differentID = WindowsStorageSpacesPoolReader.TryParseDiskSerials(bytes, bytes.Length, poolID, Guid.NewGuid(), out _);

            // Assert
            Assert.IsTrue(parsed);
            CollectionAssert.AreEqual(new[] { "SYNTHETIC-SERIAL-01" }, serials);
            Assert.IsFalse(differentID);
        }

        /// <summary>
        /// Reads an ATA serial moved by preceding variable-length strings in the offset table.
        /// </summary>
        [TestMethod]
        public void ReadsAtaSerialThroughOffsetTable()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var diskID = Guid.NewGuid();
            var bytes = CreateDiskInfo(poolID, diskID, 0xD30,
                new DiskInfoString(0xA30, 0xBA0, "ATA"),
                new DiskInfoString(0xA34, 0xBA8, "WDC WD40EFZX-68A"),
                new DiskInfoString(0xA38, 0xBCA, "0B81"),
                new DiskInfoString(0xA3C, 0xBD4, "SYN-ATA-0001"),
                new DiskInfoString(0xA7C, 0xBF4, "Integrated : Bus 13 : Device 0 : Function 0 : Adapter 0 : Port 0 : Target 10 : LUN 0"));

            // Act
            bool parsed = WindowsStorageSpacesPoolReader.TryParseDiskSerials(
                bytes, bytes.Length, poolID, diskID, out var serials);
            bool wrongDisk = WindowsStorageSpacesPoolReader.TryParseDiskSerials(
                bytes, bytes.Length, poolID, Guid.NewGuid(), out _);

            // Assert
            Assert.IsTrue(parsed);
            CollectionAssert.AreEqual(new[] { "SYN-ATA-0001" }, serials);
            Assert.IsFalse(wrongDisk);
        }

        /// <summary>
        /// Verifies that the trimmed NVMe serial is preferred. Both serial candidates are retained.
        /// </summary>
        [TestMethod]
        public void PrefersTrimmedNvmeSerial()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var diskID = Guid.NewGuid();
            var bytes = CreateDiskInfo(poolID, diskID, 0xD98,
                new DiskInfoString(0xA34, 0xBA0, "WD_BLACK SN770 1TB"),
                new DiskInfoString(0xA38, 0xBC6, "731100WD"),
                new DiskInfoString(0xA3C, 0xBD8, "0000_0000_0000_0001_0000_0000_0000_0000."),
                new DiskInfoString(0xA40, 0xC2A, "0000AB000000        _0000"),
                new DiskInfoString(0xA44, 0xC5E, "0000AB000000"));
            var nvme = new StorageDevice { SerialNumber = "0000AB000000" };

            // Act
            bool parsed = WindowsStorageSpacesPoolReader.TryParseDiskSerials(
                bytes, bytes.Length, poolID, diskID, out var serials);

            // Assert
            Assert.IsTrue(parsed);
            CollectionAssert.AreEqual(
                new[] { "0000AB000000", "0000_0000_0000_0001_0000_0000_0000_0000." }, serials);
            Assert.AreSame(nvme, WindowsStorageSpacesPoolReader.FindUniqueDiskBySerial(new[] { nvme }, serials[0]));
        }

        /// <summary>
        /// Rejects missing, invalid and unterminated serial offsets in a Spaceport response.
        /// </summary>
        [TestMethod]
        public void RejectsSerialOutsideResponse()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var diskID = Guid.NewGuid();
            var noSerial = CreateDiskInfo(poolID, diskID, 0xCDC, new DiskInfoString(0xA30, 0xBA0, "Msft"));
            var outside = CreateDiskInfo(poolID, diskID, 0xCDC, new DiskInfoString(0xA3C, 0xBD4, "SYNTHETIC-SERIAL-02"));
            PutUInt32(outside, 0xA3C, 0xCDC);
            var fixedFields = CreateDiskInfo(poolID, diskID, 0xCDC, new DiskInfoString(0xA3C, 0xBD4, "SYNTHETIC-SERIAL-02"));
            PutUInt32(fixedFields, 0xA3C, 0x18);
            var unterminated = CreateDiskInfo(poolID, diskID, 0xC30, new DiskInfoString(0xA3C, 0xC20, "12345678"));

            // Act
            bool parsedWithoutSerial = WindowsStorageSpacesPoolReader.TryParseDiskSerials(
                noSerial, noSerial.Length, poolID, diskID, out _);
            bool parsedOutside = WindowsStorageSpacesPoolReader.TryParseDiskSerials(
                outside, outside.Length, poolID, diskID, out _);
            bool parsedFixedFields = WindowsStorageSpacesPoolReader.TryParseDiskSerials(
                fixedFields, fixedFields.Length, poolID, diskID, out _);
            bool parsedUnterminated = WindowsStorageSpacesPoolReader.TryParseDiskSerials(
                unterminated, unterminated.Length, poolID, diskID, out _);

            // Assert
            Assert.IsFalse(parsedWithoutSerial);
            Assert.IsFalse(parsedOutside);
            Assert.IsFalse(parsedFixedFields);
            Assert.IsFalse(parsedUnterminated);
        }

        /// <summary>
        /// Preserves two distinct storage spaces under the same pool and validates their GUIDs.
        /// </summary>
        [TestMethod]
        public void ParsesMultipleStorageSpacesForOnePool()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var spaceIDs = new[] { Guid.NewGuid(), Guid.NewGuid() };
            var list = new byte[4 + spaceIDs.Length * 16];

            PutUInt32(list, 0, (uint)spaceIDs.Length);

            for (int i = 0; i < spaceIDs.Length; ++i)
            {
                PutGuid(list, 4 + i * 16, spaceIDs[i]);
            }

            // Act
            bool listParsed = WindowsStorageSpacesPoolReader.TryReadGuidList(list, list.Length, out var parsedIDs);

            // Assert
            Assert.IsTrue(listParsed);

            var spaces = new List<StorageSpace>();

            for (int i = 0; i < parsedIDs.Count; ++i)
            {
                // Arrange
                // The fixed 0xBD8-byte structure can be followed by variable data.
                var bytes = new byte[0x10D8];
                PutUInt32(bytes, 0, 0xBD8);
                PutUInt32(bytes, 4, (uint)bytes.Length);
                PutGuid(bytes, 8, poolID);
                PutGuid(bytes, 0x18, parsedIDs[i]);
                PutText(bytes, 0x28, $"Test Space {i + 1} 12345");
                PutText(bytes, 0x228, "Test description");
                PutUInt64(bytes, 0xA68, (ulong)(i + 1) * 1000);
                PutUInt64(bytes, 0xA70, (ulong)(i + 1) *  100);
                PutUInt64(bytes, 0xA78, (ulong)(i + 1) *  200);
                PutUInt32(bytes, 0xA34, i == 0 ? 3U : 2U);
                PutUInt32(bytes, 0xA38, i == 0 ? 7U : 3U);

                if (i == 1)
                {
                    PutUInt32(bytes, 0xA3C, 4);
                }

                // Act
                bool parsed = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(bytes, bytes.Length,
                    poolID, parsedIDs[i], out var space);
                bool differentID = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(bytes, bytes.Length,
                    poolID, Guid.NewGuid(), out _);
                bool truncated = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(bytes, 0xBD7,
                    poolID, parsedIDs[i], out _);

                // Assert
                Assert.IsTrue(parsed);
                Assert.IsFalse(differentID);
                Assert.IsFalse(truncated);
                spaces.Add(space);
            }

            // Act
            var pool = new StoragePool(poolID, "Test Pool", string.Empty, false, 5000, 3000, 3, 3);
            pool.SetSpaces(spaces);

            // Assert
            Assert.IsTrue(pool.SpaceInformationAvailable);

            Assert.AreEqual(2, pool.Spaces.Count);
            Assert.AreEqual(spaceIDs[0], pool.Spaces[0].ID);
            Assert.AreEqual(spaceIDs[1], pool.Spaces[1].ID);
            Assert.AreEqual(poolID, pool.Spaces[0].PoolID);
            Assert.AreEqual("Test Space 2 12345", pool.Spaces[1].Name);
            Assert.AreEqual("Test description", pool.Spaces[1].Description);
            Assert.AreEqual((ulong)2000, pool.Spaces[1].SizeBytes);
            Assert.AreEqual((ulong) 200, pool.Spaces[1].AllocatedBytes);
            Assert.AreEqual((ulong) 400, pool.Spaces[1].FootprintOnPoolBytes);
            Assert.AreEqual(StorageSpacesHealthStatus.Warning, pool.Spaces[1].HealthStatus);

            CollectionAssert.AreEqual(new[] { StorageSpaceOperationalStatus.Degraded,
                StorageSpaceOperationalStatus.Incomplete }, pool.Spaces[1].OperationalStatus.ToArray());
        }

        /// <summary>
        /// Verifies the health and operational code mappings. The results retain their source order.
        /// </summary>
        [TestMethod]
        public void ParsesSpaceHealthAndOperationalStatus()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var spaceID = Guid.NewGuid();
            var degraded = CreateSpaceInfo(poolID, spaceID, 2, 3, 4, 5);
            var healthy = CreateSpaceInfo(poolID, spaceID, 3, 7);
            var detached = CreateSpaceInfo(poolID, spaceID, 1, 1);
            var unknown = CreateSpaceInfo(poolID, spaceID, 9, 9);
            var bounded = CreateSpaceInfo(poolID, spaceID, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3);
            PutUInt32(bounded, 0xA60, 5);
            var truncated = CreateSpaceInfo(poolID, spaceID, 2, 3);
            PutUInt32(truncated, 4, 0x1100000);

            // Act
            bool degradedParsed = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(
                degraded, degraded.Length, poolID, spaceID, out var degradedSpace);
            bool healthyParsed = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(
                healthy, healthy.Length, poolID, spaceID, out var healthySpace);
            bool detachedParsed = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(
                detached, detached.Length, poolID, spaceID, out var detachedSpace);
            bool unknownParsed = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(
                unknown, unknown.Length, poolID, spaceID, out var unknownSpace);
            bool boundedParsed = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(
                bounded, bounded.Length, poolID, spaceID, out var boundedSpace);
            bool truncatedParsed = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(
                truncated, truncated.Length, poolID, spaceID, true, out var truncatedSpace);

            // Assert
            Assert.IsTrue(degradedParsed);
            Assert.AreEqual(StorageSpacesHealthStatus.Warning, degradedSpace.HealthStatus);
            CollectionAssert.AreEqual(new[] { StorageSpaceOperationalStatus.Degraded,
                StorageSpaceOperationalStatus.Incomplete, StorageSpaceOperationalStatus.InService },
                degradedSpace.OperationalStatus.ToArray());

            Assert.IsTrue(healthyParsed);
            Assert.AreEqual(StorageSpacesHealthStatus.Healthy, healthySpace.HealthStatus);
            CollectionAssert.AreEqual(new[] { StorageSpaceOperationalStatus.OK }, healthySpace.OperationalStatus.ToArray());

            Assert.IsTrue(detachedParsed);
            Assert.AreEqual(StorageSpacesHealthStatus.Unhealthy, detachedSpace.HealthStatus);
            CollectionAssert.AreEqual(new[] { StorageSpaceOperationalStatus.Detached }, detachedSpace.OperationalStatus.ToArray());

            Assert.IsTrue(unknownParsed);
            Assert.AreEqual(StorageSpacesHealthStatus.Unknown, unknownSpace.HealthStatus);
            CollectionAssert.AreEqual(new[] { StorageSpaceOperationalStatus.Unknown }, unknownSpace.OperationalStatus.ToArray());

            Assert.IsTrue(boundedParsed);
            Assert.AreEqual(10, boundedSpace.OperationalStatus.Count);

            Assert.IsTrue(truncatedParsed);
            Assert.AreEqual(StorageSpacesHealthStatus.Warning, truncatedSpace.HealthStatus);
            CollectionAssert.AreEqual(new[] { StorageSpaceOperationalStatus.Degraded },
                truncatedSpace.OperationalStatus.ToArray());
        }

        /// <summary>
        /// Reads distinct physical disk GUIDs from space extents and keeps existing disk references.
        /// </summary>
        [TestMethod]
        public void ParsesSpaceExtentDisksWithoutCreatingDiskObjects()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var spaceID = Guid.NewGuid();
            var firstID = Guid.NewGuid();
            var secondID = Guid.NewGuid();
            var bytes = new byte[0xD00];

            PutUInt32(bytes, 0, 0xBD8);
            PutUInt32(bytes, 4, (uint)bytes.Length);
            PutGuid(bytes, 8, poolID);
            PutGuid(bytes, 0x18, spaceID);
            PutText(bytes, 0x28, "Space with extents");
            PutUInt32(bytes, 0xB30, 3);
            PutGuid(bytes, 0xB48 + 0x64, firstID);
            PutGuid(bytes, 0xB48 + 0x90 + 0x64, secondID);
            PutGuid(bytes, 0xB48 + 2 * 0x90 + 0x64, firstID);

            // Act
            bool parsed = WindowsStorageSpacesPoolReader.TryParseSpaceExtents(bytes, bytes.Length,
                poolID, spaceID, out uint count, out var diskIDs);

            // Assert
            Assert.IsTrue(parsed);
            Assert.AreEqual((uint)3, count);
            CollectionAssert.AreEqual(new[] { firstID, secondID }, diskIDs);

            // The declared count must fit in the actual response, even when a large buffer exists.
            PutUInt32(bytes, 0xB30, 5);
            Assert.IsFalse(WindowsStorageSpacesPoolReader.TryParseSpaceExtents(bytes, bytes.Length,
                poolID, spaceID, out _, out _));
        }

        /// <summary>
        /// Keeps fixed space metadata when a large extent array yields ERROR_MORE_DATA.
        /// </summary>
        [TestMethod]
        public void ParsesFixedFieldsOfTruncatedSpaceInformation()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var spaceID = Guid.NewGuid();
            var bytes = new byte[0xBD8];

            PutUInt32(bytes, 0, 0xBD8);
            PutUInt32(bytes, 4, 0x1100000);
            PutGuid(bytes, 8, poolID);
            PutGuid(bytes, 0x18, spaceID);
            PutText(bytes, 0x28, "Synthetic space");
            PutUInt64(bytes, 0xA68, 20_000_000_000_000);
            PutUInt32(bytes, 0xA34, 2);
            PutUInt32(bytes, 0xA38, 3);
            PutUInt32(bytes, 0xB30, 123_500);

            // Act
            bool complete = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(bytes, bytes.Length,
                poolID, spaceID, out _);
            bool fixedFields = WindowsStorageSpacesPoolReader.TryParseSpaceInfo(bytes, bytes.Length,
                poolID, spaceID, true, out var space);

            // Assert
            Assert.IsFalse(complete);
            Assert.IsTrue(fixedFields);
            Assert.AreEqual("Synthetic space", space.Name);
            Assert.AreEqual((ulong)20_000_000_000_000, space.SizeBytes);
            Assert.AreEqual(StorageSpacesHealthStatus.Warning, space.HealthStatus);
            Assert.AreEqual(StorageSpaceOperationalStatus.Degraded, space.OperationalStatus.Single());

            Assert.IsFalse(WindowsStorageSpacesPoolReader.TryParseSpaceExtents(bytes, bytes.Length,
                poolID, spaceID, out _, out _));
        }

        /// <summary>
        /// Parses a complete multi-megabyte table and deduplicates disk identifiers.
        /// </summary>
        [TestMethod]
        public void ParsesLargeCompleteSpaceExtentTable()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var spaceID = Guid.NewGuid();
            var diskID = Guid.NewGuid();

            const int count = 50_000;
            var bytes = new byte[0xB48 + count * 0x90];

            PutUInt32(bytes, 0, 0xBD8);
            PutUInt32(bytes, 4, (uint)bytes.Length);
            PutGuid(bytes, 8, poolID);
            PutGuid(bytes, 0x18, spaceID);
            PutUInt32(bytes, 0xB30, count);

            for (int i = 0; i < count; ++i)
            {
                PutGuid(bytes, 0xB48 + i * 0x90 + 0x64, diskID);
            }

            // Act
            bool parsed = WindowsStorageSpacesPoolReader.TryParseSpaceExtents(bytes, bytes.Length,
                poolID, spaceID, out uint parsedCount, out var IDs);

            // Assert
            Assert.IsTrue(parsed);
            Assert.AreEqual((uint)count, parsedCount);
            CollectionAssert.AreEqual(new[] { diskID }, IDs);
        }

        /// <summary>
        /// Accepts only a running repair task with the observed type and consistent byte counters.
        /// </summary>
        [TestMethod]
        public void ParsesOnlyRunningRepairProgress()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var taskID = Guid.NewGuid();
            var bytes = new byte[0x270];

            PutUInt32(bytes, 0, 0x270);
            PutUInt32(bytes, 4, 0x270);
            PutGuid(bytes, 8, poolID);
            PutGuid(bytes, 0x18, taskID);
            PutUInt32(bytes, 0x23C, 5);
            PutUInt32(bytes, 0x240, 2);
            PutUInt32(bytes, 0x248, 37);
            PutUInt64(bytes, 0x250, 370);
            PutUInt64(bytes, 0x258, 1000);

            // Act
            bool parsed = WindowsStorageSpacesPoolReader.TryParseRepairTaskInfo(bytes, bytes.Length, poolID, taskID, out var progress);

            // Assert
            Assert.IsTrue(parsed);
            Assert.AreEqual((ulong)370, progress.ProcessedBytes);
            Assert.AreEqual((ulong)1000, progress.TotalBytes);
            Assert.AreEqual(37.0, progress.PercentComplete);

            Assert.IsFalse(WindowsStorageSpacesPoolReader.TryParseRepairTaskInfo(bytes, bytes.Length, poolID, Guid.NewGuid(), out _));

            PutUInt32(bytes, 0x240, 1);
            Assert.IsFalse(WindowsStorageSpacesPoolReader.TryParseRepairTaskInfo(bytes, bytes.Length, poolID, taskID, out _));

            PutUInt32(bytes, 0x240, 2);
            PutUInt32(bytes, 0x23C, 4);
            Assert.IsFalse(WindowsStorageSpacesPoolReader.TryParseRepairTaskInfo(bytes, bytes.Length, poolID, taskID, out _));

            PutUInt32(bytes, 0x23C, 5);
            PutUInt64(bytes, 0x250, 1001);
            Assert.IsFalse(WindowsStorageSpacesPoolReader.TryParseRepairTaskInfo(bytes, bytes.Length, poolID, taskID, out _));
        }

        /// <summary>
        /// Aggregates repair bytes across spaces and returns null when no repair task is running.
        /// </summary>
        [TestMethod]
        public void AggregatesPoolRepairProgressOnlyFromActiveSpaces()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var pool = new StoragePool(poolID, "Test Pool", string.Empty, false, 5000, 3000, 3, 3);

            // Assert
            Assert.IsNull(pool.RepairProgressPercent);

            var first  = new StorageSpace(poolID, Guid.NewGuid(), "First" , string.Empty, 1000);
            var second = new StorageSpace(poolID, Guid.NewGuid(), "Second", string.Empty, 3000);
            var idle   = new StorageSpace(poolID, Guid.NewGuid(), "Idle"  , string.Empty, 1000);

            first .SetRepairProgress(new StorageRepairProgress( 250, 1000));
            second.SetRepairProgress(new StorageRepairProgress(2250, 3000));

            // Act
            pool.SetSpaces(new List<StorageSpace> { first, second, idle });

            // Assert
            Assert.AreEqual(62.5, pool.RepairProgressPercent);
            Assert.IsNull(idle.RepairProgress);
            Assert.AreEqual(100.0 / 3, new StorageRepairProgress(1, 3).PercentComplete, 0.000001);
        }

        #endregion

        #region Private

        /// <summary>
        /// Builds fixed space metadata with raw health and operational codes.
        /// </summary>
        /// <param name="poolID">The containing pool identifier.</param>
        /// <param name="spaceID">The virtual disk identifier.</param>
        /// <param name="health">The raw health code.</param>
        /// <param name="operationalStatus">The raw operational codes.</param>
        /// <returns>A synthetic Spaceport response.</returns>
        private static byte[] CreateSpaceInfo(Guid poolID, Guid spaceID, uint health, params uint[] operationalStatus)
        {
            var bytes = new byte[0xBD8];
            PutUInt32(bytes, 0, 0xBD8);
            PutUInt32(bytes, 4, (uint)bytes.Length);
            PutGuid(bytes, 8, poolID);
            PutGuid(bytes, 0x18, spaceID);
            PutText(bytes, 0x28, "Test Space");
            PutUInt32(bytes, 0xA34, health);

            for (int i = 0; i < operationalStatus.Length; ++i)
            {
                PutUInt32(bytes, 0xA38 + i * 4, operationalStatus[i]);
            }

            return bytes;
        }

        /// <summary>
        /// Builds packed disk metadata with offset-table strings.
        /// </summary>
        /// <param name="poolID">The containing pool identifier.</param>
        /// <param name="diskID">The member disk identifier.</param>
        /// <param name="length">The response length.</param>
        /// <param name="strings">Offset fields and their terminated strings.</param>
        /// <returns>A synthetic Spaceport response.</returns>
        private static byte[] CreateDiskInfo(Guid poolID, Guid diskID, int length,
            params DiskInfoString[] strings)
        {
            var bytes = new byte[length];
            PutUInt32(bytes, 0, 0xC30);
            PutUInt32(bytes, 4, (uint)length);
            PutGuid(bytes, 8, poolID);
            PutGuid(bytes, 24, diskID);

            // Write each offset field followed by the text at that location.
            foreach (var field in strings)
            {
                PutUInt32(bytes, field.Field, (uint)field.Offset);
                PutText(bytes, field.Offset, field.Text);
            }

            return bytes;
        }

        /// <summary>
        /// Writes a GUID into a synthetic Spaceport response.
        /// </summary>
        /// <param name="bytes">The response buffer.</param>
        /// <param name="offset">The field offset.</param>
        /// <param name="value">The GUID to write.</param>
        private static void PutGuid(byte[] bytes, int offset, Guid value) => value.ToByteArray().CopyTo(bytes, offset);

        /// <summary>
        /// Writes a 32-bit value into a synthetic Spaceport response.
        /// </summary>
        /// <param name="bytes">The response buffer.</param>
        /// <param name="offset">The field offset.</param>
        /// <param name="value">The value to write.</param>
        private static void PutUInt32(byte[] bytes, int offset, uint value) => BitConverter.GetBytes(value).CopyTo(bytes, offset);

        /// <summary>
        /// Writes a 64-bit value into a synthetic Spaceport response.
        /// </summary>
        /// <param name="bytes">The response buffer.</param>
        /// <param name="offset">The field offset.</param>
        /// <param name="value">The value to write.</param>
        private static void PutUInt64(byte[] bytes, int offset, ulong value) => BitConverter.GetBytes(value).CopyTo(bytes, offset);

        /// <summary>
        /// Writes UTF-16 text into a synthetic Spaceport response.
        /// </summary>
        /// <param name="bytes">The response buffer.</param>
        /// <param name="offset">The field offset.</param>
        /// <param name="value">The text to write.</param>
        private static void PutText(byte[] bytes, int offset, string value) => Encoding.Unicode.GetBytes(value).CopyTo(bytes, offset);

        #endregion

        #region Nested Types

        /// <summary>
        /// Describes a string in a packed disk response.
        /// </summary>
        private readonly struct DiskInfoString
        {
            #region Constructor

            /// <summary>
            /// Initializes a value that describes a string in a packed disk response.
            /// </summary>
            /// <param name="field">The byte offset of the pointer field.</param>
            /// <param name="offset">The byte offset of the string.</param>
            /// <param name="text">The text to write.</param>
            public DiskInfoString(int field, int offset, string text)
            {
                Field  = field;
                Offset = offset;
                Text   = text;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the byte offset of the pointer field.
            /// </summary>
            public int Field { get; }

            /// <summary>
            /// Gets the byte offset of the string.
            /// </summary>
            public int Offset { get; }

            /// <summary>
            /// Gets the text to write.
            /// </summary>
            public string Text { get; }

            #endregion
        }

        #endregion
    }
}
