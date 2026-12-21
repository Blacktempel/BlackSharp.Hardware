// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Uses only synthetic layout bytes and fake handles; no device is opened.
    /// </summary>
    [TestClass]
    public sealed class PartitionRefreshIsolationTests
    {
        #region Public

        /// <summary>
        /// Schedules partition reads from the latest attempt and only on Windows.
        /// </summary>
        [TestMethod]
        public void PartitionRefreshDueUsesTheLastAttempt()
        {
            var recent = new StorageDevice { PartitionsLastCheckedUtc = DateTime.UtcNow };
            var old = new StorageDevice { PartitionsLastCheckedUtc = DateTime.UtcNow.AddHours(-1) };

            Assert.IsFalse(Storage.IsPartitionRefreshDue(recent));
            Assert.AreEqual(OS.IsWindows(), Storage.IsPartitionRefreshDue(old));

            Assert.ThrowsExactly<ArgumentNullException>(() => Storage.IsPartitionRefreshDue(null));
        }

        /// <summary>
        /// Retains a complete snapshot after failure and clears it after a valid empty layout.
        /// </summary>
        [TestMethod]
        public void FailedReadRetainsSnapshotButValidEmptyLayoutClearsIt()
        {
            //Arrange
            var previousRead = DateTime.UtcNow.AddMinutes(-10);

            var device = new StorageDevice
            {
                DevicePath            = @"\\?\synthetic-disk",
                PartitionsLastReadUtc = previousRead,
                Partitions            = new List<StoragePartitionInfo>
                {
                    new StoragePartitionInfo { PartitionNumber = 1, StartingOffset = 1048576 }
                }
            };

            var io = new StorageProbeTestIoControl();

            //Act
            bool failedReadChanged = StoragePartitionReader.PopulatePartitions(device, io);

            //Assert
            Assert.IsTrue(failedReadChanged);
            Assert.IsTrue(device.PartitionsAreStale);

            Assert.AreEqual(1, device.Partitions.Count);
            Assert.AreEqual(previousRead, device.PartitionsLastReadUtc);

            Assert.IsTrue(device.PartitionsLastCheckedUtc.HasValue);

            //Arrange
            io.DriveLayout = new byte[(int)Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(
                nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation))];
            io.DriveLayoutSucceeds = true;

            //Act
            bool emptyReadChanged = StoragePartitionReader.PopulatePartitions(device, io);

            //Assert
            Assert.IsTrue(emptyReadChanged);
            Assert.IsFalse(device.PartitionsAreStale);

            Assert.AreEqual(0, device.Partitions.Count);

            Assert.IsTrue(device.PartitionsLastReadUtc > previousRead);
        }

        /// <summary>
        /// Rejects a layout that claims a partition entry missing from its response.
        /// </summary>
        [TestMethod]
        public void TruncatedLayoutDoesNotReplaceLastCompleteSnapshot()
        {
            //Arrange
            var device = new StorageDevice
            {
                DevicePath = @"\\?\synthetic-disk",
                Partitions = new List<StoragePartitionInfo>
                {
                    new StoragePartitionInfo { PartitionNumber = 1 }
                }
            };

            var io = new StorageProbeTestIoControl();

            io.DriveLayout = new byte[(int)Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(
                nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation))];
            io.DriveLayoutSucceeds = true;

            BitConverter.GetBytes(1U).CopyTo(io.DriveLayout, sizeof(uint));

            //Act
            bool changed = StoragePartitionReader.PopulatePartitions(device, io);

            //Assert
            Assert.IsTrue(changed);
            Assert.IsTrue(device.PartitionsAreStale);

            Assert.AreEqual(1, device.Partitions.Count);
        }

        /// <summary>
        /// Accepts the current layout when a removed drive letter no longer opens.
        /// </summary>
        [TestMethod]
        public void RemovedDriveLetterDoesNotKeepValidLayoutStale()
        {
            //Arrange
            const long PartitionOffset = 1048576;

            var device = new StorageDevice
            {
                DevicePath          = @"\\?\synthetic-disk",
                StorageDeviceNumber = 7,
                Partitions          = new List<StoragePartitionInfo>
                {
                    new StoragePartitionInfo
                    {
                        PartitionNumber = 1,
                        StartingOffset  = PartitionOffset,
                        DriveLetter     = 'D'
                    }
                }
            };

            var io = new StorageProbeTestIoControl
            {
                OpenDeviceHandler = path => new SafeFileHandle(
                    path.EndsWith(":", StringComparison.Ordinal) ? Kernel32.InvalidHandle : new IntPtr(1), false)
            };

            int firstPartition = (int)Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(
                nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation));

            io.DriveLayout = new byte[firstPartition + Marshal.SizeOf<PARTITION_INFORMATION_EX_RAW>()];
            io.DriveLayoutSucceeds = true;

            BitConverter.GetBytes(1U).CopyTo(io.DriveLayout, sizeof(uint));
            BitConverter.GetBytes(2).CopyTo(io.DriveLayout, firstPartition);
            BitConverter.GetBytes(PartitionOffset).CopyTo(io.DriveLayout, firstPartition + 8);
            BitConverter.GetBytes(4096L).CopyTo(io.DriveLayout, firstPartition + 16);
            BitConverter.GetBytes(1U).CopyTo(io.DriveLayout, firstPartition + 24);

            //Act
            bool changed = StoragePartitionReader.PopulatePartitions(device, io);

            //Assert
            Assert.IsTrue(changed);
            Assert.IsFalse(device.PartitionsAreStale);

            Assert.AreEqual(1, device.Partitions.Count);

            Assert.IsNull(device.Partitions[0].DriveLetter);
        }

        /// <summary>
        /// Verifies that refreshing a non-USB disk skips unrelated volume paths.
        /// </summary>
        [TestMethod]
        public void PartitionRefreshCanSkipVolumeQueries()
        {
            // Arrange
            const long PartitionOffset = 1048576;

            var device = new StorageDevice
            {
                DevicePath = @"\\?\synthetic-disk",
                StorageDeviceNumber = 7
            };

            int firstPartition = (int)Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(
                nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation));

            var io = new StorageProbeTestIoControl
            {
                DriveLayout         = new byte[firstPartition + Marshal.SizeOf<PARTITION_INFORMATION_EX_RAW>()],
                DriveLayoutSucceeds = true
            };

            BitConverter.GetBytes(1U).CopyTo(io.DriveLayout, sizeof(uint));
            BitConverter.GetBytes(2).CopyTo(io.DriveLayout, firstPartition);
            BitConverter.GetBytes(PartitionOffset).CopyTo(io.DriveLayout, firstPartition + 8);
            BitConverter.GetBytes(4096L).CopyTo(io.DriveLayout, firstPartition + 16);
            BitConverter.GetBytes(1U).CopyTo(io.DriveLayout, firstPartition + 24);

            // Act
            var changed = StoragePartitionReader.PopulatePartitions(device, io, resolveVolumeInfo: false);

            // Assert
            Assert.IsTrue(changed);

            Assert.AreEqual(1, io.OpenDeviceCallCount);

            Assert.HasCount(1, device.Partitions);

            Assert.IsNull(device.Partitions[0].DriveLetter);
        }

        /// <summary>
        /// Verifies that an ordinary open failure allows an alternate partition layout path.
        /// </summary>
        /// <param name="severe">Whether the primary path reports a severe I/O error.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void PartitionLayoutRetriesAfterOrdinaryOpenFailure(bool severe)
        {
            // Arrange
            const int AccessDenied  = 5;
            const int IoDeviceError = 1117;

            var device = new StorageDevice
            {
                DevicePath          = "primary-disk-path",
                AlternateDevicePath = "alternate-disk-path",
                Partitions          = new List<StoragePartitionInfo> { new StoragePartitionInfo { PartitionNumber = 1 } }
            };

            int headerSize = Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(
                nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation)).ToInt32();

            var io = new StorageProbeTestIoControl
            {
                DriveLayout         = new byte[headerSize],
                DriveLayoutSucceeds = true
            };

            io.OpenDeviceHandler = path =>
            {
                if (path == device.DevicePath)
                {
                    StorageProbeIoScope.RecordFailure(io, severe ? IoDeviceError : AccessDenied, 0);

                    return new SafeFileHandle(Kernel32.InvalidHandle, false);
                }

                Assert.AreEqual(device.AlternateDevicePath, path);

                return new SafeFileHandle(new IntPtr(1), false);
            };

            // Act
            StoragePartitionReader.PopulatePartitions(device, io, resolveVolumeInfo: false);

            // Assert
            Assert.AreEqual(severe ? 1 : 2, io.OpenDeviceCallCount);
            Assert.AreEqual(severe ? 1 : 0, device.Partitions.Count);
            Assert.AreEqual(severe, device.PartitionsAreStale);
        }

        /// <summary>
        /// Verifies that an unrelated volume failure preserves the current disk's new SMART log.
        /// </summary>
        [TestMethod]
        public void UnrelatedVolumeFailurePreservesNewSmartLog()
        {
            // Arrange
            const string OtherVolume = @"\\.\B:";
            const int IoDeviceError = 1117;

            var oldLog = StorageTestData.CreateNvmeSmartLog(percentageUsed: 8);
            var newLog = StorageTestData.CreateNvmeSmartLog(percentageUsed: 12);

            var device = new StorageDevice
            {
                DevicePath          = "synthetic-disk-a",
                DeviceInstanceID    = "synthetic-disk-a",
                StorageDeviceNumber = 7,
                ProbeStrategy       = ProbeStrategy.PciNvmeProbe,
                BusType             = StorageBusType.Nvme,
                SupportsSmart       = true
            };

            device.Nvme.SmartLogData = oldLog;
            device.ProbePlan         = StorageProbePlan.CreateForFullProbe(device);
            device.ProbePlan.RecordSuccess(StorageProbeOperation.StandardNvme);
            device.ProbePlan.IsInitialized = true;

            int layoutHeaderSize = Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(
                nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation)).ToInt32();

            var io = new StorageProbeTestIoControl
            {
                DriveLayout         = new byte[layoutHeaderSize + Marshal.SizeOf<PARTITION_INFORMATION_EX_RAW>()],
                DriveLayoutSucceeds = true,
                OpenDeviceHandler   = path => new SafeFileHandle(
                    path.EndsWith(":", StringComparison.Ordinal) && path != OtherVolume ? Kernel32.InvalidHandle : new IntPtr(1), false)
            };

            BitConverter.GetBytes(      1U).CopyTo(io.DriveLayout, sizeof(uint));
            BitConverter.GetBytes(      2 ).CopyTo(io.DriveLayout, layoutHeaderSize);
            BitConverter.GetBytes(1048576L).CopyTo(io.DriveLayout, layoutHeaderSize + 8);
            BitConverter.GetBytes(   4096L).CopyTo(io.DriveLayout, layoutHeaderSize + 16);
            BitConverter.GetBytes(      1U).CopyTo(io.DriveLayout, layoutHeaderSize + 24);

            bool queriedOtherVolume = false;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                if (io.LastOpenedPath == OtherVolume)
                {
                    queriedOtherVolume   = true;
                    io.LastIoControlError = IoDeviceError;
                    returned              = 0;

                    return false;
                }

                int querySize    = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
                int protocolSize = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();

                BitConverter.GetBytes((uint)newLog.Length).CopyTo(response, querySize + 5 * sizeof(uint));
                newLog.CopyTo(response, querySize + protocolSize);

                returned = querySize + protocolSize + newLog.Length;

                return true;
            };

            using var storage = new StorageRuntime(new StorageTestPlatform { IoControl = io }) { ExcludeUsbDevices = false };

            // Act
            storage.Refresh(device, refreshProbeData: true, refreshPartitions: true, refreshSmartData: true);

            // Assert
            Assert.IsTrue(queriedOtherVolume);
            CollectionAssert.AreEqual(newLog, device.Nvme.SmartLogData);
        }

        /// <summary>
        /// Publishes an updated layout from the alternate path of a disk with unknown power state.
        /// </summary>
        [TestMethod]
        public void ScheduledPartitionRefreshPublishesLayoutChangeFromAlternatePath()
        {
            if (!OS.IsWindows())
            {
                Assert.Inconclusive("Periodic Windows partition monitoring is not started on this platform.");
            }

            // Arrange
            var disk = new StorageDevice
            {
                AlternateDevicePath = "synthetic-alternate-disk",
                DeviceInstanceID    = "synthetic-disk",
                Partitions          = new List<StoragePartitionInfo> { new StoragePartitionInfo { PartitionNumber = 1 } }
            };
            int layoutHeaderSize = Marshal.OffsetOf<DRIVE_LAYOUT_INFORMATION_EX_RAW>(
                nameof(DRIVE_LAYOUT_INFORMATION_EX_RAW.PartitionInformation)).ToInt32();
            var io = new StorageProbeTestIoControl
            {
                DriveLayout         = new byte[layoutHeaderSize],
                DriveLayoutSucceeds = true,
                OpenDeviceHandler   = path =>
                {
                    Assert.AreEqual(disk.AlternateDevicePath, path);
                    return new SafeFileHandle(new IntPtr(1), false);
                }
            };
            var platform = new StorageTestPlatform { Disks = new List<StorageDevice> { disk }, IoControl = io };

            var refreshed = new TaskCompletionSource<StorageDevicesChangedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);

            using var storage = new StorageRuntime(platform)
            {
                ExcludeUsbDevices        = true,
                PartitionRefreshInterval = TimeSpan.FromMilliseconds(25)
            };
            // Act
            storage.DevicesChanged += (_, args) => refreshed.TrySetResult(args);

            var notified = refreshed.Task.Wait(TimeSpan.FromSeconds(10));
            var current  = storage.CurrentDisks;

            // Assert
            Assert.IsTrue(notified, "The scheduled partition refresh did not publish its synthetic layout change.");

            var update = refreshed.Task.Result;

            Assert.IsEmpty(update.Added);
            Assert.IsEmpty(update.Removed);
            Assert.AreEqual(disk.DeviceInstanceID, update.Updated.Single().DeviceInstanceID);
            Assert.IsEmpty(current.Single().Partitions);
            Assert.IsNull(disk.IsDevicePowerOn);
            Assert.HasCount(1, disk.Partitions);
        }

        /// <summary>
        /// Verifies reuse of a failed volume lookup across disks.
        /// </summary>
        [TestMethod]
        public void FailedVolumeLookupIsAttemptedOnlyOncePerScan()
        {
            //Arrange
            int rawIoCount = 0;
            var io = new StorageProbeTestIoControl
            {
                RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
                {
                    rawIoCount++;
                    bytesReturned = 0;
                    return false;
                }
            };

            var map = new WindowsVolumeExtentMap(io, new FixtureWindowsStorageVolumeCatalog());

            //Act
            bool firstRead  = map.TryGet('D', out _, out _, out _);
            bool secondRead = map.TryGet('D', out _, out _, out _);

            //Assert
            Assert.IsFalse(firstRead);
            Assert.IsFalse(secondRead);

            Assert.AreEqual(1, io.OpenDeviceCallCount);
            Assert.AreEqual(1, rawIoCount);
        }

        /// <summary>
        /// Verifies that an optical drive letter is skipped, without opening the volume.
        /// </summary>
        [TestMethod]
        public void OpticalDriveLetterIsSkippedWithoutOpeningTheVolume()
        {
            // Arrange
            var io = new StorageProbeTestIoControl();
            var catalog = new FixtureWindowsStorageVolumeCatalog();

            catalog.DeviceNames.Add("F:", @"\Device\cDrOm0");
            var map = new WindowsVolumeExtentMap(io, catalog);

            // Act
            bool read = map.TryGet('F', out var extents, out bool severeFailure, out bool queryFailed);

            // Assert
            Assert.IsFalse(read);
            Assert.IsNull(extents);

            Assert.IsFalse(severeFailure);
            Assert.IsFalse(queryFailed);

            Assert.AreEqual(0, io.OpenDeviceCallCount);
        }

        /// <summary>
        /// Carries partitions only across scans with the same verified device identity.
        /// </summary>
        [TestMethod]
        public void TopologyRescanCarriesSnapshotOnlyForSameDeviceIdentity()
        {
            //Arrange
            var old = new StorageDevice
            {
                DeviceInstanceID      = "USB\\same-device",
                StorageDeviceNumber   = 7,
                PartitionsLastReadUtc = DateTime.UtcNow.AddMinutes(-10),
                Partitions            = new List<StoragePartitionInfo>
                {
                    new StoragePartitionInfo { PartitionNumber = 1 }
                }
            };

            var same = new StorageDevice
            {
                DeviceInstanceID    = "USB\\same-device",
                StorageDeviceNumber = 7,
                PartitionsAreStale  = true
            };

            var reusedNumber = new StorageDevice
            {
                DeviceInstanceID    = "USB\\different-device",
                StorageDeviceNumber = 7,
                PartitionsAreStale  = true
            };

            var validEmpty = new StorageDevice
            {
                DeviceInstanceID    = "USB\\same-device",
                StorageDeviceNumber = 7
            };

            //Act
            StorageRuntime.PreservePartitionSnapshotsOnFailure(new[] { old }, new[] { same, reusedNumber, validEmpty });

            //Assert
            Assert.AreEqual(1, same.Partitions.Count);
            Assert.AreEqual(old.PartitionsLastReadUtc, same.PartitionsLastReadUtc);

            Assert.AreNotSame(old.Partitions[0], same.Partitions[0]);

            Assert.AreEqual(0, reusedNumber.Partitions.Count);
            Assert.AreEqual(0, validEmpty.Partitions.Count);
        }

        /// <summary>
        /// Groups verified aliases but leaves a volume spanning two disks ungrouped.
        /// </summary>
        [TestMethod]
        public void KnownAliasesShareCooldownIdentityWithoutGroupingSpannedVolume()
        {
            //Arrange
            var io = new WindowsStorageIoControl();

            //Act
            io.RegisterDeviceAliases(new StorageDevice
            {
                DeviceInstanceID    = "USB\\same-device",
                DevicePath          = @"\\?\synthetic-disk",
                AlternateDevicePath = @"\\?\synthetic-alias",
                StorageDeviceNumber = 7
            });

            io.RegisterDeviceAliases(new StorageDevice
            {
                DeviceInstanceID    = "USB\\other-device",
                DevicePath          = @"\\?\other-disk",
                StorageDeviceNumber = 8
            });

            //Assert
            string key = io.GetCooldownKey(@"\\?\synthetic-disk");

            Assert.AreEqual(key, io.GetCooldownKey(@"\\?\synthetic-alias"));
            Assert.AreEqual(key, io.GetCooldownKey(@"\\.\PhysicalDrive7"));

            Assert.AreNotEqual(key, io.GetCooldownKey(@"\\.\PhysicalDrive8"));

            //Act
            io.RegisterVolumeAlias(@"\\.\D:", new[] { new DISK_EXTENT_RAW { DiskNumber = 7 } });

            //Assert
            Assert.AreEqual(key, io.GetCooldownKey(@"\\.\D:"));

            //Act
            io.RegisterVolumeAlias(@"\\.\E:", new[]
            {
                new DISK_EXTENT_RAW { DiskNumber = 7 },
                new DISK_EXTENT_RAW { DiskNumber = 8 }
            });

            //Assert
            Assert.AreNotEqual(key, io.GetCooldownKey(@"\\.\E:"));
        }

        #endregion
    }
}
