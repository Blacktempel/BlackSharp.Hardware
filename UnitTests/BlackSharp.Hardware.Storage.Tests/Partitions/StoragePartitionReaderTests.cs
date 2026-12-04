// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Partitions;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Partitions
{
    /// <summary>
    /// Verifies the behavior of storage partition reader.
    /// </summary>
    [TestClass]
    public sealed class StoragePartitionReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that partition reader parses mbr gpt dynamic flags and volume extent.
        /// </summary>
        [TestMethod]
        public void PartitionReaderParsesMbrGptDynamicFlagsAndVolumeExtent()
        {
            // Arrange
            var layout = CreateDriveLayout();

            // Act
            var io = new StorageProbeTestIoControl
            {
                DriveLayoutSucceeds = true,
                DriveLayout         = layout,
                OpenDeviceHandler = path => new SafeFileHandle(
                    path.Equals(@"\\.\PhysicalDrive7", StringComparison.OrdinalIgnoreCase)
                 || path.Equals(@"\\.\Z:", StringComparison.OrdinalIgnoreCase)
                        ? new IntPtr(1)
                        : IntPtr.Zero,
                    false),
                RawIoControlHandler = HandleVolumeExtent
            };

            var device = new StorageDevice
            {
                StorageDeviceNumber = 7,
                DevicePath          = "duplicate-path",
                AlternateDevicePath = "alternate-path"
            };

            // Assert
            Assert.IsTrue(StoragePartitionReader.PopulatePartitions(device, io));

            Assert.AreEqual(2, device.Partitions.Count);

            var mbr = device.Partitions[0];

            Assert.AreEqual(DiskPartitionStyle.Mbr, mbr.PartitionStyle        );
            Assert.AreEqual(1024L                 , mbr.StartingOffset        );
            Assert.AreEqual(4096L                 , mbr.PartitionLength       );
            Assert.AreEqual((uint)1               , mbr.PartitionNumber       );
            Assert.AreEqual((byte)0x42            , mbr.MbrPartitionType      );
            Assert.AreEqual(true                  , mbr.MbrBootIndicator      );
            Assert.AreEqual(true                  , mbr.MbrRecognizedPartition);

            Assert.IsTrue(mbr.IsDynamicDiskPartition);

            Assert.AreEqual('Z'   , mbr.DriveLetter);
            Assert.AreEqual(@"Z:\", mbr.VolumePath );

            Assert.IsNull(mbr.AvailableFreeSpaceBytes);

            var gpt = device.Partitions[1];

            Assert.AreEqual(DiskPartitionStyle.Gpt, gpt.PartitionStyle);
            Assert.AreEqual("Dynamic Data"        , gpt.GptName       );
            Assert.AreEqual(0x100UL               , gpt.GptAttributes );

            Assert.IsTrue(gpt.IsDynamicDiskPartition);
            Assert.IsTrue(gpt.RewritePartition);
            Assert.IsTrue(gpt.IsServicePartition);
            Assert.IsTrue(device.LastUpdatedUtc > DateTime.MinValue);

            Assert.IsFalse(StoragePartitionReader.PopulatePartitions(device, io));
        }

        /// <summary>
        /// Verifies unique fallback paths and retention of the last complete snapshot on failure.
        /// </summary>
        [TestMethod]
        public void PartitionReaderUsesUniqueFallbackPathsAndRetainsSnapshotOnFailure()
        {
            // Arrange
            var openedPaths = new List<string>();

            var device = new StorageDevice
            {
                StorageDeviceNumber = 3,
                DevicePath          = "same",
                AlternateDevicePath = "same",
                Partitions          = new List<StoragePartitionInfo> { new StoragePartitionInfo() }
            };

            // Act
            var failed = new StorageProbeTestIoControl
            {
                OpenDeviceHandler = path =>
                {
                    openedPaths.Add(path);

                    return new SafeFileHandle(new IntPtr(-1), false);
                },
            };

            // Assert
            Assert.IsTrue(StoragePartitionReader.PopulatePartitions(device, failed));

            CollectionAssert.AreEqual(new[] { @"\\.\PhysicalDrive3", "same" }, openedPaths);
            Assert.AreEqual(1, device.Partitions.Count);
            Assert.IsTrue(device.PartitionsAreStale);

            Assert.IsFalse(StoragePartitionReader.PopulatePartitions(device, failed));

            Assert.IsFalse(StoragePartitionReader.PopulatePartitions(null, failed));
            Assert.IsFalse(StoragePartitionReader.PopulatePartitions(device, null));

            var shortLayout = new StorageProbeTestIoControl
            {
                DriveLayoutSucceeds = true,
                DriveLayout         = new byte[1]
            };

            device.DevicePath          = "disk";
            device.StorageDeviceNumber = null;

            Assert.IsFalse(StoragePartitionReader.PopulatePartitions(device, shortLayout));
        }

        /// <summary>
        /// Verifies that partition reader parses raw layouts through public population path.
        /// </summary>
        [TestMethod]
        public void PartitionReaderParsesRawLayoutsThroughPublicPopulationPath()
        {
            // Act
            var io = new StorageProbeTestIoControl
            {
                DriveLayoutSucceeds = true,
                DriveLayout         = CreateRawDriveLayout(),
            };

            var device = new StorageDevice { DevicePath = "raw-disk" };

            // Assert
            Assert.IsTrue(StoragePartitionReader.PopulatePartitions(device, io));

            Assert.AreEqual(1                     , device.Partitions.Count            );
            Assert.AreEqual(DiskPartitionStyle.Raw, device.Partitions[0].PartitionStyle);
            Assert.AreEqual(string.Empty          , device.Partitions[0].GptName       );
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create drive layout.
        /// </summary>
        /// <returns>The newly created drive layout entries.</returns>
        private static byte[] CreateDriveLayout()
        {
            var partitionOffset = Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(
                nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation)).ToInt32();
            var partitionSize = Marshal.SizeOf<PARTITION_INFORMATION_EX_RAW>();
            var layout        = new byte[partitionOffset + partitionSize * 2];

            BitConverter.GetBytes(2U).CopyTo(layout, 4);

            var mbr = new PARTITION_INFORMATION_EX_RAW
            {
                PartitionStyle  = 0,
                StartingOffset  = 1024,
                PartitionLength = 4096,
                PartitionNumber = 1,
                Layout = new PARTITION_INFORMATION_UNION_RAW
                {
                    Mbr = new PARTITION_INFORMATION_MBR_RAW
                    {
                        PartitionType       = 0x42,
                        BootIndicator       = 1,
                        RecognizedPartition = 1,
                        PartitionID         = Guid.NewGuid()
                    }
                }
            };

            CopyStructure(mbr, layout, partitionOffset);

            var ldmData = new Guid("AF9B60A0-1431-4F62-BC68-3311714A69AD");

            var gpt = new PARTITION_INFORMATION_EX_RAW
            {
                PartitionStyle     = 1,
                StartingOffset     = 8192,
                PartitionLength    = 16384,
                PartitionNumber    = 2,
                RewritePartition   = 1,
                IsServicePartition = 1,
                Layout = new PARTITION_INFORMATION_UNION_RAW
                {
                    Gpt = new PARTITION_INFORMATION_GPT_RAW
                    {
                        PartitionType = ldmData,
                        PartitionID   = Guid.NewGuid(),
                        Attributes    = 0x100
                    }
                }
            };

            var gptBytes = MarshalExtensions.GetBytes(gpt);
            var name     = Encoding.Unicode.GetBytes("Dynamic Data");

            Buffer.BlockCopy(name    , 0, gptBytes, 72                             , name.Length    );
            Buffer.BlockCopy(gptBytes, 0, layout  , partitionOffset + partitionSize, gptBytes.Length);

            return layout;
        }

        /// <summary>
        /// Verifies that create raw drive layout.
        /// </summary>
        /// <returns>The newly created raw drive layout entries.</returns>
        private static byte[] CreateRawDriveLayout()
        {
            var partitionOffset = Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(
                nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation)).ToInt32();
            var partitionSize = Marshal.SizeOf<PARTITION_INFORMATION_EX_RAW>();
            var layout        = new byte[partitionOffset + partitionSize];

            BitConverter.GetBytes(1U).CopyTo(layout, 4);

            var raw = new PARTITION_INFORMATION_EX_RAW
            {
                PartitionStyle  = 2,
                StartingOffset  = 2048,
                PartitionLength = 8192,
                PartitionNumber = 1,
            };

            CopyStructure(raw, layout, partitionOffset);

            return layout;
        }

        /// <summary>
        /// Verifies that handle volume extent.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HandleVolumeExtent(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            var extents = new VOLUME_DISK_EXTENTS_RAW
            {
                NumberOfDiskExtents = 1,
                FirstExtent = new[]
                {
                    new DISK_EXTENT_RAW
                    {
                        DiskNumber     = 7,
                        StartingOffset = 1024,
                        ExtentLength   = 4096
                    }
                }
            };

            bytesReturned = CopyStructure(extents, response, 0);

            return true;
        }

        /// <summary>
        /// Verifies that copy structure.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="value">The value to use for copy structure.</param>
        /// <param name="destination">The destination used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The number of bytes copied.</returns>
        private static int CopyStructure<T>(T value, byte[] destination, int offset)
            where T : struct
        {
            var bytes = MarshalExtensions.GetBytes(value);

            Buffer.BlockCopy(bytes, 0, destination, offset, Math.Min(bytes.Length, destination.Length - offset));

            return Math.Min(bytes.Length, destination.Length - offset);
        }

        #endregion
    }
}
