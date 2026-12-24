// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.StorageSpaces;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies storage device exclusions with synthetic PnP data and simulated I/O.
    /// </summary>
    [TestClass]
    public sealed class StorageDeviceFilterTests
    {
        #region Fields

        /// <summary>
        /// Identifies the tracker in the synthetic Windows disk inventory.
        /// </summary>
        private const string TrackerInstanceID = @"USBSTOR\DISK&VEN_COOSPO&PROD_CS500&REV_1.00\000000000000&0";

        /// <summary>
        /// Identifies the tracker's disk interface in the synthetic inventory.
        /// </summary>
        private const string TrackerPath = @"\\?\usbstor#disk&ven_coospo&prod_cs500&rev_1.00#000000000000&0#{53f56307-b6bf-11d0-94f2-00a0c91efb8b}";

        #endregion

        #region Public

        /// <summary>
        /// Verifies that each available CS500 identifier excludes the disk before the first device open.
        /// </summary>
        /// <param name="instanceID">The disk instance identifier supplied by the fixture.</param>
        /// <param name="path">The disk interface path supplied by the fixture.</param>
        /// <param name="friendlyName">The friendly name supplied by the fixture.</param>
        [TestMethod]
        [DataRow(TrackerInstanceID, @"\\?\fixture", "")]
        [DataRow(@"usbstor\Disk&Ven_Coospo&Prod_Cs500&Rev_2.00\another&0", @"\\?\fixture", "")]
        [DataRow("", TrackerPath, "")]
        [DataRow("", @"\\?\fixture", "COOSPO CS500 USB Device")]
        public void TrackerIsExcludedBeforeDeviceOpen(string instanceID, string path, string friendlyName)
        {
            // Arrange
            var io     = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };
            var engine = new StorageDetectionEngine(io);

            var node   = new PnpDiskNode
            {
                DeviceInstanceID = instanceID,
                DevicePath       = path,
                FriendlyName     = friendlyName,
                ParentInstanceID = @"USB\VID_0000&PID_0000\000000000000"
            };

            // Act
            var disks = engine.GetDisks(false, () => new List<PnpDiskNode> { node });

            // Assert
            Assert.IsEmpty(disks);
            Assert.AreEqual(0, io.OpenDeviceCallCount);
        }

        /// <summary>
        /// Verifies USB exclusion when only the disk hardware ID identifies the USB connection.
        /// </summary>
        [TestMethod]
        public void UsbExclusionUsesDiskHardwareID()
        {
            // Arrange
            var io     = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };
            var engine = new StorageDetectionEngine(io);

            var node   = new PnpDiskNode
            {
                DevicePath       = @"\\?\fixture",
                HardwareID       = @"USBSTOR\DiskGeneric",
                ParentHardwareID = @"PCI\VEN_1234"
            };

            // Act
            var disks = engine.GetDisks(true, () => new List<PnpDiskNode> { node });

            // Assert
            Assert.IsEmpty(disks);
            Assert.AreEqual(0, io.OpenDeviceCallCount);
        }

        /// <summary>
        /// Verifies that a similar product name or a different vendor still permits device discovery.
        /// </summary>
        /// <param name="vendor">The vendor in the synthetic disk identifier.</param>
        /// <param name="product">The product in the synthetic disk identifier.</param>
        [TestMethod]
        [DataRow("COOSPO", "CS5000")]
        [DataRow("OTHER", "CS500")]
        public void OtherProductsRemainEligibleForDiscovery(string vendor, string product)
        {
            // Arrange
            var io     = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };
            var engine = new StorageDetectionEngine(io);

            var node   = new PnpDiskNode
            {
                DeviceInstanceID = $@"USBSTOR\DISK&VEN_{vendor}&PROD_{product}&REV_1.00\000000000000&0",
                DevicePath       = $@"\\?\usbstor#disk&ven_{vendor}&prod_{product}&rev_1.00#fixture",
                FriendlyName     = $"{vendor} {product} USB Device",
                ParentInstanceID = @"USB\VID_0000&PID_0000\000000000000",
                IsUsbConnected   = true
            };

            // Act
            var disks = engine.GetDisks(false, () => new List<PnpDiskNode> { node });

            // Assert
            Assert.HasCount(1, disks);
            Assert.AreEqual(node.DeviceInstanceID, disks[0].DeviceInstanceID);
            Assert.IsGreaterThan(0, io.OpenDeviceCallCount);
        }

        /// <summary>
        /// Verifies that the tracker suppresses unclassified physical drive opens during Storage Spaces discovery.
        /// </summary>
        [TestMethod]
        public void TrackerBlocksPhysicalDriveFallbackForStorageSpaces()
        {
            // Arrange
            var io     = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };
            var engine = new StorageDetectionEngine(io);

            var space  = new PnpDiskNode
            {
                DeviceInstanceID = @"STORAGE\DISK\" + Guid.NewGuid().ToString("D"),
                DevicePath       = @"\\?\fixture-space"
            };

            var tracker = new PnpDiskNode
            {
                DeviceInstanceID = TrackerInstanceID,
                DevicePath       = TrackerPath
            };

            // Act
            var disks = engine.GetDisks(false, () => new List<PnpDiskNode> { space, tracker });

            // Assert
            Assert.HasCount(1, disks);

            Assert.AreEqual(StorageBusType.Spaces, disks[0].BusType);
            Assert.AreEqual(1, io.OpenDeviceCallCount);
            Assert.AreEqual(space.DevicePath, io.LastOpenedPath);
        }

        /// <summary>
        /// Verifies that a drive letter with an unknown backing disk stays unopened when the tracker is present.
        /// </summary>
        [TestMethod]
        public void TrackerBlocksUnclassifiedDriveLetterQueries()
        {
            // Arrange
            var io      = new StorageProbeTestIoControl();
            var catalog = new FixtureWindowsStorageVolumeCatalog();

            catalog.Disks.Add(new PnpDiskNode { DeviceInstanceID = TrackerInstanceID });
            catalog.DeviceNames.Add("F:", @"\Device\HarddiskVolume7");

            var map = new WindowsVolumeExtentMap(io, catalog);

            // Act
            bool read = map.TryGet('F', out var extents, out _, out _);

            // Assert
            Assert.IsFalse(read);
            Assert.IsNull(extents);
            Assert.AreEqual(0, io.OpenDeviceCallCount);
        }

        /// <summary>
        /// Verifies that Storage Spaces skips tracker descriptors and unclassified volume paths.
        /// </summary>
        [TestMethod]
        public void TrackerBlocksUnclassifiedStorageSpaceVolumeQueries()
        {
            // Arrange
            var poolID = Guid.NewGuid();
            var space  = new StorageSpace(poolID, Guid.NewGuid(), "Fixture space", string.Empty, 1000);

            var pool = new StoragePool(poolID, "Fixture pool", string.Empty, false, 1000, 1000, 1, 1);
            pool.SetSpaces(new List<StorageSpace> { space });

            var catalog = new FixtureWindowsStorageVolumeCatalog();

            catalog.Disks.Add(new PnpDiskNode
            {
                DeviceInstanceID = TrackerInstanceID,
                DevicePath       = TrackerPath
            });

            catalog.Disks.Add(new PnpDiskNode
            {
                DeviceInstanceID = @"STORAGE\DISK\" + space.ID.ToString("D"),
                DevicePath       = @"\\?\fixture-space"
            });

            catalog.Volumes.Add(@"\\?\Volume{fixture}\");

            var io = new StorageProbeTestIoControl
            {
                StorageDeviceDescriptorSucceeds = true,
                StorageDeviceNumberSucceeds     = true,
                StorageDeviceDescriptor         = new StorageDeviceDescriptorInfo { BusType = StorageBusType.Spaces, SerialNumber = space.ID.ToString("D") },
                StorageDeviceNumber             = new StorageDeviceNumberInfo { DeviceNumber = 11 },
                OpenDeviceHandler               = path =>
                {
                    Assert.AreEqual(@"\\?\fixture-space", path);

                    return new SafeFileHandle(new IntPtr(1), false);
                }
            };

            // Act
            WindowsStorageSpaceVolumeReader.Populate(new[] { pool }, io, catalog);

            // Assert
            Assert.IsNull(space.MountedVolumeSizeBytes);

            Assert.AreEqual(0, io.OpenDeviceCallCount);
            Assert.AreEqual(0, catalog.SearchCount);

            Assert.IsEmpty(catalog.CapacityQueries);
        }

        /// <summary>
        /// Verifies that a supplied tracker snapshot cannot trigger storage I/O or a wake-up request.
        /// </summary>
        [TestMethod]
        public void TrackerCannotBeRefreshedOrWoken()
        {
            // Arrange
            var device   = new StorageDevice { DeviceInstanceID = TrackerInstanceID, DevicePath = TrackerPath };
            var platform = new StorageTestPlatform { Disks = new List<StorageDevice> { device } };

            using var storage = new StorageRuntime(platform) { ExcludeUsbDevices = false };

            // Act
            var disks = storage.GetDisks();

            bool changed           = storage.Refresh(device);
            bool volatileChanged   = storage.RefreshVolatileData(device);
            bool partitionsChanged = storage.RefreshPartitions(device);

            storage.TryWakeUp(device);

            // Assert
            Assert.IsEmpty(disks);

            Assert.IsFalse(changed);
            Assert.IsFalse(volatileChanged);
            Assert.IsFalse(partitionsChanged);

            Assert.IsNull(device.PartitionsLastCheckedUtc);
        }

        /// <summary>
        /// Verifies that direct probe and monitoring requests reject the tracker by its alternate path.
        /// </summary>
        [TestMethod]
        public void AlternatePathBlocksDirectProbeAndMonitoring()
        {
            // Arrange
            var io     = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };
            var reader = new WindowsStorageTransferCounterReader(io);

            var device = new StorageDevice
            {
                DevicePath          = @"\\.\PhysicalDrive1",
                AlternateDevicePath = TrackerPath,
                IsRemovable         = true,
                ProbeStrategy       = ProbeStrategy.UsbProbe
            };

            // Act
            StorageProbeDispatcher.Probe(device, io);
            bool read  = reader.TryRead(device, out _);
            bool watch = StorageMediaPresenceMonitor.IsMediaWatchCandidate(device);

            // Assert
            Assert.IsFalse(read);
            Assert.IsFalse(watch);

            Assert.AreEqual(0, io.OpenDeviceCallCount);
        }

        #endregion
    }
}
