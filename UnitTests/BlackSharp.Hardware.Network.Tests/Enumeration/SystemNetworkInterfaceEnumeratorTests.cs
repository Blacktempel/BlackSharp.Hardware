// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Enumeration;
using BlackSharp.Hardware.Network.Models;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Tests.Enumeration
{
    /// <summary>
    /// Verifies the behavior of system network interface enumerator.
    /// </summary>
    [TestClass]
    public sealed class SystemNetworkInterfaceEnumeratorTests
    {
        #region Public

        /// <summary>
        /// Verifies that an empty reading request returns an empty collection immediately.
        /// </summary>
        [TestMethod]
        public void GetNetworkInterfaceReadings()
        {
            // Arrange
            var enumerator = new SystemNetworkInterfaceEnumerator();

            // Act
            var readings = enumerator.GetNetworkInterfaceReadings(null);

            // Assert
            Assert.IsEmpty(readings);
        }

        /// <summary>
        /// Verifies early rejection of an invalid interface identifier.
        /// </summary>
        [TestMethod]
        public void TryGetNetworkInterface()
        {
            // Arrange
            var enumerator = new SystemNetworkInterfaceEnumerator();

            // Act
            var found = enumerator.TryGetNetworkInterface(null, out var networkInterface);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(networkInterface);
        }

        /// <summary>
        /// Verifies early rejection of an invalid identifier before interface access.
        /// </summary>
        [TestMethod]
        public void TryGetNetworkInterfaceReading()
        {
            // Arrange
            var enumerator = new SystemNetworkInterfaceEnumerator();

            // Act
            var found = enumerator.TryGetNetworkInterfaceReading(string.Empty, out var reading);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(reading);
        }

        /// <summary>
        /// Verifies filtering both from the framework identity and from enriched platform metadata.
        /// </summary>
        [TestMethod]
        public void DiscoveryFiltersInterfacesAndPreservesAvailableAdapterData()
        {
            // Arrange
            var source = new ScriptedInterfaceSource
            {
                Interfaces = new[]
                {
                    new TestInterface("loop", NetworkInterfaceType.Loopback, OperationalStatus.Up),
                    new TestInterface("down", NetworkInterfaceType.Ethernet, OperationalStatus.Down),
                    new TestInterface("hidden", NetworkInterfaceType.Ethernet, OperationalStatus.Up),
                    new TestInterface(" dock-1 ", NetworkInterfaceType.Ethernet, OperationalStatus.Up),
                },
                HiddenID = "hidden",
            };

            var enumerator = new SystemNetworkInterfaceEnumerator(source);
            var options    = new NetworkInterfaceEnumerationOptions
            {
                IncludeInactiveInterfaces = false,
                IncludeLoopbackInterfaces = false,
            };

            // Act
            var snapshots = enumerator.GetNetworkInterfaces(options);

            // Assert
            var snapshot = snapshots.Single();

            Assert.AreEqual("dock-1", snapshot.ID);
            Assert.AreEqual("00-11-22-33-44-55", snapshot.MACAddresses.Single());
            Assert.AreEqual(1_000_000_000L, snapshot.ReceiveLinkSpeedBitsPerSecond);
            Assert.AreEqual(1_000_000_000L, snapshot.TransmitLinkSpeedBitsPerSecond);
            Assert.AreEqual(4096L, snapshot.BytesReceived);
            Assert.AreEqual(512L, snapshot.BytesSent);
            Assert.AreEqual(0L, snapshot.OutputQueueLength);
            Assert.AreEqual("test-driver", snapshot.DriverName);
            Assert.IsEmpty(snapshot.IPAddresses);
            CollectionAssert.AreEqual(new[] { "hidden", "dock-1" }, source.EnrichedIDs);
        }

        /// <summary>
        /// Verifies that sampling matches stable IDs and skips a failed link query.
        /// </summary>
        [TestMethod]
        public void ReadingReturnsRequestedAdapterWhenAnotherAdapterDisappears()
        {
            // Arrange
            var source = new ScriptedInterfaceSource
            {
                Interfaces = new[]
                {
                    new TestInterface("removed", NetworkInterfaceType.Ethernet, OperationalStatus.Up),
                    new TestInterface("wifi-1", NetworkInterfaceType.Wireless80211, OperationalStatus.Up),
                    new TestInterface("unrequested", NetworkInterfaceType.Ethernet, OperationalStatus.Up),
                },
                UnavailableID = "removed",
            };

            var enumerator = new SystemNetworkInterfaceEnumerator(source);

            // Act
            var readings = enumerator.GetNetworkInterfaceReadings(new[] { "removed", "WIFI-1", "missing", " " });
            var status   = enumerator.TryGetNetworkInterfaceReading("removed", out var missing);
            var found    = enumerator.TryGetNetworkInterface("WIFI-1", out var snapshot);

            // Assert
            var reading = readings.Single();

            Assert.AreEqual("wifi-1", reading.ID);
            Assert.AreEqual("Test WLAN", reading.WirelessNetworkName);
            Assert.AreEqual(240_000_000L, reading.ReceiveLinkSpeedBitsPerSecond);
            Assert.AreEqual(1_000_000_000L, reading.TransmitLinkSpeedBitsPerSecond);
            Assert.AreEqual(4096L, reading.BytesReceived);
            Assert.IsTrue(found);
            Assert.AreEqual("wifi-1", snapshot.ID);
            Assert.IsFalse(status);
            Assert.IsNull(missing);
        }

        /// <summary>
        /// Verifies that a single-interface lookup reports no data when the OS catalog is unavailable.
        /// </summary>
        [TestMethod]
        public void LookupReturnsNoDataWhenTheInterfaceCatalogIsUnavailable()
        {
            // Arrange
            var enumerator = new SystemNetworkInterfaceEnumerator(new ScriptedInterfaceSource());

            // Act
            var foundSnapshot = enumerator.TryGetNetworkInterface("dock-1", out var snapshot);
            var foundReading  = enumerator.TryGetNetworkInterfaceReading("dock-1", out var reading);

            // Assert
            Assert.IsFalse(foundSnapshot);
            Assert.IsNull(snapshot);
            Assert.IsFalse(foundReading);
            Assert.IsNull(reading);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies synthetic adapter objects and link metadata.
        /// </summary>
        private sealed class ScriptedInterfaceSource : INetworkInterfaceSource
        {
            #region Properties

            /// <summary>
            /// Gets or sets the current adapters, or no value for an unavailable catalog.
            /// </summary>
            internal NetworkInterface[] Interfaces { get; set; }

            /// <summary>
            /// Gets the adapter IDs that received platform discovery metadata.
            /// </summary>
            internal List<string> EnrichedIDs { get; } = new();

            /// <summary>
            /// Gets or sets the adapter identified as hidden by the platform metadata.
            /// </summary>
            internal string HiddenID { get; set; }

            /// <summary>
            /// Gets or sets the adapter that fails to return live link metadata.
            /// </summary>
            internal string UnavailableID { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public NetworkInterface[] GetInterfaces()
            {
                return Interfaces ?? throw new NetworkInformationException();
            }

            /// <inheritdoc/>
            public void EnrichSnapshot(NetworkInterfaceSnapshot snapshot)
            {
                EnrichedIDs.Add(snapshot.ID);

                snapshot.IsHiddenOrFilterInterface = snapshot.ID == HiddenID;
                snapshot.DriverName                = "test-driver";
            }

            /// <inheritdoc/>
            public void EnrichReading(NetworkInterface networkInterface, NetworkInterfaceType interfaceType, NetworkInterfaceReading reading)
            {
                if (reading.ID == UnavailableID)
                {
                    throw new NetworkInformationException();
                }

                if (interfaceType == NetworkInterfaceType.Wireless80211)
                {
                    reading.WirelessNetworkName           = "Test WLAN";
                    reading.ReceiveLinkSpeedBitsPerSecond = 240_000_000L;
                }
            }

            #endregion
        }

        /// <summary>
        /// Represents a framework adapter using a fixed link state and counters.
        /// </summary>
        private sealed class TestInterface : NetworkInterface
        {
            #region Constructor

            /// <summary>
            /// Sets the adapter identity, interface type and link state.
            /// </summary>
            /// <param name="id">The framework adapter identifier.</param>
            /// <param name="interfaceType">The interface type.</param>
            /// <param name="operationalStatus">The current link state.</param>
            public TestInterface(string id, NetworkInterfaceType interfaceType, OperationalStatus operationalStatus)
            {
                Id                   = id;
                NetworkInterfaceType = interfaceType;
                OperationalStatus    = operationalStatus;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override string Id { get; }

            /// <inheritdoc/>
            public override string Name => "Test adapter";

            /// <inheritdoc/>
            public override string Description => "Synthetic network adapter";

            /// <inheritdoc/>
            public override long Speed => 1_000_000_000L;

            /// <inheritdoc/>
            public override NetworkInterfaceType NetworkInterfaceType { get; }

            /// <inheritdoc/>
            public override OperationalStatus OperationalStatus { get; }

            /// <inheritdoc/>
            public override bool IsReceiveOnly => false;

            /// <inheritdoc/>
            public override bool SupportsMulticast => true;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override PhysicalAddress GetPhysicalAddress()
            {
                return PhysicalAddress.Parse("001122334455");
            }

            /// <inheritdoc/>
            public override IPInterfaceProperties GetIPProperties()
            {
                throw new NetworkInformationException();
            }

            /// <inheritdoc/>
            public override IPv4InterfaceStatistics GetIPv4Statistics()
            {
                return new TestStatistics();
            }

            /// <inheritdoc/>
            public override bool Supports(NetworkInterfaceComponent networkInterfaceComponent)
            {
                return networkInterfaceComponent == NetworkInterfaceComponent.IPv4;
            }

            #endregion
        }

        /// <summary>
        /// Provides synthetic traffic counters with an unavailable output-queue length.
        /// </summary>
        private sealed class TestStatistics : IPv4InterfaceStatistics
        {
            #region Properties

            /// <inheritdoc/>
            public override long BytesReceived => 4096L;

            /// <inheritdoc/>
            public override long BytesSent => 512L;

            /// <inheritdoc/>
            public override long IncomingPacketsDiscarded => 2L;

            /// <inheritdoc/>
            public override long IncomingPacketsWithErrors => 1L;

            /// <inheritdoc/>
            public override long IncomingUnknownProtocolPackets => 0L;

            /// <inheritdoc/>
            public override long NonUnicastPacketsReceived => 4L;

            /// <inheritdoc/>
            public override long NonUnicastPacketsSent => 0L;

            /// <inheritdoc/>
            public override long OutgoingPacketsDiscarded => 3L;

            /// <inheritdoc/>
            public override long OutgoingPacketsWithErrors => 2L;

            /// <inheritdoc/>
            public override long OutputQueueLength => -1L;

            /// <inheritdoc/>
            public override long UnicastPacketsReceived => 16L;

            /// <inheritdoc/>
            public override long UnicastPacketsSent => 8L;

            #endregion
        }

        #endregion
    }
}
