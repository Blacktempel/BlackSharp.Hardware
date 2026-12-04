// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Enumeration;
using BlackSharp.Hardware.Network.Models;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Network.Tests.Enumeration
{
    /// <summary>
    /// Verifies how framework IP interface data is copied into the network snapshot.
    /// </summary>
    [TestClass]
    public sealed class SystemNetworkInterfaceIPPropertiesTests
    {
        #region Public

        /// <summary>
        /// Verifies dual-stack prefixes, address lists, DNS settings, and preference for the IPv4 MTU.
        /// </summary>
        [TestMethod]
        public void DualStackSnapshotKeepsAddressFamiliesAndPrefersIPv4Mtu()
        {
            // Arrange
            var snapshot = new NetworkInterfaceSnapshot();
            var adapter  = new TestInterface(new TestIPProperties(1500, 1470));

            // Act
            SystemNetworkInterfaceEnumerator.ReadIPProperties(adapter, snapshot);

            // Assert
            Assert.AreEqual("example.test", snapshot.DNSSuffix);
            Assert.AreEqual(1500, snapshot.MTU);
            Assert.HasCount(2, snapshot.IPAddresses);

            var ipv4 = snapshot.IPAddresses.Single(value => value.AddressFamily == AddressFamily.InterNetwork);
            var ipv6 = snapshot.IPAddresses.Single(value => value.AddressFamily == AddressFamily.InterNetworkV6);

            Assert.AreEqual("192.0.2.14", ipv4.Address);
            Assert.AreEqual(24, ipv4.PrefixLength);
            Assert.AreEqual("255.255.255.0", ipv4.SubnetMask);
            Assert.AreEqual("2001:db8::2", ipv6.Address);
            Assert.AreEqual(64, ipv6.PrefixLength);
            Assert.IsTrue(string.IsNullOrEmpty(ipv6.SubnetMask));

            CollectionAssert.AreEqual(new[] { "192.0.2.1", "2001:db8::1" }, snapshot.GatewayAddresses.ToArray());
            CollectionAssert.AreEqual(new[] { "192.0.2.53", "2001:db8::53" }, snapshot.DNSAddresses.ToArray());

            bool readsDHCPServers = PlatformOperatingSystem.IsWindows() || PlatformOperatingSystem.IsLinux();
            var expectedDHCP = readsDHCPServers ? new[] { "192.0.2.3" } : Array.Empty<string>();

            CollectionAssert.AreEqual(expectedDHCP, snapshot.DHCPServerAddresses.ToArray());
            Assert.AreEqual(PlatformOperatingSystem.IsWindows(), snapshot.IsDNSEnabled);
            Assert.AreEqual(PlatformOperatingSystem.IsWindows(), snapshot.IsDynamicDNSEnabled);
            Assert.AreEqual(PlatformOperatingSystem.IsWindows(), snapshot.IsDHCPEnabled);
        }

        /// <summary>
        /// Verifies that missing or unusable IPv4 information falls back to the IPv6 MTU.
        /// </summary>
        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public void MTUFallsBackToIPv6WhenIPv4IsUnavailable(int ipv4Mtu)
        {
            // Arrange
            var snapshot = new NetworkInterfaceSnapshot();
            var adapter  = new TestInterface(new TestIPProperties(ipv4Mtu, 1470));

            // Act
            SystemNetworkInterfaceEnumerator.ReadIPProperties(adapter, snapshot);

            // Assert
            Assert.AreEqual(1470, snapshot.MTU);
            Assert.AreEqual("example.test", snapshot.DNSSuffix);
            Assert.HasCount(2, snapshot.IPAddresses);
        }

        /// <summary>
        /// Verifies that an unavailable optional property does not erase other IP configuration data.
        /// </summary>
        [TestMethod]
        public void MissingMTUAndAddressDetailsDoNotDiscardAvailableInformation()
        {
            // Arrange
            var snapshot = new NetworkInterfaceSnapshot();
            var adapter  = new TestInterface(new TestIPProperties(-1, -1, true));

            // Act
            SystemNetworkInterfaceEnumerator.ReadIPProperties(adapter, snapshot);

            // Assert
            Assert.IsNull(snapshot.MTU);
            Assert.AreEqual("example.test", snapshot.DNSSuffix);
            Assert.IsEmpty(snapshot.DNSAddresses);
            Assert.HasCount(2, snapshot.GatewayAddresses);

            var ipv4 = snapshot.IPAddresses.Single(value => value.AddressFamily == AddressFamily.InterNetwork);

            Assert.AreEqual("192.0.2.14", ipv4.Address);
            Assert.IsNull(ipv4.PrefixLength);
            Assert.IsTrue(string.IsNullOrEmpty(ipv4.SubnetMask));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies scripted IP properties.
        /// </summary>
        private sealed class TestInterface : NetworkInterface
        {
            #region Constructor

            /// <summary>
            /// Stores the properties exposed by this adapter.
            /// </summary>
            /// <param name="properties">The synthetic IP configuration.</param>
            public TestInterface(IPInterfaceProperties properties)
            {
                _properties = properties;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Contains the adapter's synthetic configuration.
            /// </summary>
            private readonly IPInterfaceProperties _properties;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override IPInterfaceProperties GetIPProperties()
            {
                return _properties;
            }

            #endregion
        }

        /// <summary>
        /// Provides a synthetic dual-stack configuration with configurable optional failures.
        /// </summary>
        private sealed class TestIPProperties : IPInterfaceProperties
        {
            #region Constructor

            /// <summary>
            /// Sets the protocol MTUs and the availability of optional fields.
            /// </summary>
            /// <param name="ipv4Mtu">The IPv4 MTU, or a negative value to fail the IPv4 properties lookup.</param>
            /// <param name="ipv6Mtu">The IPv6 MTU, or a negative value to fail the IPv6 properties lookup.</param>
            /// <param name="optionalFieldsUnavailable">Whether DNS addresses and IPv4 address details are unavailable.</param>
            public TestIPProperties(int ipv4Mtu, int ipv6Mtu, bool optionalFieldsUnavailable = false)
            {
                _ipv4Mtu                   = ipv4Mtu;
                _ipv6Mtu                   = ipv6Mtu;
                _optionalFieldsUnavailable = optionalFieldsUnavailable;

                UnicastAddresses = new TestUnicastAddresses(
                    null,
                    new TestUnicastAddress("192.0.2.14", 24, IPAddress.Parse("255.255.255.0"), optionalFieldsUnavailable),
                    new TestUnicastAddress("2001:db8::2", 64, null));
            }

            #endregion

            #region Fields

            /// <summary>
            /// Contains the IPv4 MTU or the negative sentinel for a failed IPv4 query.
            /// </summary>
            private readonly int  _ipv4Mtu;

            /// <summary>
            /// Contains the IPv6 MTU or the negative sentinel for a failed IPv6 query.
            /// </summary>
            private readonly int  _ipv6Mtu;

            /// <summary>
            /// Selects the simulated DNS address lookup failure.
            /// </summary>
            private readonly bool _optionalFieldsUnavailable;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override bool IsDnsEnabled => true;

            /// <inheritdoc/>
            public override bool IsDynamicDnsEnabled => true;

            /// <inheritdoc/>
            public override string DnsSuffix => "example.test";

            /// <inheritdoc/>
            public override UnicastIPAddressInformationCollection UnicastAddresses { get; }

            /// <inheritdoc/>
            public override MulticastIPAddressInformationCollection MulticastAddresses => throw new NotSupportedException();

            /// <inheritdoc/>
            public override IPAddressInformationCollection AnycastAddresses => throw new NotSupportedException();

            /// <inheritdoc/>
            public override GatewayIPAddressInformationCollection GatewayAddresses { get; } = new TestGatewayAddresses();

            /// <inheritdoc/>
            public override IPAddressCollection DnsAddresses => _optionalFieldsUnavailable
                ? throw new NetworkInformationException()
                : new TestIPAddresses("192.0.2.53", "2001:db8::53", "192.0.2.53");

            /// <inheritdoc/>
            public override IPAddressCollection DhcpServerAddresses { get; } = new TestIPAddresses("192.0.2.3", "192.0.2.3");

            /// <inheritdoc/>
            public override IPAddressCollection WinsServersAddresses => throw new NotSupportedException();

            #endregion

            #region Public

            /// <inheritdoc/>
            public override IPv4InterfaceProperties GetIPv4Properties()
            {
                return _ipv4Mtu >= 0 ? new TestIPv4Properties(_ipv4Mtu) : throw new NetworkInformationException();
            }

            /// <inheritdoc/>
            public override IPv6InterfaceProperties GetIPv6Properties()
            {
                return _ipv6Mtu >= 0 ? new TestIPv6Properties(_ipv6Mtu) : throw new NetworkInformationException();
            }

            #endregion
        }

        /// <summary>
        /// Supplies fixed IPv4 MTU and DHCP metadata.
        /// </summary>
        private sealed class TestIPv4Properties : IPv4InterfaceProperties
        {
            #region Constructor

            /// <summary>
            /// Sets the IPv4 MTU.
            /// </summary>
            /// <param name="mtu">The synthetic maximum transmission unit.</param>
            public TestIPv4Properties(int mtu)
            {
                Mtu = mtu;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override int Mtu { get; }

            /// <inheritdoc/>
            public override bool IsDhcpEnabled => true;

            /// <inheritdoc/>
            public override bool UsesWins => false;

            /// <inheritdoc/>
            public override bool IsAutomaticPrivateAddressingActive => false;

            /// <inheritdoc/>
            public override bool IsAutomaticPrivateAddressingEnabled => false;

            /// <inheritdoc/>
            public override int Index => 0;

            /// <inheritdoc/>
            public override bool IsForwardingEnabled => false;

            #endregion
        }

        /// <summary>
        /// Supplies a fixed IPv6 MTU.
        /// </summary>
        private sealed class TestIPv6Properties : IPv6InterfaceProperties
        {
            #region Constructor

            /// <summary>
            /// Sets the IPv6 MTU.
            /// </summary>
            /// <param name="mtu">The synthetic maximum transmission unit.</param>
            public TestIPv6Properties(int mtu)
            {
                Mtu = mtu;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override int Mtu { get; }

            /// <inheritdoc/>
            public override int Index => 0;

            #endregion
        }

        /// <summary>
        /// Enumerates deterministic IPv4 or IPv6 addresses.
        /// </summary>
        private sealed class TestIPAddresses : IPAddressCollection
        {
            #region Constructor

            /// <summary>
            /// Parses the supplied addresses for enumeration.
            /// </summary>
            /// <param name="addresses">The synthetic addresses.</param>
            public TestIPAddresses(params string[] addresses)
            {
                _addresses = addresses.Select(IPAddress.Parse).ToArray();
            }

            #endregion

            #region Fields

            /// <summary>
            /// Contains the addresses in discovery order.
            /// </summary>
            private readonly IReadOnlyList<IPAddress> _addresses;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override IEnumerator<IPAddress> GetEnumerator()
            {
                return _addresses.GetEnumerator();
            }

            #endregion
        }

        /// <summary>
        /// Enumerates the configured gateway addresses of the test adapter.
        /// </summary>
        private sealed class TestGatewayAddresses : GatewayIPAddressInformationCollection
        {
            #region Fields

            /// <summary>
            /// Contains both gateway addresses of the dual-stack adapter.
            /// </summary>
            private readonly IReadOnlyList<GatewayIPAddressInformation> _addresses = new GatewayIPAddressInformation[]
            {
                new TestGatewayAddress("192.0.2.1"),
                new TestGatewayAddress("2001:db8::1"),
            };

            #endregion

            #region Public

            /// <inheritdoc/>
            public override IEnumerator<GatewayIPAddressInformation> GetEnumerator()
            {
                return _addresses.GetEnumerator();
            }

            #endregion
        }

        /// <summary>
        /// Describes a single synthetic gateway address.
        /// </summary>
        private sealed class TestGatewayAddress : GatewayIPAddressInformation
        {
            #region Constructor

            /// <summary>
            /// Parses the gateway address.
            /// </summary>
            /// <param name="address">The synthetic gateway address.</param>
            public TestGatewayAddress(string address)
            {
                Address = IPAddress.Parse(address);
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override IPAddress Address { get; }

            #endregion
        }

        /// <summary>
        /// Enumerates the supplied unicast records in discovery order.
        /// </summary>
        private sealed class TestUnicastAddresses : UnicastIPAddressInformationCollection
        {
            #region Constructor

            /// <summary>
            /// Sets the records to enumerate.
            /// </summary>
            /// <param name="addresses">The unicast records.</param>
            public TestUnicastAddresses(params UnicastIPAddressInformation[] addresses)
            {
                _addresses = addresses;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Contains the synthetic unicast records.
            /// </summary>
            private readonly IReadOnlyList<UnicastIPAddressInformation> _addresses;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override IEnumerator<UnicastIPAddressInformation> GetEnumerator()
            {
                return _addresses.GetEnumerator();
            }

            #endregion
        }

        /// <summary>
        /// Supplies an address, its prefix length, and an optional IPv4 mask.
        /// </summary>
        private sealed class TestUnicastAddress : UnicastIPAddressInformation
        {
            #region Constructor

            /// <summary>
            /// Sets the synthetic address and network prefix.
            /// </summary>
            /// <param name="address">The IPv4 or IPv6 address.</param>
            /// <param name="prefixLength">The number of leading network bits.</param>
            /// <param name="mask">The IPv4 mask, or no value for an IPv6 address.</param>
            /// <param name="detailsUnavailable">Whether reading the prefix length or mask throws.</param>
            public TestUnicastAddress(string address, int prefixLength, IPAddress mask, bool detailsUnavailable = false)
            {
                Address             = IPAddress.Parse(address);
                _prefixLength       = prefixLength;
                _mask               = mask;
                _detailsUnavailable = detailsUnavailable;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Contains the length of the network prefix.
            /// </summary>
            private readonly int       _prefixLength;

            /// <summary>
            /// Contains the subnet mask for an IPv4 record.
            /// </summary>
            private readonly IPAddress _mask;

            /// <summary>
            /// Selects a simulated failure for prefix length and mask lookups.
            /// </summary>
            private readonly bool      _detailsUnavailable;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override IPAddress Address { get; }

            /// <inheritdoc/>
            public override int PrefixLength => _detailsUnavailable
                ? throw new NetworkInformationException()
                : _prefixLength;

            /// <inheritdoc/>
            public override IPAddress IPv4Mask => _detailsUnavailable
                ? throw new NetworkInformationException()
                : _mask;

            /// <inheritdoc/>
            public override long AddressPreferredLifetime => 0;

            /// <inheritdoc/>
            public override long AddressValidLifetime => 0;

            /// <inheritdoc/>
            public override long DhcpLeaseLifetime => 0;

            /// <inheritdoc/>
            public override DuplicateAddressDetectionState DuplicateAddressDetectionState => DuplicateAddressDetectionState.Preferred;

            /// <inheritdoc/>
            public override PrefixOrigin PrefixOrigin => PrefixOrigin.Manual;

            /// <inheritdoc/>
            public override SuffixOrigin SuffixOrigin => SuffixOrigin.Manual;

            /// <inheritdoc/>
            public override bool IsDnsEligible => false;

            /// <inheritdoc/>
            public override bool IsTransient => false;

            #endregion
        }

        #endregion
    }
}
