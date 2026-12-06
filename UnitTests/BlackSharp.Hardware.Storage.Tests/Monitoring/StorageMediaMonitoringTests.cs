// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Partitions;

namespace BlackSharp.Hardware.Storage.Tests.Monitoring
{
    /// <summary>
    /// Verifies the behavior of storage media monitoring.
    /// </summary>
    [TestClass]
    public sealed class StorageMediaMonitoringTests
    {
        #region Public

        /// <summary>
        /// Verifies that the media monitor clones eligible devices and uses stable keys for their presence states.
        /// </summary>
        [TestMethod]
        public void MediaWatchExtractionAndSnapshotUseCandidatesStableKeysAndClones()
        {
            // Arrange
            var sd = new StorageDevice
            {
                DeviceInstanceID = "sd-slot",
                DevicePath       = string.Empty,
                TransportKind    = StorageTransportKind.Sd
            };

            var ordinary = new StorageDevice { DeviceInstanceID = "ordinary" };

            var noKey = new StorageDevice { TransportKind = StorageTransportKind.Mmc };

            // Act
            var extracted = StorageMediaPresenceMonitor.ExtractMediaWatchDevices(
                new List<StorageDevice> { sd, ordinary, null });

            // Assert
            Assert.AreEqual(1, extracted.Count);

            Assert.AreNotSame(sd, extracted[0]);

            Assert.AreEqual(0, StorageMediaPresenceMonitor.ExtractMediaWatchDevices(null).Count);

            var snapshot = StorageMediaPresenceMonitor.BuildStateSnapshot(
                new List<StorageDevice> { sd, ordinary, noKey, null });

            Assert.AreEqual(1    , snapshot.Count                                            );
            Assert.AreEqual(false, snapshot["INSTANCE:SD-SLOT"]                              );
            Assert.AreEqual(0    , StorageMediaPresenceMonitor.BuildStateSnapshot(null).Count);
        }

        /// <summary>
        /// Verifies that media filter uses cached states and retains unknown media.
        /// </summary>
        [TestMethod]
        public void MediaFilterUsesCachedStatesAndRetainsUnknownMedia()
        {
            // Arrange
            var absent  = CreateRemovable("absent");
            var present = CreateRemovable("present");
            var unknown = new StorageDevice { DeviceInstanceID = "unknown" };

            var devices = new List<StorageDevice> { absent, present, unknown };

            var states = new Dictionary<string, bool?>(StringComparer.OrdinalIgnoreCase)
            {
                ["INSTANCE:ABSENT"]  = false,
                ["INSTANCE:PRESENT"] = true,
                ["INSTANCE:UNKNOWN"] = null
            };

            // Act
            StorageMediaPresenceMonitor.FilterNoMediaDevices(devices, states);

            // Assert
            CollectionAssert.AreEqual(new[] { present, unknown }, devices);

            StorageMediaPresenceMonitor.FilterNoMediaDevices(null, states);
        }

        /// <summary>
        /// Verifies that media watch candidate covers transport bus controller service and removable rules.
        /// </summary>
        [TestMethod]
        public void MediaWatchCandidate_TransportAndRemovalRules()
        {
            // Act and assert
            Assert.IsFalse(StorageMediaPresenceMonitor.IsMediaWatchCandidate(null));

            Assert.IsTrue(StorageMediaPresenceMonitor.IsMediaWatchCandidate(
                new StorageDevice { TransportKind = StorageTransportKind.Sd }));
            Assert.IsTrue(StorageMediaPresenceMonitor.IsMediaWatchCandidate(
                new StorageDevice { TransportKind = StorageTransportKind.Mmc }));
            Assert.IsTrue(StorageMediaPresenceMonitor.IsMediaWatchCandidate(
                new StorageDevice { BusType = StorageBusType.Sd }));
            Assert.IsTrue(StorageMediaPresenceMonitor.IsMediaWatchCandidate(
                new StorageDevice { BusType = StorageBusType.Mmc }));

            var realtek = new StorageDevice();

            realtek.Controller.Family = StorageControllerFamily.RealtekSd;

            Assert.IsTrue(StorageMediaPresenceMonitor.IsMediaWatchCandidate(realtek));
            Assert.IsTrue(StorageMediaPresenceMonitor.IsMediaWatchCandidate(
                new StorageDevice { IsRemovable = true }));

            foreach (var service in new[] { ControllerServiceNames.RtsUer, ControllerServiceNames.SdStor })
            {
                var device = new StorageDevice();

                device.Controller.Service = service;

                Assert.IsTrue(StorageMediaPresenceMonitor.IsMediaWatchCandidate(device));
            }

            Assert.IsFalse(StorageMediaPresenceMonitor.IsMediaWatchCandidate(new StorageDevice()));
        }

        /// <summary>
        /// Verifies that USB card reader candidates use pseudo volume and text indicators.
        /// </summary>
        [TestMethod]
        public void UsbCardReaderCandidatesUsePseudoVolumeAndTextIndicators()
        {
            // Arrange
            var pseudoVolume = CreateUsbMassStorage();

            // Act
            pseudoVolume.Partitions.Add(new StoragePartitionInfo
            {
                PartitionNumber  = 0,
                PartitionLength  = 0,
                DriveLetter      = 'X',
                MbrPartitionType = 0
            });

            // Assert
            Assert.IsTrue(StorageMediaPresenceMonitor.IsMediaWatchCandidate(pseudoVolume));

            var textMarker = CreateUsbMassStorage();

            textMarker.DisplayName = "Generic SD Card Reader";

            Assert.IsTrue(StorageMediaPresenceMonitor.IsMediaWatchCandidate(textMarker));

            var noMarker = CreateUsbMassStorage();

            Assert.IsFalse(StorageMediaPresenceMonitor.IsMediaWatchCandidate(noMarker));

            var wrongService = CreateUsbMassStorage();

            wrongService.Controller.Service = "other";
            wrongService.DisplayName        = "card reader";

            Assert.IsFalse(StorageMediaPresenceMonitor.IsMediaWatchCandidate(wrongService));

            var nonUsb = new StorageDevice();

            nonUsb.Usb.IsMassStorageLike = true;
            nonUsb.DisplayName           = "card reader";

            Assert.IsFalse(StorageMediaPresenceMonitor.IsMediaWatchCandidate(nonUsb));
        }

        /// <summary>
        /// Verifies media-state results for ineligible devices and an empty path.
        /// </summary>
        [TestMethod]
        public void MediaStateReturnsNullForNonCandidateAndFalseWithoutPath()
        {
            // Act and assert
            Assert.IsNull(StorageMediaPresenceMonitor.GetMediaPresentState(null));
            Assert.IsNull(StorageMediaPresenceMonitor.GetMediaPresentState(new StorageDevice()));

            Assert.AreEqual(
                false,
                StorageMediaPresenceMonitor.GetMediaPresentState(
                    new StorageDevice { TransportKind = StorageTransportKind.Sd }));
        }

        /// <summary>
        /// Verifies that Linux media helpers parse block names files and partition sizes.
        /// </summary>
        [TestMethod]
        public void LinuxMediaHelpersParseBlockNamesFilesAndPartitionSizes()
        {
            // Act and assert
            Assert.AreEqual("nvme0n1"   , StorageMediaPresenceMonitor.TrimLinuxPartitionSuffix("nvme0n1p3")        );
            Assert.AreEqual("mmcblk0"   , StorageMediaPresenceMonitor.TrimLinuxPartitionSuffix("mmcblk0p2")        );
            Assert.AreEqual("sda"       , StorageMediaPresenceMonitor.TrimLinuxPartitionSuffix("sda12")            );
            Assert.AreEqual("disk"      , StorageMediaPresenceMonitor.TrimLinuxPartitionSuffix("disk")             );
            Assert.AreEqual(string.Empty, StorageMediaPresenceMonitor.TrimLinuxPartitionSuffix(string.Empty)       );
            Assert.AreEqual(string.Empty, StorageMediaPresenceMonitor.GetLinuxBlockNameFromSysfsPath("no-marker")  );
            Assert.AreEqual(string.Empty, StorageMediaPresenceMonitor.GetLinuxBlockNameFromDevicePath(string.Empty));
            Assert.AreEqual(string.Empty, StorageMediaPresenceMonitor.GetLinuxDevicePath(null)                     );

            var root      = Path.Combine(Path.GetTempPath(), "blacksharp-storage-media-" + Guid.NewGuid().ToString("N"));
            var partition = Path.Combine(root              , "sda1"                                                    );

            try
            {
                Directory.CreateDirectory(partition);

                File.WriteAllText(Path.Combine(partition, "partition"), "1"  );
                File.WriteAllText(Path.Combine(partition, "size")     , "128");

                var numberFile = Path.Combine(root, "number");

                File.WriteAllText(numberFile, "42\n");

                Assert.IsTrue(StorageMediaPresenceMonitor.TryReadLinuxUnsignedInteger(numberFile, out var value));

                Assert.AreEqual(42UL, value);

                Assert.IsTrue(StorageMediaPresenceMonitor.HasLinuxPartitionWithSize(root));

                var device = new StorageDevice { DevicePath = numberFile };

                Assert.AreEqual(numberFile, StorageMediaPresenceMonitor.GetLinuxDevicePath(device));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }

            Assert.IsFalse(StorageMediaPresenceMonitor.TryReadLinuxUnsignedInteger("missing", out _));
            Assert.IsFalse(StorageMediaPresenceMonitor.HasLinuxPartitionWithSize("missing"));
        }

        /// <summary>
        /// Verifies that Linux change monitor name rules and signal helpers are deterministic.
        /// </summary>
        [TestMethod]
        public void LinuxChangeMonitorNameRulesAndSignalHelpersAreDeterministic()
        {
            // Act and assert
            foreach (var name in new[] { "sda", "sda1", "nvme0n1", "nvme0n1p1", "mmcblk0", "vdz9", "xvda" })
            {
                Assert.IsTrue(LinuxStorageDeviceChangeMonitor.IsRelevantBlockOrPartitionName(name), name);
            }

            foreach (var name in new[] { null, string.Empty, "loop0", "ram0", "dm-0", "md0", "fd0", "random" })
            {
                Assert.IsFalse(LinuxStorageDeviceChangeMonitor.IsRelevantBlockOrPartitionName(name), name);
            }

            Assert.IsTrue(LinuxStorageDeviceChangeMonitor.IsRelevantDevDiskDirectory("by-id"));
            Assert.IsTrue(LinuxStorageDeviceChangeMonitor.IsRelevantDevDiskEntry("disk-link"));

            Assert.IsFalse(LinuxStorageDeviceChangeMonitor.IsRelevantDevDiskEntry(string.Empty));

            Assert.IsTrue(LinuxStorageDeviceChangeMonitor.IsRelevantSysBlockEntry("sda"));

            Assert.IsFalse(LinuxStorageDeviceChangeMonitor.IsRelevantChange(
                string.Empty,
                new Predicate<string>(_ => true)));
            Assert.IsFalse(LinuxStorageDeviceChangeMonitor.IsRelevantChange("sda", null));

            Assert.IsTrue(LinuxStorageDeviceChangeMonitor.IsRelevantChange("sda", new Predicate<string>(_ => true)));

            Assert.AreEqual("nvme0n1", LinuxStorageDeviceChangeMonitor.TrimLinuxPartitionSuffix("nvme0n1p2"));
            Assert.AreEqual("sda"    , LinuxStorageDeviceChangeMonitor.TrimLinuxPartitionSuffix("sda9")     );

            var first = new HashSet<string>(StringComparer.Ordinal) { "a", "b" };

            var same = new HashSet<string>(StringComparer.Ordinal) { "b", "a" };

            var other = new HashSet<string>(StringComparer.Ordinal) { "a" };

            Assert.IsTrue(LinuxStorageDeviceChangeMonitor.SetEquals(first, same));

            Assert.IsFalse(LinuxStorageDeviceChangeMonitor.SetEquals(first, other));
            Assert.IsFalse(LinuxStorageDeviceChangeMonitor.SetEquals(null, other));

            using var signal = new AutoResetEvent(false);

            LinuxStorageDeviceChangeMonitor.SignalPossibleChange(signal);

            Assert.IsTrue(signal.WaitOne(0));

            LinuxStorageDeviceChangeMonitor.SignalPossibleChange((AutoResetEvent)null);
        }

        /// <summary>
        /// Verifies native monitor stop requests and rate limiting in the idle state.
        /// </summary>
        [TestMethod]
        public void NativeMonitorStopRequestsAndRateLimiterAreSafeWithoutRunningMonitor()
        {
            // Arrange
            using var stopped      = new ManualResetEvent(true);
            using var rescanSignal = new AutoResetEvent(false);

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => WindowsStorageDeviceChangeMonitor.Run(null, rescanSignal));
            Assert.ThrowsExactly<ArgumentNullException>(() => WindowsStorageDeviceChangeMonitor.Run(stopped, null));

            WindowsStorageDeviceChangeMonitor.RequestStop();

            Assert.AreEqual(
                IntPtr.Zero,
                WindowsStorageDeviceChangeMonitor.RegisterDeviceInterfaceNotification(Guid.NewGuid()));

            WindowsStorageDeviceChangeMonitor.UnregisterStorageNotifications();
            WindowsStorageDeviceChangeMonitor.ResetState();

            Assert.AreEqual(IntPtr.Zero, WindowsStorageDeviceChangeMonitor.GetMessageWindow());

            Assert.IsNull(WindowsStorageDeviceChangeMonitor.GetRescanSignal());

            var limiter = new LinuxStorageDeviceChangeMonitor.SignalRateLimiter();
            var nowUtc  = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.IsTrue(limiter.TryAccept(nowUtc));
            Assert.IsFalse(limiter.TryAccept(nowUtc.AddMilliseconds(499)));
            Assert.IsTrue(limiter.TryAccept(nowUtc.AddMilliseconds(500)));

            using var signal = new AutoResetEvent(false);

            var gate = new LinuxStorageDeviceChangeMonitor.PossibleChangeSignalGate(signal);

            gate.Signal();

            Assert.IsTrue(signal.WaitOne(0));
        }

        /// <summary>
        /// Verifies that a device change wakes a registered scan.
        /// </summary>
        [TestMethod]
        public void StorageChangeSignalWakesAnActiveRuntime()
        {
            // Arrange
            using var signal = new AutoResetEvent(false);

            // Act
            SystemStoragePlatform.SignalStorageChange(signal);

            // Assert
            Assert.IsTrue(signal.WaitOne(0));
        }

        /// <summary>
        /// Verifies that storage change notifications tolerate a missing or disposed signal.
        /// </summary>
        [TestMethod]
        public void StorageChangeSignalToleratesAnInactiveRuntime()
        {
            // Arrange
            using var signal = new AutoResetEvent(false);

            signal.Dispose();

            // Act
            SystemStoragePlatform.SignalStorageChange(signal);
            SystemStoragePlatform.SignalStorageChange(null);

            // Assert
            Assert.IsTrue(signal.SafeWaitHandle.IsClosed);
        }

        /// <summary>
        /// Verifies that Linux change monitor helpers handle missing and temporary paths.
        /// </summary>
        [TestMethod]
        public void LinuxChangeMonitorHelpersHandleMissingAndTemporaryPaths()
        {
            // Arrange
            var target = new HashSet<string>(StringComparer.Ordinal);

            var missingPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

            // Act and assert
            LinuxStorageDeviceChangeMonitor.AddDevDiskDirectorySnapshot(target, missingPath);

            Assert.IsEmpty(target);

            Assert.AreEqual(0, LinuxStorageDeviceChangeMonitor.ReadPartitionSignatures(missingPath).Count);
            Assert.AreEqual(string.Empty, LinuxStorageDeviceChangeMonitor.ReadFileString(missingPath));

            foreach (var name in new[] { null, string.Empty, "loop0", "ram0", "zram0", "dm-1", "md2", "fd0" })
            {
                Assert.IsTrue(LinuxStorageDeviceChangeMonitor.ShouldSkipSysBlockDevice(name), name);
            }

            Assert.IsFalse(LinuxStorageDeviceChangeMonitor.ShouldSkipSysBlockDevice("sda"));

            var lastForcedRescanUtc = DateTime.MinValue;
            var nowUtc              = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.IsTrue(LinuxStorageDeviceChangeMonitor.CanForceRescanForWatcherEvent(ref lastForcedRescanUtc, nowUtc));
            Assert.IsFalse(LinuxStorageDeviceChangeMonitor.CanForceRescanForWatcherEvent(ref lastForcedRescanUtc, nowUtc.AddMilliseconds(1999)));
            Assert.IsTrue(LinuxStorageDeviceChangeMonitor.CanForceRescanForWatcherEvent(ref lastForcedRescanUtc, nowUtc.AddMilliseconds(2000)));

            using var auto = new AutoResetEvent(true);

            LinuxStorageDeviceChangeMonitor.DrainSignal(auto);

            Assert.IsFalse(auto.WaitOne(0));

            LinuxStorageDeviceChangeMonitor.DrainSignal(null);

            var root = Path.Combine(Path.GetTempPath(), "blacksharp-storage-watch-" + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(root);

                using var signal = new AutoResetEvent(false);

                var watcher = LinuxStorageDeviceChangeMonitor.CreateWatcher(
                    root,
                    new Predicate<string>(name => name == "sda"),
                    new LinuxStorageDeviceChangeMonitor.PossibleChangeSignalGate(signal));

                Assert.IsNotNull(watcher);

                LinuxStorageDeviceChangeMonitor.DisposeWatcher(watcher);
                LinuxStorageDeviceChangeMonitor.DisposeWatcher(null);

                LinuxStorageDeviceChangeMonitor.DisposeWatchers(new List<FileSystemWatcher>());
                LinuxStorageDeviceChangeMonitor.DisposeWatchers(null);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create removable.
        /// </summary>
        /// <param name="instanceID">The instance ID used by the operation.</param>
        /// <returns>A new removable instance.</returns>
        private static StorageDevice CreateRemovable(string instanceID)
        {
            return new StorageDevice
            {
                DeviceInstanceID = instanceID,
                IsRemovable      = true,
                DevicePath       = string.Empty
            };
        }

        /// <summary>
        /// Verifies that create USB mass storage.
        /// </summary>
        /// <returns>A new USB mass storage instance.</returns>
        private static StorageDevice CreateUsbMassStorage()
        {
            var device = new StorageDevice
            {
                TransportKind = StorageTransportKind.Usb,
                BusType       = StorageBusType.Usb
            };

            device.Usb.IsMassStorageLike = true;
            device.Controller.Service    = ControllerServiceNames.UsbStor;

            return device;
        }

        #endregion
    }
}
