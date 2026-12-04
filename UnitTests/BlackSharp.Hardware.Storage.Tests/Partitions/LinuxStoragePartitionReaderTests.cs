// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Partitions;

namespace BlackSharp.Hardware.Storage.Tests.Partitions
{
    /// <summary>
    /// Verifies that Linux mount metadata is assigned only to directly mounted partitions.
    /// </summary>
    [TestClass]
    public sealed class LinuxStoragePartitionReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies direct NVMe mounts and uniquely owned filesystem associations.
        /// </summary>
        [TestMethod]
        public void DirectMountsExcludeSharedFilesystems()
        {
            // Arrange
            var path = Path.GetTempFileName();

            try
            {
                File.WriteAllLines(path,
                [
                    "36 25 259:1 / /media/Test\\040Disk rw,relatime - ext4 /dev/nvme0n1p1 rw",
                    "37 25 259:2 / /media/Shared rw,relatime - btrfs /dev/nvme0n1p2 rw",
                    "38 25 0:42 / /overlay rw,relatime - overlay overlay rw",
                ]);

                // Act
                var mounts = LinuxStoragePartitionReader.ReadDirectMounts(path);

                // Assert
                Assert.HasCount(1, mounts);
                Assert.AreEqual("/media/Test Disk", mounts["259:1"]);
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Verifies that Linux partition discovery orders entries by partition number and converts sectors to bytes.
        /// A failed refresh keeps the last complete snapshot until the metadata can be read again.
        /// </summary>
        [TestMethod]
        public void PartitionSnapshotConvertsSectorsAndRecoversAfterMetadataDisappears()
        {
            // Arrange
            var root      = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var blockRoot = Path.Combine(root, "block");
            var mountInfo = Path.Combine(root, "mountinfo");
            var disk      = Path.Combine(blockRoot, "testblock");

            Directory.CreateDirectory(disk);

            try
            {
                // An empty table ensures the test never queries capacity from a mounted volume.
                File.WriteAllText(mountInfo, string.Empty);

                var second = WritePartition(disk, "second", "2", "4096", "32");
                WritePartition(disk, "first", "1", "8", "1024");
                WritePartition(disk, "overflow", "3", "9223372036854775807", "40");
                WritePartition(disk, "invalid", "4", "-1", "40");
                Directory.CreateDirectory(Path.Combine(disk, "queue"));

                var device = new StorageDevice { DevicePath = "/dev/testblock" };

                // Act
                var initial = LinuxStoragePartitionReader.PopulatePartitions(device, blockRoot, mountInfo);
                var snapshot = device.Partitions;
                var unchanged = LinuxStoragePartitionReader.PopulatePartitions(device, blockRoot, mountInfo);

                File.Delete(mountInfo);

                var failed       = LinuxStoragePartitionReader.PopulatePartitions(device, blockRoot, mountInfo);
                var snapshotKept = device.Partitions[1].PartitionLength;
                var stale        = device.PartitionsAreStale;

                File.WriteAllText(mountInfo, string.Empty);
                File.WriteAllText(Path.Combine(second, "size"), "64");

                var recovered = LinuxStoragePartitionReader.PopulatePartitions(device, blockRoot, mountInfo);

                // Assert
                Assert.IsTrue(initial);
                Assert.IsFalse(unchanged);
                Assert.IsFalse(failed);
                Assert.IsTrue(stale);
                Assert.HasCount(2, snapshot);
                Assert.AreEqual(1u, snapshot[0].PartitionNumber);
                Assert.AreEqual(2u, snapshot[1].PartitionNumber);
                Assert.AreEqual(4_096L  , snapshot[0].StartingOffset );
                Assert.AreEqual(524_288L, snapshot[0].PartitionLength);
                Assert.AreEqual(16_384L , snapshotKept);
                Assert.IsTrue(recovered);
                Assert.IsFalse(device.PartitionsAreStale);
                Assert.AreEqual(32_768L, device.Partitions[1].PartitionLength);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Writes Linux partition metadata to a directory inside the temporary test block device.
        /// </summary>
        /// <param name="disk">The test block-device directory.</param>
        /// <param name="name">The partition directory name.</param>
        /// <param name="number">The contents of the partition-number file.</param>
        /// <param name="start">The contents of the starting-sector file.</param>
        /// <param name="size">The contents of the sector-count file.</param>
        /// <returns>The created partition directory.</returns>
        private static string WritePartition(string disk, string name, string number, string start, string size)
        {
            var partition = Directory.CreateDirectory(Path.Combine(disk, name)).FullName;

            File.WriteAllText(Path.Combine(partition, "partition"), number);
            File.WriteAllText(Path.Combine(partition, "start"    ), start );
            File.WriteAllText(Path.Combine(partition, "size"     ), size  );
            File.WriteAllText(Path.Combine(partition, "dev"      ), "259:" + number);

            return partition;
        }

        #endregion
    }
}
