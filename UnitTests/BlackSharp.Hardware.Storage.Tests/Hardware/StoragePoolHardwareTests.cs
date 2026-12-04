// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Provider;
using BlackSharp.Hardware.Storage.StorageSpaces;
using System.Globalization;

namespace BlackSharp.Hardware.Storage.Tests.Hardware
{
    /// <summary>
    /// Verifies that pool metadata becomes stable monitor hardware and numeric sensors.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class StoragePoolHardwareTests
    {
        #region Public

        /// <summary>
        /// Verifies the pool members, virtual disks, capacity sensors in bytes and repair progress sensors.
        /// </summary>
        [TestMethod]
        public void PoolExposesSpacesMembersAndRepairProgress()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var memberID = Guid.NewGuid();

            var disk = StorageTestData.CreateDevice(1);

            var pool = new StoragePool(poolID, "Demo pool", "Pool description", false, 2_000_000_000, 1_000_000_000, 3, 3);

            pool.SetMembers(new List<Guid> { memberID }, new List<StorageDevice> { disk },
                new Dictionary<Guid, StorageDevice> { [memberID] = disk });

            var first = new StorageSpace(poolID, Guid.NewGuid(), "Archive 12345", "Virtual disk",
                500_000_000, 100_000_000, 200_000_000);

            first.SetStatus(2, new List<uint> { 3, 4 });
            first.SetMountedVolumeCapacity(400_000_000, 300_000_000, 1);
            first.SetRepairProgress(new StorageRepairProgress(250, 1000));

            var second = new StorageSpace(poolID, Guid.NewGuid(), "Scratch", string.Empty, 250_000_000);

            second.SetStatus(3, new List<uint> { 7 });

            pool.SetSpaces(new List<StorageSpace> { first, second });

            // Act
            var hardware = new StoragePoolHardware(pool);

            // Assert
            Assert.AreEqual(HardwareType.Storage, hardware.HardwareType);
            Assert.AreEqual(2, hardware.SubHardware.Count);
            Assert.AreEqual("Archive 12345", hardware.SubHardware[0].Name);

            Assert.AreSame(disk, hardware.Snapshot.Members.Single());

            Assert.AreEqual(StorageSpacesHealthStatus.Warning, ((StorageSpaceHardware)hardware.SubHardware[0]).Snapshot.HealthStatus);
            Assert.AreEqual(25d, hardware.Sensors.Single(sensor => sensor.Name == "Repair progress").Value);
            Assert.AreEqual(25d, hardware.SubHardware[0].Sensors.Single(sensor => sensor.Name == "Repair progress").Value);

            AssertCapacity(hardware.Sensors, "Physical capacity"   , 2_000_000_000);
            AssertCapacity(hardware.Sensors, "Allocated capacity"  , 1_000_000_000);
            AssertCapacity(hardware.Sensors, "Unallocated capacity", 1_000_000_000);

            var firstSpaceSensors = hardware.SubHardware[0].Sensors;

            AssertCapacity(firstSpaceSensors, "Virtual capacity"            , 500_000_000);
            AssertCapacity(firstSpaceSensors, "Provisioned virtual capacity", 100_000_000);
            AssertCapacity(firstSpaceSensors, "Pool footprint"              , 200_000_000);
            AssertCapacity(firstSpaceSensors, "Mounted volume capacity"     , 400_000_000);
            AssertCapacity(firstSpaceSensors, "Mounted volume free"         , 300_000_000);
            AssertCapacity(firstSpaceSensors, "Mounted volume used"         , 100_000_000);

            Assert.IsFalse(hardware.SubHardware[1].Sensors.Any(sensor => sensor.Name == "Repair progress"));
            Assert.IsFalse(hardware.SubHardware[1].Sensors.Any(sensor => sensor.Name == "Mounted volume free"));

            Assert.AreEqual(disk.SerialNumber, hardware.State.Single(state => state.Name == "Detected member disks").Children.Single().Value);
            Assert.AreEqual("Degraded", ((StorageSpaceHardware)hardware.SubHardware[0]).State
                .Single(state => state.Name == "Operational statuses").Children.First().Value);
        }

        /// <summary>
        /// Verifies pool discovery beside physical disks and sensor refresh using the current disk enumeration.
        /// </summary>
        [TestMethod]
        public void ProviderDiscoversAndRefreshesPoolsFromExistingDisks()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();
            var disk = StorageTestData.CreateDevice(1);

            access.Disks.Add(disk);

            var poolID = Guid.NewGuid();

            access.Pools = new[]
            {
                new StoragePool(poolID, "Demo pool", string.Empty, false, 2_000_000_000, 1_000_000_000, 3, 3)
            };

            using var provider = new StorageHardwareProvider(access, new StorageHardwareProviderOptions
            {
                EnableHardwareChangeMonitoring = false,
                EnableStorageSpacesHardware    = true,
            });

            // Act
            var hardware = provider.DiscoverHardware();
            var pool = hardware.OfType<StoragePoolHardware>().Single();

            // Assert
            Assert.AreEqual(1, hardware.OfType<StorageHardware>().Count());
            Assert.AreEqual(1, access.GetDisksCount);
            Assert.AreSame(disk, access.LastPoolDisks.Single());
            AssertCapacity(pool.Sensors, "Allocated capacity", 1_000_000_000);

            access.Pools = new[]
            {
                new StoragePool(poolID, "Demo pool", string.Empty, false, 2_000_000_000, 1_500_000_000, 3, 3)
            };

            // Act
            provider.RefreshHardware(hardware);

            // Assert
            Assert.AreEqual(1, access.GetDisksCount);

            Assert.AreSame(disk, access.LastPoolDisks.Single());

            AssertCapacity(pool.Sensors, "Allocated capacity", 1_500_000_000);
        }

        /// <summary>
        /// Does not enumerate or expose Storage Spaces hardware unless explicitly enabled.
        /// </summary>
        [TestMethod]
        public void ProviderDoesNotEnumeratePoolsByDefault()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();
            access.Disks.Add(StorageTestData.CreateDevice(1));

            var options = new StorageHardwareProviderOptions();
            Assert.IsFalse(options.EnableStorageSpacesHardware);
            Assert.IsFalse(options.Clone().EnableStorageSpacesHardware);

            using var provider = new StorageHardwareProvider(access, options);

            // Act
            var hardware = provider.DiscoverHardware();

            provider.RefreshHardware(hardware);

            // Assert
            Assert.AreEqual(1, hardware.OfType<StorageHardware>().Count());

            Assert.IsFalse(hardware.OfType<StoragePoolHardware>().Any());

            Assert.IsNull(access.LastPoolDisks);
        }

        /// <summary>
        /// Verifies that an unavailable or partial pool snapshot does not remove known virtual disks.
        /// A complete snapshot updates retained disks and removes confirmed absences.
        /// </summary>
        [TestMethod]
        public void RefreshRetainsVirtualDisksUntilADecisiveSnapshotArrives()
        {
            // Arrange
            var poolID  = Guid.NewGuid();
            var spaceID = Guid.NewGuid();
            var first   = new StoragePool(poolID, "Demo pool", string.Empty, false, 2_000_000_000, 1_000_000_000, 3, 3);
            first.SetSpaces(new List<StorageSpace>
            {
                new StorageSpace(poolID, spaceID, "Primary space", string.Empty, 500_000_000),
                new StorageSpace(poolID, Guid.NewGuid(), "Secondary space", string.Empty, 300_000_000),
            });

            var partial = new StoragePool(poolID, "Demo pool", string.Empty, false, 2_000_000_000, 1_250_000_000, 3, 3);
            var final   = new StoragePool(poolID, "Demo pool", string.Empty, false, 2_000_000_000, 1_500_000_000, 3, 3);
            final.SetSpaces(new List<StorageSpace>
            {
                new StorageSpace(poolID, spaceID, "Primary space", string.Empty, 750_000_000),
            });

            var source = new QueuedPoolSnapshots();
            source.Snapshots.Enqueue(Array.Empty<StoragePool>());
            source.Snapshots.Enqueue(new[] { partial });
            source.Snapshots.Enqueue(new[] { final });

            var hardware = new StoragePoolHardware(first, source);
            var space    = (StorageSpaceHardware)hardware.SubHardware[0];

            // Act
            hardware.Refresh();
            var successWhenMissing = hardware.LastRefreshSucceeded;
            var missingPoolSensors = hardware.Sensors;
            var missingPoolSpaces  = hardware.SubHardware;

            hardware.Refresh();
            var successWhenPartial = hardware.LastRefreshSucceeded;
            var partialPoolSpaces  = hardware.SubHardware;
            var partialSpaceBytes  = space.Snapshot.SizeBytes;

            space.Refresh();

            // Assert
            Assert.IsFalse(successWhenMissing);
            Assert.IsEmpty(missingPoolSensors);
            Assert.HasCount(2, missingPoolSpaces);
            Assert.IsTrue(successWhenPartial);
            Assert.HasCount(2, partialPoolSpaces);
            Assert.AreSame(space, partialPoolSpaces[0]);
            Assert.AreEqual(500_000_000uL, partialSpaceBytes);
            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.AreSame(space, hardware.SubHardware.Single());
            Assert.AreEqual(750_000_000uL, space.Snapshot.SizeBytes);
            Assert.AreSame(final, hardware.Snapshot);
            Assert.IsEmpty(source.Snapshots);
        }

        /// <summary>
        /// Resolves pool and space labels from the active culture after sensor creation.
        /// </summary>
        [TestMethod]
        public void PoolAndSpaceLabelsFollowStorageCulture()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var pool = new StoragePool(poolID, "Test pool", string.Empty, false,
                2_000_000_000, 1_000_000_000, 3, 3);

            pool.SetMembers(new List<Guid>(), new List<StorageDevice>(),
                new Dictionary<Guid, StorageDevice>());

            var space = new StorageSpace(poolID, Guid.NewGuid(), "Test space", string.Empty, 1_000_000_000);

            space.SetStatus(2, new List<uint> { 3 });
            space.SetRepairProgress(new StorageRepairProgress(250, 1000));

            pool.SetSpaces(new List<StorageSpace> { space });

            var hardware = new StoragePoolHardware(pool);

            var spaceHardware = (StorageSpaceHardware)hardware.SubHardware.Single();

            try
            {
                // Act
                Storage.ResourceCulture = CultureInfo.GetCultureInfo("de-DE");

                // Assert
                Assert.AreEqual("Speicherpool", hardware.Model);
                Assert.AreEqual("Speicherplatz", spaceHardware.Model);

                Assert.IsTrue(hardware.Sensors.Any(sensor => sensor.Name == "Zugewiesene Kapazität"));
                Assert.IsTrue(spaceHardware.Sensors.Any(sensor => sensor.Name == "Reparaturfortschritt"));

                Assert.AreEqual("Erkannte Mitgliedsfestplatten", hardware.State
                    .Single(state => state.ID.EndsWith("Members", StringComparison.Ordinal)).Name);
                Assert.AreEqual("Beeinträchtigt", spaceHardware.State
                    .Single(state => state.ID.EndsWith("OperationalStatuses", StringComparison.Ordinal))
                    .Children.Single().Value);
            }
            finally
            {
                Storage.ResourceCulture = null;
            }
        }

        /// <summary>
        /// Verifies that pool metadata includes stable identifiers and omits absent descriptions.
        /// </summary>
        /// <param name="poolDescription">The selected pool description.</param>
        /// <param name="spaceDescription">The selected virtual disk description.</param>
        [TestMethod]
        [DataRow("Archive storage", "Photo volume")]
        [DataRow("", "")]
        public void PoolAndSpaceInformationRetainsIdentifiers(string poolDescription, string spaceDescription)
        {
            // Arrange
            var poolID  = Guid.NewGuid();
            var spaceID = Guid.NewGuid();
            var pool    = new StoragePool(poolID, "Archive", poolDescription, false, 1000, 400, 3, 3);

            pool.SetSpaces(new List<StorageSpace> { new StorageSpace(poolID, spaceID, "Photos", spaceDescription, 400) });

            var hardware = new StoragePoolHardware(pool);
            var space    = hardware.SubHardware.Single();

            // Act
            var poolInformation  = hardware.Information;
            var spaceInformation = space.Information;

            // Assert
            Assert.AreEqual("Archive", hardware.Name);
            Assert.AreEqual(poolDescription.Length > 0 ? 2 : 1, poolInformation.Count);
            Assert.AreEqual(spaceDescription.Length > 0 ? 3 : 2, spaceInformation.Count);
            Assert.AreEqual(poolID.ToString("D"), poolInformation.Single(info => info.ID.EndsWith("/PoolID", StringComparison.Ordinal)).RawValue);
            Assert.AreEqual(poolID.ToString("D"), spaceInformation.Single(info => info.ID.EndsWith("/PoolID", StringComparison.Ordinal)).RawValue);

            var identifier = spaceInformation.Single(info => info.ID.EndsWith("/SpaceID", StringComparison.Ordinal));

            Assert.AreEqual(spaceID.ToString("D"), identifier.RawValue);
            Assert.AreEqual(HardwareInformationKind.Identifier, identifier.InformationKind);
            Assert.AreEqual(poolDescription, poolInformation.SingleOrDefault(info => info.ID.EndsWith("/Description", StringComparison.Ordinal))?.Value ?? string.Empty);
            Assert.AreEqual(spaceDescription, spaceInformation.SingleOrDefault(info => info.ID.EndsWith("/Description", StringComparison.Ordinal))?.Value ?? string.Empty);
        }

        /// <summary>
        /// Verifies that mismatched pool or virtual disk snapshots leave the last data intact.
        /// </summary>
        [TestMethod]
        public void SnapshotUpdateRejectsDifferentStorageObject()
        {
            // Arrange
            var poolID    = Guid.NewGuid();
            var spaceID   = Guid.NewGuid();
            var otherID   = Guid.NewGuid();
            var pool      = new StoragePool(poolID , "Archive", string.Empty, false, 1000, 400, 3, 3);
            var otherPool = new StoragePool(otherID, "Other"  , string.Empty, false, 2000, 300, 3, 3);
            var space     = new StorageSpace(poolID, spaceID, "Photos", string.Empty, 400);

            pool.SetSpaces(new List<StorageSpace> { space });

            var hardware = new StoragePoolHardware(pool);
            var child    = (StorageSpaceHardware)hardware.SubHardware.Single();

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => hardware.ApplySnapshot(null));
            Assert.ThrowsExactly<ArgumentException>(() => hardware.ApplySnapshot(otherPool));
            Assert.ThrowsExactly<ArgumentNullException>(() => child.ApplySnapshot(null));
            Assert.ThrowsExactly<ArgumentException>(() => child.ApplySnapshot(new StorageSpace(otherID, spaceID, "Photos", string.Empty, 5)));
            Assert.ThrowsExactly<ArgumentException>(() => child.ApplySnapshot(new StorageSpace(poolID, otherID, "Photos", string.Empty, 5)));

            Assert.AreSame(pool, hardware.Snapshot);
            Assert.AreSame(space, child.Snapshot);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies the type, unit and value of a named capacity sensor.
        /// </summary>
        /// <param name="sensors">The sensors to search.</param>
        /// <param name="name">The expected sensor name.</param>
        /// <param name="bytes">The expected capacity in bytes.</param>
        private static void AssertCapacity(IReadOnlyList<ISensor> sensors, string name, double bytes)
        {
            var sensor = sensors.Single(item => item.Name == name);

            Assert.AreEqual(SensorType.Capacity, sensor.SensorType);
            Assert.AreEqual("B", sensor.Unit);
            Assert.AreEqual(bytes, sensor.Value);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies complete or partial Storage Spaces snapshots in discovery order.
        /// </summary>
        private sealed class QueuedPoolSnapshots : IStoragePoolSnapshotSource
        {
            #region Properties

            /// <summary>
            /// Gets the pending responses for simulated refresh requests.
            /// </summary>
            public Queue<IReadOnlyList<StoragePool>> Snapshots { get; } = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<StoragePool> ReadCurrentPools()
            {
                return Snapshots.Dequeue();
            }

            #endregion
        }

        #endregion
    }
}
