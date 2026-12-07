// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Provider;
using System.Globalization;

namespace BlackSharp.Hardware.Storage.Tests.Hardware
{
    /// <summary>
    /// Verifies the disk used-space sensor with synthetic partition snapshots.
    /// </summary>
    [TestClass]
    public sealed class StorageUsedSpaceSensorTests
    {
        #region Public

        /// <summary>
        /// Verifies that the sensor weights measurable volumes by their size.
        /// Unmounted partitions and unknown readings do not enter the calculation.
        /// </summary>
        [TestMethod]
        public void Constructor_WeightsMeasurableVolumesByCapacity()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();

            device.Partitions =
            [
                CreatePartition("first"     , 100, 50  ),
                CreatePartition("second"    , 300, 30  ),
                CreatePartition("unknown"   , 500, null),
                CreatePartition(string.Empty, 600, 0   ),
            ];

            // Act
            var hardware = new StorageHardware(device, new FakeStorageDeviceAccess(), null);
            var sensor   = FindUsedSpaceSensor(hardware);

            // Assert
            Assert.IsNotNull(sensor);

            Assert.AreEqual(SensorType.Load, sensor.SensorType);
            Assert.AreEqual("%", sensor.Unit);
            Assert.AreEqual(80d, sensor.Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that ambiguous or invalid volumes do not produce a used-space reading.
        /// </summary>
        [TestMethod]
        public void Constructor_NoMeasurableVolumeDoesNotPublishUsedSpace()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();

            var shared           = CreatePartition("shared" , 100, 50);
            var dynamicPartition = CreatePartition("dynamic", 100, 50);
            var service          = CreatePartition("service", 100, 50);

            shared          .HasSharedVolumeExtents = true;
            dynamicPartition.IsDynamicDiskPartition = true;
            service         .IsServicePartition     = true;

            device.Partitions =
            [
                shared,
                dynamicPartition,
                service,
                CreatePartition("duplicate", 100,  50),
                CreatePartition("duplicate", 100,  25),
                CreatePartition("overflow",  100, 101),
                CreatePartition("empty",       0,   0),
                CreatePartition("negative",   -1,   0),
            ];

            // Act
            var hardware = new StorageHardware(device, new FakeStorageDeviceAccess(), null);

            // Assert
            Assert.IsNull(FindUsedSpaceSensor(hardware));
        }

        /// <summary>
        /// Verifies that a foreign operating system partition suppresses the disk's used-space reading.
        /// </summary>
        [TestMethod]
        public void Constructor_ForeignPartitionSuppressesUsedSpaceForWholeDisk()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();

            device.Partitions =
            [
                CreatePartition("volume", 100, 30),
                new StoragePartitionInfo { PartitionLength = 100, MbrPartitionType = 0x83 },
            ];

            // Act
            var hardware = new StorageHardware(device, new FakeStorageDeviceAccess(), null);

            // Assert
            Assert.IsTrue(device.IsOtherOperatingSystemDisk);
            Assert.IsNull(FindUsedSpaceSensor(hardware));
        }

        /// <summary>
        /// Verifies that the sensor publishes the expected used-space reading for a given available capacity.
        /// </summary>
        /// <param name="availableBytes">The available capacity in bytes.</param>
        /// <param name="expectedPercentage">The expected used-space reading in percent.</param>
        [TestMethod]
        [DataRow(100, 0d)]
        [DataRow(0, 100d)]
        public void Constructor_PublishesMeasuredLimits(int availableBytes, double expectedPercentage)
        {
            // Arrange
            var device = StorageTestData.CreateDevice();
            device.Partitions = [CreatePartition("volume", 100, (ulong)availableBytes)];

            // Act
            var hardware = new StorageHardware(device, new FakeStorageDeviceAccess(), null);
            var sensor   = FindUsedSpaceSensor(hardware);

            // Assert
            Assert.IsNotNull(sensor);

            Assert.AreEqual(expectedPercentage, sensor.Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that the sensor does not overflow when summing the capacities of large partitions.
        /// </summary>
        [TestMethod]
        public void Constructor_MeasurableCapacitySumDoesNotOverflow()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();

            device.Partitions =
            [
                CreatePartition("first" , long.MaxValue, (ulong)long.MaxValue),
                CreatePartition("second", long.MaxValue, (ulong)long.MaxValue),
                CreatePartition("third" , long.MaxValue, 0                   ),
            ];

            // Act
            var hardware = new StorageHardware(device, new FakeStorageDeviceAccess(), null);
            var sensor   = FindUsedSpaceSensor(hardware);

            // Assert
            Assert.IsNotNull(sensor);

            Assert.AreEqual(100d / 3, sensor.Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that an old partition snapshot clears the reading until a fresh snapshot is available.
        /// </summary>
        [TestMethod]
        public void Refresh_MarksStaleMeasurementMissingAndReusesSensorOnRecovery()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();
            device.Partitions = [CreatePartition("volume", 100, 30)];

            var access   = new FakeStorageDeviceAccess();

            var hardware = new StorageHardware(device, access, new StorageHardwareProviderOptions
            {
                SensorLifecycleOptions = new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 3,
                },
            });

            var sensor = FindUsedSpaceSensor(hardware);

            Assert.IsNotNull(sensor);
            Assert.AreEqual(70d, sensor.Value.Value, 0.0001);

            // Act
            access.RefreshAction = (snapshot, _) => snapshot.PartitionsAreStale = true;
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.AreSame(sensor, FindUsedSpaceSensor(hardware));
            Assert.IsNull(sensor.Value);

            // Act
            access.RefreshAction = (snapshot, _) =>
            {
                snapshot.PartitionsAreStale                    = false;
                snapshot.Partitions[0].AvailableFreeSpaceBytes = 20;
            };

            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.AreSame(sensor, FindUsedSpaceSensor(hardware));
            Assert.AreEqual(80d, sensor.Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that detecting a foreign operating system partition clears the current used-space reading.
        /// </summary>
        [TestMethod]
        public void Refresh_ForeignPartitionClearsPublishedUsedSpace()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();
            device.Partitions = [CreatePartition("volume", 100, 30)];

            var access   = new FakeStorageDeviceAccess();

            var hardware = new StorageHardware(device, access, new StorageHardwareProviderOptions
            {
                SensorLifecycleOptions = new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 3,
                },
            });

            var sensor = FindUsedSpaceSensor(hardware);

            Assert.IsNotNull(sensor);
            Assert.AreEqual(70d, sensor.Value.Value, 0.0001);

            // Act
            access.RefreshAction = (snapshot, _) => snapshot.Partitions.Add(
                new StoragePartitionInfo { PartitionLength = 100, MbrPartitionType = 0x83 });

            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.AreSame(sensor, FindUsedSpaceSensor(hardware));
            Assert.IsNull(sensor.Value);
        }

        #endregion

        #region Private

        /// <summary>
        /// Finds the capacity utilization sensor by its stable ID.
        /// </summary>
        /// <param name="hardware">The hardware that contains the sensors.</param>
        /// <returns>The used-space sensor, or <see langword="null"/> when it is absent.</returns>
        private static ISensor FindUsedSpaceSensor(StorageHardware hardware)
        {
            var sensorID = hardware.ID + "/Sensor/UsedSpace";

            return hardware.Sensors.SingleOrDefault(
                sensor => StringComparer.OrdinalIgnoreCase.Equals(sensor.ID, sensorID));
        }

        /// <summary>
        /// Creates a partition snapshot with optional free-space data.
        /// </summary>
        /// <param name="path">The volume identity. An empty path represents an unmounted partition.</param>
        /// <param name="length">The partition length in bytes.</param>
        /// <param name="availableBytes">The available capacity in bytes, or <see langword="null"/> if unknown.</param>
        /// <returns>The partition snapshot.</returns>
        private static StoragePartitionInfo CreatePartition(string path, long length, ulong? availableBytes)
        {
            return new StoragePartitionInfo
            {
                VolumePath              = path,
                PartitionLength         = length,
                AvailableFreeSpaceBytes = availableBytes,
            };
        }

        #endregion
    }
}
