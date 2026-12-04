// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Probes;

namespace BlackSharp.Hardware.Storage.Tests
{
    /// <summary>
    /// Verifies the behavior of storage device model.
    /// </summary>
    [TestClass]
    public sealed class StorageDeviceModelTests
    {
        #region Public

        /// <summary>
        /// Verifies that storage device defaults are safe and empty.
        /// </summary>
        [TestMethod]
        public void StorageDeviceDefaultsAreSafeAndEmpty()
        {
            // Arrange
            var device = new StorageDevice();

            // Act and assert
            Assert.AreEqual(string.Empty                     , device.DevicePath   );
            Assert.AreEqual(string.Empty                     , device.DisplayName  );
            Assert.AreEqual(StorageTransportKind.Unknown     , device.TransportKind);
            Assert.AreEqual(StorageBusType.Unknown           , device.BusType      );
            Assert.AreEqual(ProbeStrategy.GenericStorageProbe, device.ProbeStrategy);

            Assert.IsNotNull(device.Controller);
            Assert.IsNotNull(device.Usb);
            Assert.IsNotNull(device.Scsi);
            Assert.IsNotNull(device.Nvme);
            Assert.IsNotNull(device.Csmi);
            Assert.IsNotNull(device.ProbePlan);

            Assert.AreEqual(0, device.SmartAttributes.Count          );
            Assert.AreEqual(0, device.ProbeTrace.Count               );
            Assert.AreEqual(0, device.Partitions.Count               );
            Assert.AreEqual(0, device.PredictFailureVendorData.Length);

            Assert.IsNull(device.Temperature);
            Assert.IsNull(device.Health);
            Assert.IsNull(device.TotalPartitionFreeSpaceBytes);

            Assert.IsFalse(device.IsDynamicDisk);
            Assert.IsFalse(device.IsOtherOperatingSystemDisk);
        }

        /// <summary>
        /// Verifies that device equality and hash code use case insensitive stable identity.
        /// </summary>
        [TestMethod]
        public void DeviceEqualityAndHashCodeUseCaseInsensitiveStableIdentity()
        {
            // Arrange
            var left = new StorageDevice
            {
                DeviceInstanceID = "storage\\disk\\one",
                DisplayName      = "Left",
            };

            var right = new StorageDevice
            {
                DeviceInstanceID = "STORAGE\\DISK\\ONE",
                DisplayName      = "Right",
            };

            // Act and assert
            Assert.IsTrue(left.Equals(right));
            Assert.IsTrue(left == right);

            Assert.IsFalse(left != right);

            Assert.AreEqual(left.GetHashCode(), right.GetHashCode());

            Assert.IsFalse(left.Equals(null));
            Assert.IsFalse(left == null);

            Assert.IsTrue(left != null);

            Assert.IsFalse(new StorageDevice().Equals(new StorageDevice()));

            Assert.AreEqual(0, new StorageDevice().GetHashCode());
        }

        /// <summary>
        /// Verifies that partition aggregation sums known free space and tracks dynamic layout.
        /// </summary>
        [TestMethod]
        public void PartitionAggregationSumsKnownFreeSpaceAndTracksDynamicLayout()
        {
            // Arrange
            var device = new StorageDevice();

            device.Partitions.Add(new StoragePartitionInfo
            {
                PartitionNumber         = 1,
                AvailableFreeSpaceBytes = 10,
            });
            device.Partitions.Add(new StoragePartitionInfo
            {
                PartitionNumber         = 2,
                AvailableFreeSpaceBytes = null,
                IsDynamicDiskPartition  = true,
            });

            // Act
            device.Partitions.Add(new StoragePartitionInfo
            {
                PartitionNumber         = 3,
                AvailableFreeSpaceBytes = 15,
            });

            // Assert
            Assert.AreEqual((ulong)25, device.TotalPartitionFreeSpaceBytes);

            Assert.IsTrue(device.IsDynamicDisk);

            device.Partitions = null;

            Assert.IsNull(device.TotalPartitionFreeSpaceBytes);

            Assert.IsFalse(device.IsDynamicDisk);
        }

        /// <summary>
        /// Verifies that other operating system partitions suppress free space aggregation.
        /// </summary>
        [TestMethod]
        public void OtherOperatingSystemPartitionsSuppressFreeSpaceAggregation()
        {
            // Arrange
            var device = new StorageDevice();

            // Act
            device.Partitions.Add(new StoragePartitionInfo
            {
                PartitionNumber         = 1,
                AvailableFreeSpaceBytes = 100,
                MbrPartitionType        = 0x83,
            });

            // Assert
            Assert.IsTrue(device.Partitions[0].IsOtherOperatingSystemPartition);
            Assert.IsTrue(device.IsOtherOperatingSystemDisk);

            Assert.IsNull(device.TotalPartitionFreeSpaceBytes);

            device.Partitions[0].MbrPartitionType = null;
            device.Partitions[0].GptPartitionType =
                new Guid("0FC63DAF-8483-4772-8E79-3D69D8477DE4");

            Assert.IsTrue(device.Partitions[0].IsOtherOperatingSystemPartition);

            device.Partitions[0].GptPartitionType = Guid.NewGuid();

            Assert.IsFalse(device.Partitions[0].IsOtherOperatingSystemPartition);

            Assert.AreEqual((ulong)100, device.TotalPartitionFreeSpaceBytes);
        }

        /// <summary>
        /// Verifies that partition equality uses physical layout identity.
        /// </summary>
        [TestMethod]
        public void PartitionEqualityUsesPhysicalLayoutIdentity()
        {
            // Arrange
            var left = new StoragePartitionInfo
            {
                PartitionStyle  = DiskPartitionStyle.Gpt,
                StartingOffset  = 1024,
                PartitionLength = 2048,
                PartitionNumber = 1,
                DriveLetter     = 'C',
            };

            var right = new StoragePartitionInfo
            {
                PartitionStyle  = DiskPartitionStyle.Gpt,
                StartingOffset  = 1024,
                PartitionLength = 2048,
                PartitionNumber = 1,
                DriveLetter     = 'D',
            };

            // Act and assert
            Assert.IsTrue(left.Equals(right));
            Assert.IsTrue(left == right);

            Assert.AreEqual(left.GetHashCode(), right.GetHashCode());

            right.PartitionLength++;

            Assert.IsFalse(left.Equals(right));

            Assert.IsTrue(left != right);
        }

        /// <summary>
        /// Verifies that storage change arguments report all kinds and handle null collections.
        /// </summary>
        [TestMethod]
        public void StorageChangeArgumentsReportAllKindsAndHandleNullCollections()
        {
            // Arrange
            var args = new StorageDevicesChangedEventArgs();

            // Act and assert
            Assert.IsFalse(args.HasChanges);

            args.Added.Add(new StorageDevice());

            Assert.IsTrue(args.HasChanges);

            args.Added.Clear();

            args.Removed.Add(new StorageDevice());

            Assert.IsTrue(args.HasChanges);

            args.Removed.Clear();

            args.Updated.Add(new StorageDevice());

            Assert.IsTrue(args.HasChanges);

            args.Added   = null;
            args.Removed = null;
            args.Updated = null;

            Assert.IsFalse(args.HasChanges);

            Assert.IsNotNull(args.Current);
        }

        #endregion
    }
}
