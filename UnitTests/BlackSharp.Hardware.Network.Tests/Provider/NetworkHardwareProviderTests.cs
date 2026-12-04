// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Network.Models;
using BlackSharp.Hardware.Network.Provider;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of network hardware provider.
    /// </summary>
    [TestClass]
    public sealed class NetworkHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that default filtering excludes loopback and tunnel.
        /// </summary>
        [TestMethod]
        public void DiscoverNetworkHardware_DefaultFilteringExcludesLoopbackAndTunnel()
        {
            // Arrange
            var active   = NetworkTestData.CreateSnapshot("active"  , "Active"  );
            var inactive = NetworkTestData.CreateSnapshot("inactive", "Inactive");

            inactive.OperationalStatus = OperationalStatus.Down;

            var virtualAdapter = NetworkTestData.CreateSnapshot("virtual", "Virtual");

            virtualAdapter.IsVirtual = true;

            var loopback = NetworkTestData.CreateSnapshot("loopback", "Loopback");

            loopback.InterfaceType = NetworkInterfaceType.Loopback;
            loopback.IsVirtual     = true;

            var tunnel = NetworkTestData.CreateSnapshot("tunnel", "Tunnel");

            tunnel.InterfaceType = NetworkInterfaceType.Tunnel;
            tunnel.IsVirtual     = true;

            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(active, inactive, virtualAdapter, loopback, tunnel);

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            // Act
            var hardware = provider.DiscoverNetworkHardware();

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "Active", "Inactive", "Virtual" },
                hardware.Select(item => item.Name).ToArray());
        }

        /// <summary>
        /// Verifies that filtering options can restrict inactive and virtual interfaces.
        /// </summary>
        [TestMethod]
        public void FilteringOptionsCanRestrictInactiveAndVirtualInterfaces()
        {
            // Arrange
            var active   = NetworkTestData.CreateSnapshot("active"  , "Active"  );
            var inactive = NetworkTestData.CreateSnapshot("inactive", "Inactive");

            inactive.OperationalStatus = OperationalStatus.Down;

            var virtualAdapter = NetworkTestData.CreateSnapshot("virtual", "Virtual");

            virtualAdapter.IsVirtual = true;

            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(active, inactive, virtualAdapter);

            // Act
            var options = NetworkTestData.CreateOptions();

            options.IncludeInactiveInterfaces = false;
            options.IncludeVirtualInterfaces  = false;

            using var provider = new NetworkHardwareProvider(enumerator, options);

            // Assert
            Assert.AreEqual("Active", provider.DiscoverNetworkHardware().Single().Name);
        }

        /// <summary>
        /// Verifies that provider-level options apply even if a custom interface source ignores enumeration options.
        /// </summary>
        [TestMethod]
        public void ProviderFiltersRawSnapshotsFromCustomInterfaceSource()
        {
            // Arrange
            var active         = NetworkTestData.CreateSnapshot("active");
            var noID           = NetworkTestData.CreateSnapshot(string.Empty);
            var inactive       = NetworkTestData.CreateSnapshot("inactive");
            var virtualAdapter = NetworkTestData.CreateSnapshot("virtual");
            var loopback       = NetworkTestData.CreateSnapshot("loop");
            var tunnel         = NetworkTestData.CreateSnapshot("tunnel");

            inactive.OperationalStatus = OperationalStatus.Down;
            virtualAdapter.IsVirtual   = true;
            loopback.InterfaceType     = NetworkInterfaceType.Loopback;
            tunnel.InterfaceType       = NetworkInterfaceType.Tunnel;

            var enumerator = new FakeNetworkInterfaceEnumerator { IgnoreEnumerationOptions = true };
            enumerator.SetSnapshots(active, noID, inactive, virtualAdapter, loopback, tunnel);

            using var provider = new NetworkHardwareProvider(enumerator, new NetworkHardwareProviderOptions
            {
                EnableHardwareChangeMonitoring = false,
            });

            // Act
            var hardware = provider.DiscoverNetworkHardware();

            // Assert
            Assert.AreEqual(6, enumerator.LastFullEnumerationResultCount);
            Assert.AreEqual("active", hardware.Single().InterfaceID);
        }

        /// <summary>
        /// Verifies that default options exclude inactive and virtual interfaces.
        /// </summary>
        [TestMethod]
        public void DefaultOptionsExcludeInactiveAndVirtualInterfaces()
        {
            // Arrange
            var active   = NetworkTestData.CreateSnapshot("active"  , "Active"  );
            var inactive = NetworkTestData.CreateSnapshot("inactive", "Inactive");

            inactive.OperationalStatus = OperationalStatus.Down;

            var virtualAdapter = NetworkTestData.CreateSnapshot("virtual", "Virtual");

            virtualAdapter.IsVirtual = true;

            var enumerator = new FakeNetworkInterfaceEnumerator();

            // Act
            enumerator.SetSnapshots(active, inactive, virtualAdapter);

            var options = new NetworkHardwareProviderOptions
            {
                EnableHardwareChangeMonitoring = false,
            };

            using var provider = new NetworkHardwareProvider(enumerator, options);

            // Assert
            Assert.AreEqual("Active", provider.DiscoverNetworkHardware().Single().Name);
            Assert.AreEqual(1       , enumerator.LastFullEnumerationResultCount       );
        }

        /// <summary>
        /// Verifies that hidden or filter interfaces are excluded by default.
        /// </summary>
        [TestMethod]
        public void HiddenOrFilterInterfacesAreExcludedByDefault()
        {
            // Arrange
            var physical =
                NetworkTestData.CreateSnapshot("physical", "WLAN");
            var qos        = NetworkTestData.CreateSnapshot("qos", "WLAN-QoS Packet Scheduler-0000");
            var wfp        = NetworkTestData.CreateSnapshot("wfp", "WLAN-WFP Native MAC Layer LightWeight Filter-0000");
            var nativeWiFi = NetworkTestData.CreateSnapshot("native-wifi", "WLAN-Native WiFi Filter Driver-0000");
            var wan        = NetworkTestData.CreateSnapshot("wan", "LAN-Verbindung* 6");

            wan.Description = "Microsoft WAN Miniport (IP)";

            var componentID =
                NetworkTestData.CreateSnapshot("component", "System component");

            componentID.PnPDeviceID = "ms_wfplwf_lower";

            var hidden =
                NetworkTestData.CreateSnapshot("hidden", "Hidden component");

            hidden.IsHiddenOrFilterInterface = true;

            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(physical, qos, wfp, nativeWiFi, wan, componentID, hidden);

            // Act
            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            // Assert
            Assert.AreEqual("WLAN", provider.DiscoverNetworkHardware().Single().Name);
        }

        /// <summary>
        /// Verifies that hidden or filter interfaces can be included.
        /// </summary>
        [TestMethod]
        public void HiddenOrFilterInterfacesCanBeIncluded()
        {
            // Arrange
            var physical =
                NetworkTestData.CreateSnapshot("physical", "WLAN");
            var filter     = NetworkTestData.CreateSnapshot("filter", "WLAN-QoS Packet Scheduler-0000");
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(physical, filter);

            // Act
            var options = NetworkTestData.CreateOptions();

            options.IncludeHiddenOrFilterInterfaces = true;

            using var provider = new NetworkHardwareProvider(enumerator, options);

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "WLAN", "WLAN-QoS Packet Scheduler-0000" },
                provider.DiscoverNetworkHardware().Select(item => item.Name).ToArray());
        }

        /// <summary>
        /// Verifies that batch refresh enumerates only monitored interfaces once.
        /// </summary>
        [TestMethod]
        public void RefreshNetworkHardware_EnumeratesInterfacesOnce()
        {
            // Arrange
            var first      = NetworkTestData.CreateSnapshot("first" , "First" );
            var second     = NetworkTestData.CreateSnapshot("second", "Second");
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(first, second);

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware = provider.DiscoverNetworkHardware();

            first.BytesReceived  += NetworkTestData.MB;
            first.Timestamp = 2_000;
            second.BytesReceived += 2 * NetworkTestData.MB;
            second.Timestamp = 2_000;

            enumerator.SetSnapshots(first, second, NetworkTestData.CreateSnapshot("unmonitored", "Unmonitored"));

            // Act
            provider.RefreshNetworkHardware(hardware);

            // Assert
            Assert.AreEqual(1, enumerator.FullEnumerationCount   );
            Assert.AreEqual(1, enumerator.ReadingEnumerationCount);
            Assert.AreEqual(0, enumerator.SingleReadingCount     );

            CollectionAssert.AreEquivalent(
                new[] { "first", "second" },
                enumerator.LastRequestedInterfaceIDs.ToArray());

            Assert.IsTrue(hardware.All(item => item.LastRefreshSucceeded));

            Assert.AreEqual(
                11_000_000.0,
                hardware.Single(item => item.Name == "First")
                    .Sensors.Single(sensor => sensor.Name == "Data Downloaded").Value);
            Assert.AreEqual(
                12_000_000.0,
                hardware.Single(item => item.Name == "Second")
                    .Sensors.Single(sensor => sensor.Name == "Data Downloaded").Value);
        }

        /// <summary>
        /// Verifies that filtering options can include loopback and tunnel interfaces.
        /// </summary>
        [TestMethod]
        public void FilteringOptionsCanIncludeLoopbackAndTunnelInterfaces()
        {
            // Arrange
            var loopback = NetworkTestData.CreateSnapshot("loopback", "Loopback");

            loopback.InterfaceType = NetworkInterfaceType.Loopback;
            loopback.IsVirtual     = true;

            var tunnel = NetworkTestData.CreateSnapshot("tunnel", "Tunnel");

            tunnel.InterfaceType = NetworkInterfaceType.Tunnel;
            tunnel.IsVirtual     = true;

            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(loopback, tunnel);

            // Act
            var options = NetworkTestData.CreateOptions();

            options.IncludeLoopbackInterfaces = true;
            options.IncludeTunnelInterfaces   = true;

            using var provider = new NetworkHardwareProvider(enumerator, options);

            // Assert
            Assert.AreEqual(2, provider.DiscoverNetworkHardware().Count);
        }

        /// <summary>
        /// Verifies that maximum interfaces and duplicate IDs are enforced.
        /// </summary>
        [TestMethod]
        public void DiscoverNetworkHardware_MaximumInterfacesAndDuplicateIDsAreEnforced()
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(
                NetworkTestData.CreateSnapshot("b", "B"),
                NetworkTestData.CreateSnapshot("a", "A"),
                NetworkTestData.CreateSnapshot("A", "Duplicate"));

            var options = NetworkTestData.CreateOptions();

            options.MaximumInterfaces = 1;

            using var provider = new NetworkHardwareProvider(enumerator, options);

            // Act
            var hardware = provider.DiscoverNetworkHardware().Single();

            // Assert
            Assert.AreEqual("A", hardware.Name);
        }

        /// <summary>
        /// Verifies that discovery reports added and removed adapters. Existing adapter instances are retained.
        /// </summary>
        [TestMethod]
        public void DiscoverNetworkHardware_RaisesEventsAndKeepsInstances()
        {
            // Arrange
            var first      = NetworkTestData.CreateSnapshot("first" , "First" );
            var second     = NetworkTestData.CreateSnapshot("second", "Second");
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(first);

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var changes = new List<HardwareChangedEventArgs<NetworkHardware>>();

            provider.HardwareChanged += (_, change) => changes.Add(change);

            // Act
            var original = provider.DiscoverNetworkHardware().Single();

            // Assert
            Assert.AreEqual(0, changes.Count);

            first.Description = "Updated description";
            first.Timestamp   = 2_000;

            enumerator.SetSnapshots(first, second);

            var afterAdd = provider.DiscoverNetworkHardware();

            Assert.AreEqual(1                       , changes.Count           );
            Assert.AreEqual(HardwareChangeType.Added, changes[0].ChangeType   );
            Assert.AreEqual("Second"                , changes[0].Hardware.Name);

            Assert.AreSame(original, afterAdd.Single(item => item.Name == "First"));

            Assert.AreEqual("Updated description", original.Snapshot.Description);

            enumerator.SetSnapshots(second);

            var afterRemove = provider.DiscoverNetworkHardware();

            Assert.AreEqual(2                         , changes.Count        );
            Assert.AreEqual(HardwareChangeType.Removed, changes[1].ChangeType);

            Assert.AreSame(original, changes[1].Hardware);

            Assert.AreEqual("Second", afterRemove.Single().Name);
            Assert.AreEqual(1       , provider.Hardware.Count  );
        }

        /// <summary>
        /// Verifies that incomplete discovery preserves the last known adapters.
        /// </summary>
        /// <param name="throwOnEnumeration">Whether the discovery source throws or returns no snapshot.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void DiscoverNetworkHardware_DiscoveryFailurePreservesLastKnownHardware(bool throwOnEnumeration)
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(NetworkTestData.CreateSnapshot());

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var original    = provider.DiscoverNetworkHardware().Single();
            int changeCount = 0;

            provider.HardwareChanged            += (_, _) => ++changeCount;
            enumerator.ThrowOnEnumeration       = throwOnEnumeration;
            enumerator.ReturnNullOnEnumeration  = !throwOnEnumeration;

            // Act
            var retained = provider.DiscoverNetworkHardware().Single();

            // Assert
            Assert.AreSame(original, retained);

            Assert.AreEqual(0, changeCount);
        }

        /// <summary>
        /// Verifies that an unavailable adapter retains its last sample. Another adapter continues to refresh.
        /// </summary>
        [TestMethod]
        public void BatchRefreshPreservesMissingAdapterAndAppliesOtherReadings()
        {
            // Arrange
            var missing   = NetworkTestData.CreateSnapshot("missing");
            var available = NetworkTestData.CreateSnapshot("available");
            var enumerator = new FakeNetworkInterfaceEnumerator();
            enumerator.SetSnapshots(missing, available);

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware        = provider.DiscoverNetworkHardware();
            var missingDevice   = hardware.Single(item => item.InterfaceID == "missing");
            var availableDevice = hardware.Single(item => item.InterfaceID == "available");
            var candidates     = new[] { missingDevice, null, availableDevice };

            available.BytesReceived += NetworkTestData.MB;
            available.Timestamp      = 2_000;
            enumerator.SetSnapshots(available);

            // Act
            provider.RefreshNetworkHardware(candidates);

            // Assert
            Assert.AreEqual(missing.BytesReceived, missingDevice.Snapshot.BytesReceived);
            Assert.IsFalse(missingDevice.LastRefreshSucceeded);
            Assert.AreEqual(available.BytesReceived, availableDevice.Snapshot.BytesReceived);
            Assert.IsTrue(availableDevice.LastRefreshSucceeded);
            Assert.HasCount(2, provider.Hardware);
        }

        /// <summary>
        /// Verifies that both batch and adapter-local read failures preserve the discovered counter values.
        /// </summary>
        [TestMethod]
        public void FailedEnumerationDoesNotClearLastNetworkSample()
        {
            // Arrange
            var snapshot = NetworkTestData.CreateSnapshot();
            var enumerator = new FakeNetworkInterfaceEnumerator();
            enumerator.SetSnapshots(snapshot);

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware = provider.DiscoverNetworkHardware();
            var device   = hardware.Single();

            enumerator.ThrowOnRead = true;

            // Act
            provider.RefreshNetworkHardware(hardware);
            var batchSucceeded = device.LastRefreshSucceeded;
            device.Refresh();

            // Assert
            Assert.IsFalse(batchSucceeded);
            Assert.IsFalse(device.LastRefreshSucceeded);
            Assert.AreEqual(snapshot.BytesReceived, device.Snapshot.BytesReceived);
            Assert.AreEqual(1, enumerator.ReadingEnumerationCount);
            Assert.AreEqual(1, enumerator.SingleReadingCount);
        }

        /// <summary>
        /// Verifies continued discovery after a subscriber callback fails.
        /// </summary>
        [TestMethod]
        public void SubscriberFailureDoesNotInterruptDiscovery()
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(NetworkTestData.CreateSnapshot("first", "First"));

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            provider.DiscoverNetworkHardware();

            provider.HardwareChanged += (_, _) => throw new InvalidOperationException();

            int successfulHandlerCalls = 0;

            provider.HardwareChanged += (_, _) => ++successfulHandlerCalls;

            // Act
            enumerator.SetSnapshots(
                NetworkTestData.CreateSnapshot("first", "First"),
                NetworkTestData.CreateSnapshot("second", "Second"));

            // Assert
            Assert.AreEqual(2, provider.DiscoverNetworkHardware().Count);
            Assert.AreEqual(1, successfulHandlerCalls                  );
        }

        /// <summary>
        /// Verifies that a burst of network changes restarts the debounce and publishes discovery once it elapses.
        /// </summary>
        [TestMethod]
        public void NetworkChangeMonitorDebouncesRediscoveryAndRaisesChangesAndRequest()
        {
            // Arrange
            var first      = NetworkTestData.CreateSnapshot("first", "First");
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(first);

            var monitor = new FakeNetworkChangeMonitor();

            var options = NetworkTestData.CreateOptions();

            options.EnableHardwareChangeMonitoring     = true;
            options.HardwareChangeDebounceMilliseconds = 10;

            var timer = new FakeNetworkChangeDebounceTimer();

            using var provider = new NetworkHardwareProvider(
                enumerator, monitor, options, timer);

            provider.DiscoverNetworkHardware();

            var changes = new List<HardwareChangedEventArgs<NetworkHardware>>();
            int rediscoveryRequests = 0;

            provider.HardwareChanged      += (_, change) => changes.Add(change);
            provider.RediscoveryRequested += (_, _)      => ++rediscoveryRequests;

            enumerator.SetSnapshots(first, NetworkTestData.CreateSnapshot("second", "Second"));

            // Act
            monitor.RaiseChanged();
            monitor.RaiseChanged();

            var enumerationsBeforeElapsed = enumerator.FullEnumerationCount;
            timer.Fire();

            // Assert
            CollectionAssert.AreEqual(new[] { 10, 10 }, timer.Delays);

            Assert.AreEqual(1, enumerationsBeforeElapsed);
            Assert.AreEqual(2, enumerator.FullEnumerationCount);
            Assert.AreEqual(1, rediscoveryRequests);

            Assert.HasCount(1, changes);

            Assert.AreEqual(HardwareChangeType.Added, changes[0].ChangeType   );
            Assert.AreEqual("Second"                , changes[0].Hardware.Name);
            Assert.AreEqual(2                       , provider.Hardware.Count );
        }

        /// <summary>
        /// Verifies that the default debounce timer publishes the adapter discovered after a simulated change.
        /// </summary>
        [TestMethod]
        public async Task DefaultDebounceTimerRediscoversOnMonitorNotification()
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();
            var monitor    = new FakeNetworkChangeMonitor();
            var options    = NetworkTestData.CreateOptions();

            options.EnableHardwareChangeMonitoring     = true;
            options.HardwareChangeDebounceMilliseconds = 0;

            using var provider = new NetworkHardwareProvider(enumerator, monitor, options);

            var completed = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            provider.RediscoveryRequested += (_, _) =>
                completed.TrySetResult(provider.Hardware.Select(adapter => adapter.InterfaceID).ToArray());

            enumerator.SetSnapshots(NetworkTestData.CreateSnapshot("added"));

            // Act
            monitor.RaiseChanged();
            var completion = await Task.WhenAny(completed.Task, Task.Delay(TimeSpan.FromSeconds(10)));

            // Assert
            Assert.AreSame(completed.Task, completion);
            CollectionAssert.AreEqual(new[] { "added" }, await completed.Task);
            Assert.AreEqual(1, enumerator.FullEnumerationCount);
        }

        /// <summary>
        /// Verifies that dispose releases monitor and rejects further discovery.
        /// </summary>
        [TestMethod]
        public void Dispose_ReleasesMonitorAndRejectsFurtherDiscovery()
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();
            var monitor    = new FakeNetworkChangeMonitor();

            var options = NetworkTestData.CreateOptions();

            options.EnableHardwareChangeMonitoring = true;

            var provider = new NetworkHardwareProvider(enumerator, monitor, options);

            // Act
            provider.Dispose();

            // Assert
            Assert.IsTrue(monitor.IsDisposed);

            Assert.ThrowsExactly<ObjectDisposedException>(
                () => provider.DiscoverNetworkHardware());
        }

        #endregion
    }
}
