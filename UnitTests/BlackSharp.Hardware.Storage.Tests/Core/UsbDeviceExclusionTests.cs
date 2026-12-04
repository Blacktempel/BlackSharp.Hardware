// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.Provider;
using BlackSharp.Hardware.Storage.Utilities;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies USB exclusion with synthetic topology and fake I/O only.
    /// </summary>
    [TestClass]
    public sealed class UsbDeviceExclusionTests
    {
        #region Public

        /// <summary>
        /// Verifies USB instance recognition.
        /// </summary>
        /// <param name="instanceID">The Windows identifier or resolved Linux path.</param>
        /// <param name="expected">The expected USB classification.</param>
        [TestMethod]
        [DataRow(null, false)]
        [DataRow("", false)]
        [DataRow(@"USB\VID_1234", true)]
        [DataRow(@"usbstor\Disk&Ven_Test", true)]
        [DataRow(@"UASPSTOR\Disk&Ven_Test", true)]
        [DataRow("/sys/devices/pci0000:00/usb2/2-1/block/sdb", true)]
        [DataRow(@"PCI\VEN_1234", false)]
        public void InstanceIDsRecognizeUsbTopology(string instanceID, bool expected)
        {
            // Arrange
            var node = new PnpDiskNode { ParentInstanceID = instanceID };

            // Act
            var actual = UsbStorageDeviceIdentifier.IsUsbDevice(node);

            // Assert
            Assert.AreEqual(expected, actual);
        }

        /// <summary>
        /// Verifies Windows and Linux USB mass-storage service names.
        /// </summary>
        /// <param name="service">The service or driver name.</param>
        /// <param name="expected">The expected USB classification.</param>
        [TestMethod]
        [DataRow(null, false)]
        [DataRow("USBSTOR", true)]
        [DataRow("UASPStor", true)]
        [DataRow("usb-storage", true)]
        [DataRow("uas", true)]
        [DataRow("nvme", false)]
        public void ServicesRecognizeUsbStorage(string service, bool expected)
        {
            // Arrange
            var node = new PnpDiskNode { ParentService = service };

            // Act
            var actual = UsbStorageDeviceIdentifier.IsUsbDevice(node);

            // Assert
            Assert.AreEqual(expected, actual);
        }

        /// <summary>
        /// Verifies topology evidence remains effective when a USB bridge exposes an NVMe protocol.
        /// </summary>
        [TestMethod]
        public void TopologyAndDescriptorEvidenceIdentifyUsbBridges()
        {
            // Arrange
            var node = new PnpDiskNode { IsUsbConnected = true };
            var device = StorageDetectionEngine.CreateDevice(node);
            device.TransportKind = StorageTransportKind.Nvme;

            // Act and assert
            Assert.IsTrue(UsbStorageDeviceIdentifier.IsUsbDevice(node));
            Assert.IsTrue(UsbStorageDeviceIdentifier.IsUsbDevice(device));
            Assert.IsTrue(device.IsUsbConnected);

            // Arrange
            device.IsUsbConnected = false;
            device.BusType = StorageBusType.Usb;

            // Act and assert
            Assert.IsTrue(UsbStorageDeviceIdentifier.IsUsbDevice(device));
            Assert.IsFalse(UsbStorageDeviceIdentifier.IsUsbDevice((StorageDevice)null));
            Assert.IsFalse(UsbStorageDeviceIdentifier.IsUsbDevice((PnpDiskNode)null));
        }

        /// <summary>
        /// Verifies identified USB disks are rejected before opening their device paths or running fallback scans.
        /// </summary>
        [TestMethod]
        public void UsbDiskIsExcludedBeforeAnyDeviceOpen()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                OpenDeviceHandler = path => throw new AssertFailedException("An excluded USB scan attempted device I/O.")
            };

            var engine = new StorageDetectionEngine(io);

            // Act
            var disks = engine.GetDisks(true, () => new List<PnpDiskNode>
            {
                new PnpDiskNode { DevicePath = @"\\?\synthetic-usb-disk", IsUsbConnected = true }
            });

            // Assert
            Assert.IsEmpty(disks);

            Assert.AreEqual(0, io.OpenDeviceCallCount);
        }

        /// <summary>
        /// Verifies descriptor-only USB evidence excludes a disk before deep probing.
        /// </summary>
        [TestMethod]
        public void UsbDescriptorIsCheckedBeforeDeepProbing()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                StorageDeviceDescriptorSucceeds = true,
                StorageDeviceDescriptor         = new StorageDeviceDescriptorInfo { BusType = StorageBusType.Usb }
            };

            var engine = new StorageDetectionEngine(io);

            // Act
            var disks = engine.GetDisks(true, () => new List<PnpDiskNode>
            {
                new PnpDiskNode { DevicePath = @"\\?\synthetic-unclassified-disk" }
            });

            // Assert
            Assert.IsEmpty(disks);

            Assert.IsGreaterThan(0, io.OpenDeviceCallCount);
        }

        /// <summary>
        /// Verifies that a USB exclusion change during enumeration takes effect on the next scan.
        /// </summary>
        [TestMethod]
        public void InProgressScanKeepsItsCapturedSetting()
        {
            // Arrange
            var platform = new UsbExclusionChangingPlatform
            {
                Disks = new List<StorageDevice>
                {
                    new StorageDevice
                    {
                        DevicePath     = @"\\?\synthetic-usb-disk",
                        IsUsbConnected = true
                    }
                }
            };

            using var storage = new StorageRuntime(platform) { ExcludeUsbDevices = false };

            platform.Runtime = storage;

            // Act
            var firstScan  = storage.GetDisks();
            var secondScan = storage.GetDisks();

            // Assert
            CollectionAssert.AreEqual(new[] { false, true }, platform.CapturedExclusionSettings);

            Assert.HasCount(1, firstScan);

            Assert.IsTrue(firstScan[0].IsUsbConnected);

            Assert.IsEmpty(secondScan);
        }

        /// <summary>
        /// Verifies that refresh plus wake-up skip excluded USB disks before requesting I/O.
        /// </summary>
        [TestMethod]
        public void ExcludedUsbDiskCannotBeRefreshedOrWoken()
        {
            // Arrange
            using var storage = new StorageRuntime(new StorageTestPlatform()) { ExcludeUsbDevices = true };

            var lastUpdated = DateTime.UtcNow.AddMinutes(-10);

            var device = new StorageDevice
            {
                DevicePath     = @"\\?\synthetic-usb-disk",
                IsUsbConnected = true,
                TransportKind  = StorageTransportKind.Nvme,
                LastUpdatedUtc = lastUpdated
            };

            // Act and assert
            Assert.IsFalse(storage.Refresh(device));
            Assert.IsFalse(storage.Refresh(device, false));
            Assert.IsFalse(storage.Refresh(device, true, true));
            Assert.IsFalse(storage.Refresh(device, true, true, true));
            Assert.IsFalse(storage.RefreshVolatileData(device));
            Assert.IsFalse(storage.RefreshPartitions(device));

            // Act
            storage.TryWakeUp(device);

            // Assert
            Assert.AreEqual(lastUpdated, device.LastUpdatedUtc);
            Assert.IsNull(device.PartitionsLastCheckedUtc);
        }

        /// <summary>
        /// Verifies that toggling USB exclusion produces removal or addition diffs. The source list remains intact.
        /// </summary>
        [TestMethod]
        public void SettingChangesRemoveAndRestoreUsbDisks()
        {
            // Arrange
            var source = new List<StorageDevice>
            {
                new StorageDevice { DeviceInstanceID = "fixed"             , ProductName = "Fixed disk" },
                new StorageDevice { DeviceInstanceID = @"USBSTOR\synthetic", ProductName = "USB disk", IsUsbConnected = true }
            };

            using var storage = new StorageRuntime(new StorageTestPlatform { Disks = source });

            var before = storage.GetDisks();

            // Act
            storage.ExcludeUsbDevices = true;
            var excluded = storage.GetDisks();
            var removed  = StorageDeviceDiffBuilder.Build(before, excluded);

            storage.ExcludeUsbDevices = false;
            var restored = storage.GetDisks();
            var added    = StorageDeviceDiffBuilder.Build(excluded, restored);

            // Assert
            Assert.HasCount(1, excluded);

            Assert.AreEqual("fixed", excluded[0].DeviceInstanceID);

            Assert.HasCount(1, removed.Removed);
            Assert.HasCount(1, added.Added);

            Assert.IsTrue(added.Added[0].IsUsbConnected);

            Assert.HasCount(2, source);
        }

        /// <summary>
        /// Verifies provider options apply USB exclusion before discovery, including resetting a previously enabled filter.
        /// </summary>
        /// <param name="excluded">Whether USB storage devices should be excluded.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void HardwareProviderUsesTheConfiguredUsbExclusion(bool excluded)
        {
            // Arrange
            var platform = new StorageTestPlatform
            {
                Disks = new List<StorageDevice>
                {
                    new StorageDevice { DeviceInstanceID = "fixed", ProductName = "Fixed disk", IsFiltered = true },
                    new StorageDevice { DeviceInstanceID = "usb", ProductName = "USB disk", IsUsbConnected = true }
                },
                IoControl = new StorageProbeTestIoControl { OpenDeviceSucceeds = false }
            };

            using var storage = new StorageRuntime(platform) { ExcludeUsbDevices = !excluded };

            var options = new StorageHardwareProviderOptions
            {
                EnableHardwareChangeMonitoring = false,
                ExcludeUsbDevices              = excluded,
                DeviceAccess                   = storage
            };

            // Act
            using var provider = new StorageHardwareProvider(options);

            options.ExcludeUsbDevices = !excluded;

            var hardware = provider.DiscoverStorageHardware();

            // Assert
            Assert.AreEqual(excluded, storage.ExcludeUsbDevices);
            Assert.HasCount(excluded ? 1 : 2, hardware);
            Assert.AreEqual("Fixed disk", hardware[0].Name);
        }

        /// <summary>
        /// Verifies provider options preserve USB exclusion when cloned and keep it disabled by default.
        /// </summary>
        [TestMethod]
        public void ProviderOptionsDefaultToUsbSupportAndCloneUsbExclusion()
        {
            // Arrange
            var options = new StorageHardwareProviderOptions();

            // Assert
            Assert.IsFalse(options.ExcludeUsbDevices);
            Assert.IsFalse(options.Clone().ExcludeUsbDevices);

            // Act
            options.ExcludeUsbDevices = true;

            var clone = options.Clone();

            options.ExcludeUsbDevices = false;

            // Assert
            Assert.IsTrue(clone.ExcludeUsbDevices);
        }

        /// <summary>
        /// Verifies the USB topology marker survives cloning and participates in change detection.
        /// </summary>
        [TestMethod]
        public void UsbConnectionStateIsClonedAndCompared()
        {
            // Arrange
            var device = new StorageDevice { IsUsbConnected = true };

            // Act
            var clone = StorageDeviceCloneHelper.Clone(device);

            // Assert
            Assert.IsTrue(clone.IsUsbConnected);
            Assert.IsFalse(StorageDeviceSnapshotComparer.AreDifferent(device, clone));

            // Act
            clone.IsUsbConnected = false;

            // Assert
            Assert.IsTrue(StorageDeviceSnapshotComparer.AreDifferent(device, clone));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Enables USB exclusion during synthetic disk enumeration.
        /// </summary>
        private sealed class UsbExclusionChangingPlatform : StorageTestPlatform
        {
            #region Properties

            /// <summary>
            /// Gets or sets the runtime whose setting is changed during enumeration.
            /// </summary>
            public StorageRuntime Runtime { get; set; }

            /// <summary>
            /// Gets the USB exclusion values passed to each enumeration.
            /// </summary>
            public List<bool> CapturedExclusionSettings { get; } = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public override List<StorageDevice> EnumerateRawDisks(bool excludeUsbDevices)
            {
                CapturedExclusionSettings.Add(excludeUsbDevices);
                Runtime.ExcludeUsbDevices = true;

                return base.EnumerateRawDisks(excludeUsbDevices);
            }

            #endregion
        }

        #endregion
    }
}
