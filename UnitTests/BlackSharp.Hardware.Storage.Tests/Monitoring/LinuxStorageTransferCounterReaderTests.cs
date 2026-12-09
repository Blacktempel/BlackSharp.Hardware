// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;

namespace BlackSharp.Hardware.Storage.Tests.Monitoring
{
    /// <summary>
    /// Verifies Linux block-device transfer statistics with synthetic counters.
    /// </summary>
    [TestClass]
    public sealed class LinuxStorageTransferCounterReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that the sector counters in columns three and seven are converted to bytes.
        /// </summary>
        [TestMethod]
        [DataRow("  10\t9   3  8  7 \t 6  4  5  2  1  0", 1_536UL, 2_048UL)]
        [DataRow("0 0 0 0 0 0 0", 0UL, 0UL)]
        [DataRow("0 0 36028797018963967 0 0 0 0", 18_446_744_073_709_551_104UL, 0UL)]
        public void ParseReadsSectorCountersInBytes(string statistics, ulong expectedRead, ulong expectedWritten)
        {
            // Act
            var succeeded = LinuxStorageTransferCounterReader.TryParse(statistics, out var counters);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(expectedRead   , counters.BytesRead   );
            Assert.AreEqual(expectedWritten, counters.BytesWritten);
        }

        /// <summary>
        /// Verifies that missing, invalid or overflowing counters yield no byte counts.
        /// </summary>
        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("0 0 1 0 0 0")]
        [DataRow("0 0 -1 0 0 0 1")]
        [DataRow("0 0 1 0 o 0 1")]
        [DataRow("0 0 18446744073709551616 0 0 0 1")]
        [DataRow("0 0 1 0 0 0 36028797018963968")]
        public void ParseRejectsMissingInvalidOrOverflowingCounters(string statistics)
        {
            // Act
            var succeeded = LinuxStorageTransferCounterReader.TryParse(statistics, out var counters);

            // Assert
            Assert.IsFalse(succeeded);
            Assert.AreEqual(0UL, counters.BytesRead   );
            Assert.AreEqual(0UL, counters.BytesWritten);
        }

        /// <summary>
        /// Verifies that a direct device read maps to its block entry. Checks that a missing entry yields no sample.
        /// </summary>
        [TestMethod]
        public void ReadMapsDiskToItsOwnStats()
        {
            // Arrange
            var root   = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var disk   = Path.Combine(root, "nvme2n1");
            var stat   = Path.Combine(disk, "stat");

            var reader = new LinuxStorageTransferCounterReader(root);
            var device = new StorageDevice { DevicePath = "/dev/nvme2n1" };

            Directory.CreateDirectory(disk);

            try
            {
                File.WriteAllText(stat, "12 13 14 15 16 17 18 19 20 21 22\n");

                // Act
                var succeeded = reader.TryRead(device, out var counters);
                var missing   = reader.TryRead(new StorageDevice { DevicePath = "/dev/nvme2n2" }, out _);

                // Assert
                Assert.IsTrue(succeeded);
                Assert.AreEqual(7_168UL, counters.BytesRead   );
                Assert.AreEqual(9_216UL, counters.BytesWritten);
                Assert.IsFalse(missing);
            }
            finally
            {
                File.Delete(stat);
                Directory.Delete(disk);
                Directory.Delete(root);
            }
        }

        /// <summary>
        /// Verifies that a partition or an indirect path does not reuse the whole disk's counters.
        /// </summary>
        [TestMethod]
        [DataRow("/dev/sdb1")]
        [DataRow("/dev/disk/by-id/sdb")]
        [DataRow("/dev/../sdb")]
        public void ReadRejectsPartitionsAndIndirectPaths(string devicePath)
        {
            // Arrange
            var root   = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var disk   = Path.Combine(root, "sdb");
            var stat   = Path.Combine(disk, "stat");

            var reader = new LinuxStorageTransferCounterReader(root);
            var device = new StorageDevice { DevicePath = devicePath, AlternateDevicePath = "/dev/sdb" };

            Directory.CreateDirectory(disk);

            try
            {
                File.WriteAllText(stat, "0 0 3 0 0 0 4 0 0 0 0\n");

                // Act
                var succeeded = reader.TryRead(device, out _);

                // Assert
                Assert.IsFalse(succeeded);
            }
            finally
            {
                File.Delete(stat);
                Directory.Delete(disk);
                Directory.Delete(root);
            }
        }

        #endregion
    }
}
