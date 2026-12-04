// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Tests
{
    /// <summary>
    /// Verifies the deterministic storage facade and media-classification helpers.
    /// </summary>
    [TestClass]
    public sealed class StorageFacadeCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies cached-plan detection and volatile-state reset behavior.
        /// </summary>
        [TestMethod]
        public void CachedPlanAndVolatileResetCoverEveryState()
        {
            // Act and assert
            Assert.IsFalse(StorageRuntime.CanUseCachedProbePlanForRefresh(null));

            var device = new StorageDevice();

            Assert.IsFalse(StorageRuntime.CanUseCachedProbePlanForRefresh(device));

            device.ProbePlan = StorageProbePlan.CreateForFullProbe(device);

            Assert.IsFalse(StorageRuntime.CanUseCachedProbePlanForRefresh(device));

            device.ProbePlan.IsInitialized = true;

            Assert.IsTrue(StorageRuntime.CanUseCachedProbePlanForRefresh(device));

            device.SupportsSmart            = true;
            device.SmartVersionRaw          = 7;
            device.PredictsFailure          = true;
            device.PredictFailureVendorData = new byte[] { 1 };
            device.CapacitySource           = "source";

            StorageRuntime.ResetVolatileProbeData(device);

            Assert.IsFalse(device.SupportsSmart);

            Assert.AreEqual(0U, device.SmartVersionRaw);

            Assert.IsNull(device.PredictsFailure);

            Assert.AreEqual(0                            , device.PredictFailureVendorData.Length);
            Assert.AreEqual(0                            , device.SmartAttributes.Count          );
            Assert.AreEqual(SmartAttributeProfile.Unknown, device.SmartAttributeProfile          );
            Assert.AreEqual(0                            , device.ProbeTrace.Count               );

            Assert.IsNotNull(device.Nvme);

            Assert.AreEqual(string.Empty, device.CapacitySource);
        }

        /// <summary>
        /// Verifies single-device refresh guards, full refresh, and cached refresh behavior.
        /// </summary>
        [TestMethod]
        public void SingleDeviceProbeRefreshCoversGuardFullAndCachedPaths()
        {
            // Arrange
            var io = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            StorageRuntime.RefreshSingleDeviceProbeData(null, io, true);
            StorageRuntime.RefreshSingleDeviceProbeData(new StorageDevice(), null, true);

            var filtered = new StorageDevice
            {
                DevicePath    = "filtered",
                IsFiltered    = true,
                SupportsSmart = true
            };

            // Act and assert
            StorageRuntime.RefreshSingleDeviceProbeData(filtered, io, true);

            Assert.IsFalse(filtered.SupportsSmart);

            Assert.AreEqual(0, filtered.ProbeTrace.Count);

            var cached = new StorageDevice
            {
                DevicePath    = "cached",
                ProbeStrategy = ProbeStrategy.GenericStorageProbe,
                IsFiltered    = true
            };

            cached.ProbePlan               = StorageProbePlan.CreateForFullProbe(cached);
            cached.ProbePlan.IsInitialized = true;
            cached.ProbeTrace.Add("old");

            StorageRuntime.RefreshSingleDeviceProbeData(cached, io, false);

            Assert.AreEqual(0, cached.ProbeTrace.Count);

            Assert.IsTrue(cached.ProbePlan.IsInitialized);
        }

        /// <summary>
        /// Verifies media-watch merging, key selection, and dictionary comparison rules.
        /// </summary>
        [TestMethod]
        public void MediaWatchHelpersCoverNullDuplicateAndComparisonRules()
        {
            // Arrange
            var result = new List<StorageDevice>();
            var keys   = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var first  = new StorageDevice { DeviceInstanceID = "one", IsRemovable = true };
            var same   = new StorageDevice { DeviceInstanceID = "ONE", IsRemovable = true };

            var platform = new StorageTestPlatform();

            // Act and assert
            StorageRuntime.AddMediaWatchDevices(null, keys, new List<StorageDevice>(), platform);
            StorageRuntime.AddMediaWatchDevices(result, null, new List<StorageDevice>(), platform);
            StorageRuntime.AddMediaWatchDevices(result, keys, null, platform);
            StorageRuntime.AddMediaWatchDevices(
                result,
                keys,
                new List<StorageDevice> { null, new StorageDevice(), first, same },
                platform);

            Assert.AreEqual(1, result.Count);

            Assert.AreNotSame(first, result[0]);

            Assert.AreEqual("INSTANCE:ONE", StorageRuntime.GetMediaWatchKey(first));
            Assert.AreEqual(string.Empty  , StorageRuntime.GetMediaWatchKey(null) );

            var merged = StorageRuntime.MergeMediaWatchDevicesForMonitoring(
                new List<StorageDevice> { first },
                new List<StorageDevice> { same },
                platform);

            Assert.AreEqual(1, merged.Count);

            Assert.AreNotSame(same, merged[0]);

            var left = new Dictionary<string, bool?>(StringComparer.OrdinalIgnoreCase)
            {
                ["one"] = true,
                ["two"] = null
            };

            Assert.IsTrue (StorageRuntime.MediaStateDictionariesEqual(left, left));
            Assert.IsFalse(StorageRuntime.MediaStateDictionariesEqual(left, null));
            Assert.IsFalse(StorageRuntime.MediaStateDictionariesEqual(null, left));
            Assert.IsFalse(StorageRuntime.MediaStateDictionariesEqual(left, new Dictionary<string, bool?>()));
            Assert.IsFalse(StorageRuntime.MediaStateDictionariesEqual(
                left,
                new Dictionary<string, bool?> { ["one"] = true, ["other"] = null }));

            Assert.IsFalse(StorageRuntime.MediaStateDictionariesEqual(
                left,
                new Dictionary<string, bool?> { ["one"] = false, ["two"] = null }));

            Assert.IsTrue(StorageRuntime.MediaStateDictionariesEqual(
                left,
                new Dictionary<string, bool?> { ["one"] = true, ["two"] = null }));
        }

        /// <summary>
        /// Verifies USB card-reader classification from synthetic descriptors.
        /// </summary>
        [TestMethod]
        public void UsbMediaClassificationCoversEveryDecision()
        {
            // Act and assert
            Assert.IsFalse(StorageMediaPresenceMonitor.IsUsbMassStorageDevice(null));
            Assert.IsFalse(StorageMediaPresenceMonitor.IsUsbMassStorageDevice(new StorageDevice()));

            var usb = new StorageDevice { BusType = StorageBusType.Usb };

            Assert.IsFalse(StorageMediaPresenceMonitor.IsUsbMassStorageDevice(usb));

            usb.Usb.IsMassStorageLike = true;

            Assert.IsTrue(StorageMediaPresenceMonitor.IsUsbMassStorageDevice(usb));

            Assert.IsFalse(StorageMediaPresenceMonitor.IsUsbMassStorageCardReaderCandidate(null));
            Assert.IsFalse(StorageMediaPresenceMonitor.IsUsbMassStorageCardReaderCandidate(new StorageDevice()));

            var noMassStorage = new StorageDevice { TransportKind = StorageTransportKind.Usb };

            Assert.IsFalse(StorageMediaPresenceMonitor.IsUsbMassStorageCardReaderCandidate(noMassStorage));

            usb.Controller.Service = "different";

            Assert.IsFalse(StorageMediaPresenceMonitor.IsUsbMassStorageCardReaderCandidate(usb));

            usb.Controller.Service = ControllerServiceNames.UsbStor;
            usb.DisplayName        = "Multi card reader";

            Assert.IsTrue(StorageMediaPresenceMonitor.IsUsbMassStorageCardReaderCandidate(usb));

            usb.DisplayName = string.Empty;
            usb.Partitions.Add(new StoragePartitionInfo { VolumePath = "volume", MbrPartitionType = 0 });

            Assert.IsTrue(StorageMediaPresenceMonitor.IsUsbMassStorageCardReaderCandidate(usb));
        }

        /// <summary>
        /// Verifies card-reader text and empty pseudo-volume recognition edge cases.
        /// </summary>
        [TestMethod]
        public void CardReaderIndicatorsAndPseudoVolumesCoverAllInvalidShapes()
        {
            // Act and assert
            Assert.IsTrue(StorageMediaPresenceMonitor.HasCardReaderIndicator(
                new StorageDevice { DeviceDescription = "SD card slot" }));
            Assert.IsTrue(StorageMediaPresenceMonitor.HasCardReaderIndicator(
                new StorageDevice { ProductName = "MMC reader" }));

            Assert.IsFalse(StorageMediaPresenceMonitor.HasCardReaderIndicator(new StorageDevice()));

            Assert.IsFalse(StorageMediaPresenceMonitor.HasEmptyPseudoVolumeSignature(new StorageDevice()));

            AssertPseudoVolumeIsRejected(new StoragePartitionInfo { DriveLetter = ' ', PartitionLength = 1 });
            AssertPseudoVolumeIsRejected(new StoragePartitionInfo { DriveLetter = ' ', PartitionNumber = 1 });
            AssertPseudoVolumeIsRejected(new StoragePartitionInfo { DriveLetter = ' ', MbrPartitionType = 1 });
            AssertPseudoVolumeIsRejected(new StoragePartitionInfo { DriveLetter = ' ', MbrPartitionType = 0, GptPartitionType = Guid.NewGuid() });
            AssertPseudoVolumeIsRejected(new StoragePartitionInfo { DriveLetter = ' ', MbrPartitionType = 0, GptPartitionID = Guid.NewGuid() });

            var valid = new StorageDevice();

            valid.Partitions.Add(new StoragePartitionInfo { DriveLetter = 'E', MbrPartitionType = 0 });

            Assert.IsTrue(StorageMediaPresenceMonitor.HasEmptyPseudoVolumeSignature(valid));
        }

        /// <summary>
        /// Verifies enumeration plus refresh overloads with synthetic disks.
        /// </summary>
        [TestMethod]
        public void RuntimeEnumerationAndRefreshOverloadsUseConfiguredBoundaries()
        {
            // Arrange
            var fixedDisk = new StorageDevice
            {
                DeviceInstanceID = "fixed",
                DevicePath       = "fixed-path",
                ProductName      = "Fixed disk"
            };

            var emptyReader = new StorageDevice
            {
                DeviceInstanceID = "reader",
                IsRemovable      = true,
                ProductName      = "Reader"
            };

            var platform = new StorageTestPlatform
            {
                Disks     = new List<StorageDevice> { fixedDisk, emptyReader },
                IoControl = new StorageProbeTestIoControl { OpenDeviceSucceeds = false }
            };

            using var storage = new StorageRuntime(platform);

            // Act
            storage.EnumerateStorageState(storage.ExcludeUsbDevices, out var visible, out var watched, out var states);
            var disks = storage.GetDisks();

            // Assert
            Assert.AreEqual(1      , visible.Count              );
            Assert.AreEqual("fixed", visible[0].DeviceInstanceID);
            Assert.AreEqual(1      , watched.Count              );
            Assert.AreEqual(1      , states.Count               );
            Assert.AreEqual(1      , disks.Count                );

            // Arrange
            platform.Disks = null;

            var refresh = new StorageDevice
            {
                DevicePath = "missing",
                IsFiltered = true
            };

            // Act
            var emptyDisks = storage.EnumerateRawDisks(storage.ExcludeUsbDevices);
            _ = storage.Refresh(refresh, false, false, false);
            _ = storage.Refresh(refresh, false, false);
            _ = storage.RefreshPartitions(refresh);
            _ = storage.Refresh(refresh, false);
            _ = storage.Refresh(refresh);
            _ = storage.RefreshVolatileData(refresh);

            // Assert
            Assert.IsEmpty(emptyDisks);
            Assert.AreNotEqual(default, refresh.LastUpdatedUtc);

            Assert.ThrowsExactly<ArgumentNullException>(() => storage.RefreshPartitions(null));
        }

        /// <summary>
        /// Verifies that an idle refresh updates only the timestamp.
        /// </summary>
        [TestMethod]
        public void RefreshWithoutDueWorkDoesNotCreateTransportOrReplaceData()
        {
            // Arrange
            using var storage = new StorageRuntime(new StorageTestPlatform());
            var device        = StorageTestData.CreateDevice();

            var partitions      = device.Partitions;
            var smartAttributes = device.SmartAttributes;
            var smartLog        = device.Nvme.SmartLogData;

            var oldTimestamp = DateTime.UtcNow.AddHours(-1);

            device.LastUpdatedUtc = oldTimestamp;

            // Act
            var changed = storage.Refresh(device, false, false, false);

            // Assert
            Assert.IsFalse(changed);
            Assert.IsTrue(device.LastUpdatedUtc > oldTimestamp);

            Assert.AreSame(partitions, device.Partitions);
            Assert.AreSame(smartAttributes, device.SmartAttributes);
            Assert.AreSame(smartLog, device.Nvme.SmartLogData);
        }

        /// <summary>
        /// Verifies facade configuration validation, culture selection, and defensive snapshots.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void FacadePropertiesValidateAndReturnDefensiveState()
        {
            // Arrange
            var previousDelay   = Storage.MediaWatchLoopDelay;
            var previousCulture = Storage.ResourceCulture;

            // Act and assert
            try
            {
                Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Storage.MediaWatchLoopDelay = TimeSpan.Zero);

                Storage.MediaWatchLoopDelay = TimeSpan.FromMilliseconds(250);

                Assert.AreEqual(TimeSpan.FromMilliseconds(250), Storage.MediaWatchLoopDelay);

                var culture = System.Globalization.CultureInfo.GetCultureInfo("en-US");

                Storage.ResourceCulture = culture;

                Assert.AreSame(culture, Storage.ResourceCulture);

                Assert.IsNotNull(Storage.GetTextProvider());
                Assert.IsNotNull(Storage.GetTextProvider(null));
                Assert.IsNotNull(Storage.CurrentDisks);

                Assert.AreEqual(string.Empty, Storage.ResolveResourceBaseName(null));

                Assert.IsFalse(string.IsNullOrWhiteSpace(Storage.ResolveResourceBaseName(typeof(Storage).Assembly)));
            }
            finally
            {
                Storage.MediaWatchLoopDelay = previousDelay;
                Storage.ResourceCulture     = previousCulture;
            }
        }

        /// <summary>
        /// Verifies media presence fallbacks using raw verification, geometry, and partition layouts.
        /// </summary>
        [TestMethod]
        public void MediaPresenceUsesEveryPortableIoFallback()
        {
            // Arrange
            var candidate = new StorageDevice { DevicePath = "device", IsRemovable = true };
            int rawCallCount = 0;

            var layout = new DRIVE_LAYOUT_INFORMATION_EX_RAW
            {
                PartitionCount       = 1,
                PartitionInformation = new PARTITION_INFORMATION_EX_RAW { PartitionLength = 512 }
            };

            // Act
            var cannotOpen = StorageMediaPresenceMonitor.ReadMediaPresentState(candidate,
                new StorageProbeTestIoControl { OpenDeviceSucceeds = false });

            var verify = StorageMediaPresenceMonitor.ReadMediaPresentState(candidate,
                new StorageProbeTestIoControl { RawIoControlHandler = SucceedRawIoControl });

            var secondVerify = StorageMediaPresenceMonitor.ReadMediaPresentState(candidate,
                new StorageProbeTestIoControl
                {
                    RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
                    {
                        bytesReturned = 0;

                        return ++rawCallCount == 2;
                    }
                });

            var geometry = StorageMediaPresenceMonitor.ReadMediaPresentState(candidate,
                new StorageProbeTestIoControl
                {
                    DriveGeometrySucceeds = true,
                    DriveGeometry         = new DiskGeometryInfo { DiskSize = 512 }
                });

            var nonEmptyLayout = StorageMediaPresenceMonitor.ReadMediaPresentState(candidate,
                new StorageProbeTestIoControl
                {
                    DriveLayoutSucceeds = true,
                    DriveLayout         = MarshalExtensions.GetBytes(layout)
                });

            layout.PartitionInformation.PartitionLength = 0;

            var emptyLayout = StorageMediaPresenceMonitor.ReadMediaPresentState(candidate,
                new StorageProbeTestIoControl
                {
                    DriveLayoutSucceeds = true,
                    DriveLayout         = MarshalExtensions.GetBytes(layout)
                });

            // Assert
            Assert.IsFalse(cannotOpen);
            Assert.IsTrue(verify);
            Assert.IsTrue(secondVerify);
            Assert.IsTrue(geometry);
            Assert.IsTrue(nonEmptyLayout);
            Assert.IsFalse(emptyLayout);
        }

        /// <summary>
        /// Verifies that explicit monitoring starts a worker. A subscription starts a new worker after monitoring stops.
        /// Both workers receive the stop signal.
        /// </summary>
        [TestMethod]
        // Each of the two stops can join three workers for up to five seconds each.
        [Timeout(35_000)]
        public void MonitoringLifecycleStartsRefreshesAndStopsWithEmptyTopology()
        {
            // Arrange
            var platform = new StorageTestPlatform();
            using var storage = new StorageRuntime(platform);

            EventHandler<StorageDevicesChangedEventArgs> handler = static (_, _) => { };

            // Act
            storage.StartMonitoring();
            storage.RefreshCachedDisks();
            storage.StopMonitoring();

            var stopsAfterExplicitMonitoring = platform.MonitorStops;

            storage.DevicesChanged += handler;
            storage.DevicesChanged -= handler;

            // Assert
            Assert.IsEmpty(storage.CurrentDisks);

            Assert.AreEqual(2, platform.MonitorStarts);
            Assert.AreEqual(1, stopsAfterExplicitMonitoring);
            Assert.AreEqual(2, platform.MonitorStops);
        }

        /// <summary>
        /// Checks that a runtime's monitoring state and USB filter do not affect another instance.
        /// </summary>
        [TestMethod]
        public void StorageRuntimesKeepIndependentTopologyAndMonitoring()
        {
            // Arrange
            var fixedDisk = new StorageDevice { DeviceInstanceID = "fixed" };
            var usbDisk   = new StorageDevice { DeviceInstanceID = "usb", IsUsbConnected = true };

            var firstPlatform  = new StorageTestPlatform { Disks = new List<StorageDevice> { fixedDisk, usbDisk } };
            var secondPlatform = new StorageTestPlatform { Disks = new List<StorageDevice> { usbDisk } };

            using var first = new StorageRuntime(firstPlatform) { ExcludeUsbDevices = true };
            using var second = new StorageRuntime(secondPlatform);

            // Act
            first.StartMonitoring();
            second.StartMonitoring();

            first.StopMonitoring();
            second.StopMonitoring();

            // Assert
            Assert.AreEqual("fixed", first.CurrentDisks.Single().DeviceInstanceID);
            Assert.AreEqual("usb", second.CurrentDisks.Single().DeviceInstanceID);

            Assert.IsFalse(second.ExcludeUsbDevices);

            Assert.AreEqual(1, firstPlatform.MonitorStarts);
            Assert.AreEqual(1, secondPlatform.MonitorStarts);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that a pseudo-volume candidate is rejected.
        /// </summary>
        /// <param name="partition">The partition shape to verify.</param>
        private static void AssertPseudoVolumeIsRejected(StoragePartitionInfo partition)
        {
            var device = new StorageDevice();

            device.Partitions.Add(partition);

            Assert.IsFalse(StorageMediaPresenceMonitor.HasEmptyPseudoVolumeSignature(device));
        }

        /// <summary>
        /// Returns a successful raw I/O result for media-presence verification.
        /// </summary>
        private static bool SucceedRawIoControl(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            bytesReturned = response?.Length ?? 0;

            return true;
        }

        #endregion
    }
}
