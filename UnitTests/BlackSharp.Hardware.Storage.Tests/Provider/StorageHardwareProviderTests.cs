// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Provider;

namespace BlackSharp.Hardware.Storage.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of storage hardware provider.
    /// </summary>
    [TestClass]
    public sealed class StorageHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that provider implements all hardware contracts.
        /// </summary>
        [TestMethod]
        public void ProviderImplementsAllHardwareContracts()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareProvider                       ).IsAssignableFrom(typeof(StorageHardwareProvider)));
            Assert.IsTrue(typeof(IHardwareBatchRefreshProvider           ).IsAssignableFrom(typeof(StorageHardwareProvider)));
            Assert.IsTrue(typeof(IHardwareRediscoveryNotifier            ).IsAssignableFrom(typeof(StorageHardwareProvider)));
            Assert.IsTrue(typeof(IHardwareChangeNotifier<StorageHardware>).IsAssignableFrom(typeof(StorageHardwareProvider)));
            Assert.IsTrue(typeof(IDisposable                             ).IsAssignableFrom(typeof(StorageHardwareProvider)));
        }

        /// <summary>
        /// Verifies sorted, deduplicated discovery of devices with stable identities.
        /// </summary>
        [TestMethod]
        public void DiscoverySortsDeduplicatesAndSkipsDevicesWithoutIdentity()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            var second    = StorageTestData.CreateDevice(2);
            var first     = StorageTestData.CreateDevice(1);
            var duplicate = StorageTestData.CreateDevice(99, first.DeviceInstanceID.ToLowerInvariant());

            duplicate.DisplayName = "Duplicate";

            access.Disks.Add(second);
            access.Disks.Add(new StorageDevice { DisplayName = "No identity" });
            access.Disks.Add(duplicate);
            access.Disks.Add(first);
            access.Disks.Add(null);

            using var provider = CreateProvider(access);

            // Act
            var hardware = provider.DiscoverStorageHardware();

            // Assert
            CollectionAssert.AreEqual(
                new[] { "BlackSharp Test NVMe 1", "BlackSharp Test NVMe 2" },
                hardware.Select(item => item.Name).ToArray());
            Assert.AreEqual(2                        , provider.Hardware.Count                      );
            Assert.AreEqual(1                        , provider.GetPerformanceMeasurements().Count  );
            Assert.AreEqual(
                nameof(IStorageDeviceAccess.GetDisks),
                provider.GetPerformanceMeasurements()[0].Name);
        }

        /// <summary>
        /// Verifies that rediscovery reuses retained storage devices and raises events for additions or removals.
        /// </summary>
        [TestMethod]
        public void DiscoveryKeepsStableInstancesAndRaisesAddedAndRemovedEvents()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            var first  = StorageTestData.CreateDevice(1);
            var second = StorageTestData.CreateDevice(2);

            access.Disks.Add(first);

            using var provider = CreateProvider(access);

            var changes = new List<HardwareChangedEventArgs<StorageHardware>>();

            provider.HardwareChanged += (_, change) => changes.Add(change);

            // Act
            var original = provider.DiscoverStorageHardware().Single();

            // Assert
            Assert.AreEqual(0, changes.Count);

            first.Partitions[0].AvailableFreeSpaceBytes = 200UL * StorageTestData.Gigabyte;

            access.Disks.Add(second);

            var afterAdd = provider.DiscoverStorageHardware();

            Assert.AreSame(original, afterAdd.Single(item => item.SerialNumber == "SERIAL-1"));

            Assert.AreEqual(300_000_000_000d        , original.Sensors.Single(item => item.Name == "Free Space").Value);
            Assert.AreEqual(1                       , changes.Count                                                   );
            Assert.AreEqual(HardwareChangeType.Added, changes[0].ChangeType                                           );
            Assert.AreEqual("SERIAL-2"              , changes[0].Hardware.SerialNumber                                );

            access.Disks.Remove(first);

            var afterRemove = provider.DiscoverStorageHardware();

            Assert.AreEqual(2                         , changes.Count        );
            Assert.AreEqual(HardwareChangeType.Removed, changes[1].ChangeType);

            Assert.AreSame(original, changes[1].Hardware);

            Assert.AreEqual("SERIAL-2", afterRemove.Single().SerialNumber);
        }

        /// <summary>
        /// Verifies that discovery failure preserves last known hardware.
        /// </summary>
        [TestMethod]
        public void DiscoveryFailurePreservesLastKnownHardware()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            access.Disks.Add(StorageTestData.CreateDevice());

            using var provider = CreateProvider(access);

            var original = provider.DiscoverStorageHardware().Single();
            int changes  = 0;

            provider.HardwareChanged += (_, _) => ++changes;
            access.ThrowOnGetDisks = true;

            // Act
            var retained = provider.DiscoverStorageHardware().Single();

            // Assert
            Assert.AreSame(original, retained);

            Assert.AreEqual(0, changes);
        }

        /// <summary>
        /// Verifies independent delivery to typed subscribers after a callback failure.
        /// </summary>
        [TestMethod]
        public void TypedSubscriberFailureDoesNotInterruptOtherSubscribers()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            access.Disks.Add(StorageTestData.CreateDevice(1));

            using var provider = CreateProvider(access);

            provider.DiscoverStorageHardware();

            provider.HardwareChanged += (_, _) => throw new InvalidOperationException();

            int successfulCalls = 0;

            provider.HardwareChanged += (_, _) => ++successfulCalls;

            // Act
            access.Disks.Add(StorageTestData.CreateDevice(2));

            // Assert
            Assert.AreEqual(2, provider.DiscoverStorageHardware().Count);
            Assert.AreEqual(1, successfulCalls                         );
        }

        /// <summary>
        /// Verifies that a device change updates the provider's storage list.
        /// The provider reports the addition and requests rediscovery.
        /// </summary>
        [TestMethod]
        public void DeviceChangeEventUpdatesHardwareAndRaisesChangesAndRequest()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            var first  = StorageTestData.CreateDevice(1);
            var second = StorageTestData.CreateDevice(2);

            access.Disks.Add(first);

            using var provider = CreateProvider(access, true);

            // Act
            provider.DiscoverStorageHardware();

            int typedCalls              = 0;
            int rediscoveryRequestCalls = 0;

            // Assert
            provider.HardwareChanged += (_, change) =>
            {
                Assert.AreEqual(HardwareChangeType.Added, change.ChangeType);

                ++typedCalls;
            };

            provider.RediscoveryRequested += (_, _) =>
            {
                ++rediscoveryRequestCalls;
                throw new InvalidOperationException();
            };

            provider.RediscoveryRequested += (_, _) => ++rediscoveryRequestCalls;

            access.RaiseDevicesChanged(new StorageDevicesChangedEventArgs
            {
                Current = new List<StorageDevice> { first, second },
            });

            Assert.AreEqual(1, typedCalls             );
            Assert.AreEqual(2, rediscoveryRequestCalls);
            Assert.AreEqual(2, provider.Hardware.Count);
        }

        /// <summary>
        /// Verifies that newly detected Intel RAID ancestry updates an existing disk.
        /// </summary>
        [TestMethod]
        public void DeviceChangePublishesIntelRaidAncestryToExistingHardware()
        {
            // Arrange
            var access   = new FakeStorageDeviceAccess();
            var previous = StorageTestData.CreateDevice();
            var current  = StorageDeviceCloneHelper.Clone(previous);

            current.Controller.HasIntelRaidAncestor = true;
            access.Disks.Add(previous);

            using var provider = CreateProvider(access, true);
            var hardware       = provider.DiscoverStorageHardware().Single();

            // Act
            var changes = StorageDeviceDiffBuilder.Build(new List<StorageDevice> { previous }, new List<StorageDevice> { current });

            if (changes.HasChanges)
            {
                access.RaiseDevicesChanged(changes);
            }

            // Assert
            Assert.HasCount(1, changes.Updated);
            Assert.AreSame(hardware, provider.Hardware.Single());

            Assert.IsTrue(hardware.Snapshot.Controller.HasIntelRaidAncestor);
            Assert.IsFalse(ControllerServiceProbeRules.AllowsNvmeDeviceProtocolQuery(hardware.Snapshot));
        }

        /// <summary>
        /// Verifies that disposal from a change subscriber stops the rest of the publication.
        /// </summary>
        [TestMethod]
        public void DeviceChangeStopsPublishingWhenSubscriberDisposesProvider()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();
            var first = StorageTestData.CreateDevice(1);

            access.Disks.Add(first);

            using var provider = CreateProvider(access, true);
            provider.DiscoverStorageHardware();

            int disposalHandlerCalls = 0;
            int laterHandlerCalls    = 0;
            int rediscoveryRequests  = 0;

            provider.HardwareChanged += (_, _) =>
            {
                ++disposalHandlerCalls;

                provider.Dispose();
            };

            provider.HardwareChanged      += (_, _) => ++laterHandlerCalls;
            provider.RediscoveryRequested += (_, _) => ++rediscoveryRequests;

            // Act
            access.RaiseDevicesChanged(new StorageDevicesChangedEventArgs
            {
                Current = new List<StorageDevice> { first, StorageTestData.CreateDevice(2), StorageTestData.CreateDevice(3) },
            });

            // Assert
            Assert.AreEqual(1, disposalHandlerCalls);
            Assert.AreEqual(0, laterHandlerCalls);
            Assert.AreEqual(0, rediscoveryRequests);
            Assert.AreEqual(1, access.UnsubscriptionCount);
        }

        /// <summary>
        /// Verifies that unsubscription can wait for an in-flight device callback to return.
        /// </summary>
        [TestMethod]
        public void DisposeAllowsDeviceCallbackToFinishDuringUnsubscription()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();
            using var provider = CreateProvider(access, true);

            Task callback = null;
            bool callbackCompleted = false;

            access.DeviceChangeUnsubscriptionAction = handler =>
            {
                callback = Task.Factory.StartNew(
                    () => handler(access, new StorageDevicesChangedEventArgs()),
                    CancellationToken.None,
                    TaskCreationOptions.LongRunning,
                    TaskScheduler.Default);

                callbackCompleted = callback.Wait(TimeSpan.FromSeconds(15));
            };

            // Act
            provider.Dispose();

            // Assert
            Assert.IsNotNull(callback);

            Assert.IsTrue(callback.Wait(TimeSpan.FromSeconds(15)));
            Assert.IsTrue(callbackCompleted);

            Assert.AreEqual(0, access.GetDisksCount);
        }

        /// <summary>
        /// Verifies enumeration fallback for a device-change event with an empty snapshot.
        /// </summary>
        [TestMethod]
        public void DeviceChangeWithoutCurrentSnapshotFallsBackToEnumeration()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            access.Disks.Add(StorageTestData.CreateDevice(1));

            using var provider = CreateProvider(access, true);

            provider.DiscoverStorageHardware();

            access.Disks.Add(StorageTestData.CreateDevice(2));

            int rediscoveryRequests = 0;

            provider.RediscoveryRequested += (_, _) => ++rediscoveryRequests;

            // Act
            access.RaiseDevicesChanged(new StorageDevicesChangedEventArgs
            {
                Current = null,
            });

            // Assert
            Assert.AreEqual(2, provider.Hardware.Count);
            Assert.AreEqual(1, rediscoveryRequests    );
            Assert.AreEqual(2, access.GetDisksCount   );
        }

        /// <summary>
        /// Verifies that batch refresh ignores foreign and null hardware.
        /// </summary>
        [TestMethod]
        public void BatchRefreshIgnoresForeignAndNullHardware()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            access.Disks.Add(StorageTestData.CreateDevice());

            using var provider = CreateProvider(access);

            var storage = provider.DiscoverStorageHardware().Single();

            provider.RefreshHardware(new IHardware[]
            {
                new ForeignHardware(),
                storage,
                null,
            });

            // Act
            provider.RefreshHardware(null);

            // Assert
            Assert.AreEqual(1                , access.RefreshCalls.Count                                               );
            Assert.AreEqual(storage.StableKey, StorageDeviceIdentityMatcher.GetStableKey(access.RefreshCalls[0].Device));
        }

        /// <summary>
        /// Verifies that failed hardware instance is replaced on next discovery.
        /// </summary>
        [TestMethod]
        public void FailedHardwareInstanceIsReplacedOnNextDiscovery()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            access.Disks.Add(StorageTestData.CreateDevice());

            using var provider = CreateProvider(access);

            var original = provider.DiscoverStorageHardware().Single();

            access.ThrowOnRefresh = true;

            // Act
            provider.RefreshStorageHardware(new[] { original });

            // Assert
            Assert.IsFalse(original.LastRefreshSucceeded);

            access.ThrowOnRefresh = false;

            var replacement = provider.DiscoverStorageHardware().Single();

            Assert.AreNotSame(original, replacement);

            Assert.IsTrue(replacement.LastRefreshSucceeded);

            Assert.AreEqual(original.ID, replacement.ID);
        }

        /// <summary>
        /// Verifies that monitoring subscription and dispose follow options.
        /// </summary>
        [TestMethod]
        public void MonitoringSubscriptionAndDisposeFollowOptions()
        {
            // Arrange
            var monitoredAccess = new FakeStorageDeviceAccess();

            var monitored = new StorageHardwareProvider(
                monitoredAccess,
                new StorageHardwareProviderOptions
                {
                    EnableHardwareChangeMonitoring = true,
                });

            // Act and assert
            Assert.AreEqual(1, monitoredAccess.SubscriptionCount);

            monitored.Dispose();
            monitored.Dispose();

            Assert.AreEqual(1, monitoredAccess.UnsubscriptionCount);

            Assert.ThrowsExactly<ObjectDisposedException>(
                () => monitored.DiscoverStorageHardware());
            Assert.ThrowsExactly<ObjectDisposedException>(
                () => monitored.RefreshStorageHardware(Array.Empty<StorageHardware>()));

            var passiveAccess = new FakeStorageDeviceAccess();

            using var passive = CreateProvider(passiveAccess, false);

            Assert.AreEqual(0, passiveAccess.SubscriptionCount  );
            Assert.AreEqual(0, passiveAccess.UnsubscriptionCount);
        }

        /// <summary>
        /// Verifies that constructor validates access and options.
        /// </summary>
        [TestMethod]
        public void Constructor_ValidatesAccessAndOptions()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new StorageHardwareProvider((IStorageDeviceAccess)null, null));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => new StorageHardwareProvider(
                    new FakeStorageDeviceAccess(),
                    new StorageHardwareProviderOptions
                    {
                        SmartUpdateCycleInterval = 0,
                    }));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create provider.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="enableMonitoring">The enable monitoring used by the operation.</param>
        /// <returns>A new provider instance.</returns>
        private static StorageHardwareProvider CreateProvider(FakeStorageDeviceAccess access, bool enableMonitoring = false)
        {
            return new StorageHardwareProvider(
                access,
                new StorageHardwareProviderOptions
                {
                    EnableHardwareChangeMonitoring = enableMonitoring,
                });
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the foreign hardware implementation used by the hardware monitoring system.
        /// </summary>
        sealed class ForeignHardware : IHardware
        {
            #region Properties

            /// <inheritdoc/>
            public string ID => "Foreign";

            /// <inheritdoc/>
            public string Name => "Foreign";

            /// <inheritdoc/>
            public string Manufacturer => string.Empty;

            /// <inheritdoc/>
            public string Model => string.Empty;

            /// <inheritdoc/>
            public string SerialNumber => string.Empty;

            /// <inheritdoc/>
            public HardwareType HardwareType => HardwareType.Unknown;

            /// <inheritdoc/>
            public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

            /// <inheritdoc/>
            public IReadOnlyList<ISensor> Sensors => Array.Empty<ISensor>();

            /// <inheritdoc/>
            public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Refresh()
            {
            }

            #endregion
        }

        #endregion
    }
}
