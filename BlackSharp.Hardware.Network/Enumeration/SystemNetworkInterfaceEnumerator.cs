// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Models;
using BlackSharp.Hardware.Network.Platform;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

#pragma warning disable CA1416 // This call site is reachable on all platforms.

namespace BlackSharp.Hardware.Network.Enumeration
{
    /// <summary>
    /// Discovers system network interface entries exposed by the system.
    /// </summary>
    public sealed class SystemNetworkInterfaceEnumerator : INetworkInterfaceEnumerator
    {
        #region Constructor

        /// <summary>
        /// Initializes an enumerator for interfaces exposed by the current operating system.
        /// </summary>
        public SystemNetworkInterfaceEnumerator()
            : this(new SystemNetworkInterfaceSource())
        {
        }

        /// <summary>
        /// Initializes an enumerator for the supplied interface source.
        /// </summary>
        /// <param name="source">The interface catalog and metadata source.</param>
        internal SystemNetworkInterfaceEnumerator(INetworkInterfaceSource source)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Supplies current interfaces and platform-specific adapter metadata.
        /// </summary>
        private readonly INetworkInterfaceSource _source;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<NetworkInterfaceSnapshot> GetNetworkInterfaces()
        {
            return GetNetworkInterfaces(new NetworkInterfaceEnumerationOptions());
        }

        /// <inheritdoc/>
        public IReadOnlyList<NetworkInterfaceSnapshot> GetNetworkInterfaces(NetworkInterfaceEnumerationOptions options)
        {
            options ??= new NetworkInterfaceEnumerationOptions();

            var interfaces = _source.GetInterfaces();
            var result     = new List<NetworkInterfaceSnapshot>(interfaces.Length);

            // Convert every eligible system interface into an immutable discovery snapshot.
            foreach (var networkInterface in interfaces)
            {
                try
                {
                    var snapshot = CreateSnapshot(networkInterface, options);

                    if (snapshot != null)
                    {
                        result.Add(snapshot);
                    }
                }
                catch
                {
                    // One partially initialized interface must not stop discovery.
                }
            }

            return result;
        }

        /// <inheritdoc/>
        public IReadOnlyList<NetworkInterfaceReading> GetNetworkInterfaceReadings(IReadOnlyCollection<string> interfaceIDs)
        {
            var requestedInterfaceIDs = new HashSet<string>(
                (interfaceIDs ?? Array.Empty<string>())
                    .Where(value => !string.IsNullOrWhiteSpace(value)),
                StringComparer.OrdinalIgnoreCase);

            if (requestedInterfaceIDs.Count == 0)
            {
                return Array.Empty<NetworkInterfaceReading>();
            }

            var interfaces = _source.GetInterfaces();
            var result     = new List<NetworkInterfaceReading>(requestedInterfaceIDs.Count);

            // Convert every eligible interface into its current traffic and link-state reading.
            foreach (var networkInterface in interfaces)
            {
                var interfaceID = GetStableInterfaceID(networkInterface);

                if (!requestedInterfaceIDs.Contains(interfaceID))
                {
                    continue;
                }

                try
                {
                    result.Add(CreateReading(networkInterface, interfaceID));
                }
                catch
                {
                    // One disappearing interface must not stop the remaining readings.
                }
            }

            return result;
        }

        /// <inheritdoc/>
        public bool TryGetNetworkInterface(string interfaceID, out NetworkInterfaceSnapshot networkInterface)
        {
            networkInterface = null;

            // Re-enumerate adapters and match the normalized ID used by snapshots.
            if (string.IsNullOrWhiteSpace(interfaceID))
            {
                return false;
            }

            NetworkInterface[] interfaces;
            try
            {
                interfaces = _source.GetInterfaces();
            }
            catch
            {
                return false;
            }

            // Match the requested identity against every currently enumerated interface snapshot.
            foreach (var current in interfaces)
            {
                var currentID = GetStableInterfaceID(current);

                if (!StringComparer.OrdinalIgnoreCase.Equals(interfaceID, currentID))
                {
                    continue;
                }

                try
                {
                    networkInterface = CreateSnapshot(current, new NetworkInterfaceEnumerationOptions());

                    return networkInterface != null;
                }
                catch
                {
                    return false;
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public bool TryGetNetworkInterfaceReading(string interfaceID, out NetworkInterfaceReading reading)
        {
            reading = null;

            // Resolve the current interface instance by stable ID before sampling counters; the
            // adapter may have disappeared since the last topology snapshot.
            if (string.IsNullOrWhiteSpace(interfaceID))
            {
                return false;
            }

            NetworkInterface[] interfaces;
            try
            {
                interfaces = _source.GetInterfaces();
            }
            catch
            {
                return false;
            }

            // Match the requested identity and return the live reading from the corresponding interface.
            foreach (var current in interfaces)
            {
                var currentID = GetStableInterfaceID(current);

                if (!StringComparer.OrdinalIgnoreCase.Equals(interfaceID, currentID))
                {
                    continue;
                }

                try
                {
                    reading = CreateReading(current, currentID);

                    return true;
                }
                catch
                {
                    return false;
                }
            }

            return false;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates reading.
        /// </summary>
        /// <param name="networkInterface">The network interface used by the operation.</param>
        /// <param name="interfaceID">The interface identifier.</param>
        /// <returns>A new reading instance.</returns>
        internal NetworkInterfaceReading CreateReading(NetworkInterface networkInterface, string interfaceID)
        {
            // Sample counters and the current framework link state.
            var reading = ReadStatistics(networkInterface, interfaceID);

            reading.OperationalStatus = TryGet(() => networkInterface.OperationalStatus, OperationalStatus.Unknown);

            var linkSpeed = TryGet(() => networkInterface.Speed, 0L);

            if (linkSpeed > 0)
            {
                reading.ReceiveLinkSpeedBitsPerSecond  = linkSpeed;
                reading.TransmitLinkSpeedBitsPerSecond = linkSpeed;
            }

            var interfaceType = TryGet(() => networkInterface.NetworkInterfaceType, NetworkInterfaceType.Unknown);

            _source.EnrichReading(networkInterface, interfaceType, reading);

            reading.Timestamp          = Stopwatch.GetTimestamp();
            reading.TimestampFrequency = Stopwatch.Frequency;

            return reading;
        }

        /// <summary>
        /// Creates snapshot.
        /// </summary>
        /// <param name="networkInterface">The network interface used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>A new snapshot instance.</returns>
        internal NetworkInterfaceSnapshot CreateSnapshot(
            NetworkInterface networkInterface,
            NetworkInterfaceEnumerationOptions options)
        {
            // Capture cheap identity/status fields first so excluded virtual or inactive adapters do
            // not trigger the more failure-prone address and statistics queries below.
            var snapshot = new NetworkInterfaceSnapshot
            {
                ID                = GetStableInterfaceID(networkInterface),
                Name              = TryGet(() => networkInterface.Name),
                Description       = TryGet(() => networkInterface.Description),
                InterfaceType     = TryGet(() => networkInterface.NetworkInterfaceType, NetworkInterfaceType.Unknown),
                OperationalStatus = TryGet(() => networkInterface.OperationalStatus, OperationalStatus.Unknown),
            };

            snapshot.IsVirtual                 = NetworkInterfaceClassifier.IsVirtual(snapshot);
            snapshot.IsHiddenOrFilterInterface = NetworkInterfaceClassifier.IsHiddenOrFilter(snapshot);

            if (!ShouldInclude(snapshot, options))
            {
                return null;
            }

            snapshot.IsReceiveOnly     = TryGet(() => networkInterface.IsReceiveOnly);
            snapshot.SupportsMulticast = TryGet(() => networkInterface.SupportsMulticast);

            snapshot.SupportsIPv4 = TryGet(() => networkInterface.Supports(NetworkInterfaceComponent.IPv4));
            snapshot.SupportsIPv6 = TryGet(() => networkInterface.Supports(NetworkInterfaceComponent.IPv6));

            var linkSpeed = TryGet(() => networkInterface.Speed, 0L);

            if (linkSpeed > 0)
            {
                snapshot.ReceiveLinkSpeedBitsPerSecond  = linkSpeed;
                snapshot.TransmitLinkSpeedBitsPerSecond = linkSpeed;
            }

            var physicalAddress     = TryGet(networkInterface.GetPhysicalAddress);
            var formattedMACAddress = FormatMACAddress(physicalAddress);

            if (!string.IsNullOrWhiteSpace(formattedMACAddress))
            {
                snapshot.MACAddresses = new[] { formattedMACAddress };
            }

            ReadIPProperties(networkInterface, snapshot);

            ApplyStatistics(ReadStatistics(networkInterface, snapshot.ID), snapshot);

            _source.EnrichSnapshot(snapshot);

            if (!options.IncludeHiddenOrFilterInterfaces && snapshot.IsHiddenOrFilterInterface)
            {
                return null;
            }

            snapshot.Timestamp          = Stopwatch.GetTimestamp();
            snapshot.TimestampFrequency = Stopwatch.Frequency;

            return snapshot;
        }

        /// <summary>
        /// Processes should include for the system network interface component.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ShouldInclude(NetworkInterfaceSnapshot snapshot, NetworkInterfaceEnumerationOptions options)
        {
            // Apply explicit inclusion options before the heuristic filter for hidden or unusable
            // interfaces, keeping user choices predictable.
            if (!options.IncludeLoopbackInterfaces
             && snapshot.InterfaceType == NetworkInterfaceType.Loopback)
            {
                return false;
            }

            if (!options.IncludeTunnelInterfaces
             && snapshot.InterfaceType == NetworkInterfaceType.Tunnel)
            {
                return false;
            }

            if (!options.IncludeVirtualInterfaces && snapshot.IsVirtual)
            {
                return false;
            }

            if (!options.IncludeHiddenOrFilterInterfaces
             && (snapshot.IsHiddenOrFilterInterface
              || NetworkInterfaceClassifier.IsHiddenOrFilter(snapshot)))
            {
                return false;
            }

            return options.IncludeInactiveInterfaces
                || snapshot.OperationalStatus == OperationalStatus.Up;
        }

        /// <summary>
        /// Reads IP properties from the underlying device or platform.
        /// </summary>
        /// <param name="networkInterface">The network interface used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        internal static void ReadIPProperties(NetworkInterface networkInterface, NetworkInterfaceSnapshot snapshot)
        {
            IPInterfaceProperties properties;

            try
            {
                properties = networkInterface.GetIPProperties();
            }
            catch
            {
                return;
            }

            snapshot.DNSSuffix = TryGet(() => properties.DnsSuffix);

            if (PlatformOperatingSystem.IsWindows())
            {
                snapshot.IsDNSEnabled        = TryGet(() => properties.IsDnsEnabled);
                snapshot.IsDynamicDNSEnabled = TryGet(() => properties.IsDynamicDnsEnabled);
            }

            snapshot.IPAddresses      = ReadUnicastAddresses(properties);
            snapshot.GatewayAddresses = ReadAddresses(() => properties.GatewayAddresses.Select(value => value.Address.ToString()));
            snapshot.DNSAddresses     = ReadAddresses(() => properties.DnsAddresses    .Select(value => value.ToString()));

            if (PlatformOperatingSystem.IsWindows()
             || PlatformOperatingSystem.IsLinux())
            {
                snapshot.DHCPServerAddresses = ReadAddresses(() => properties.DhcpServerAddresses.Select(value => value.ToString()));
            }

            try
            {
                var ipv4Properties = properties.GetIPv4Properties();

                if (ipv4Properties != null)
                {
                    if (PlatformOperatingSystem.IsWindows())
                    {
                        snapshot.IsDHCPEnabled = ipv4Properties.IsDhcpEnabled;
                    }

                    if (ipv4Properties.Mtu > 0)
                    {
                        snapshot.MTU = ipv4Properties.Mtu;
                    }
                }
            }
            catch
            {
                // IPv4 information is optional for IPv6-only interfaces.
            }

            if (!snapshot.MTU.HasValue)
            {
                try
                {
                    var ipv6Properties = properties.GetIPv6Properties();

                    if (ipv6Properties != null && ipv6Properties.Mtu > 0)
                    {
                        snapshot.MTU = ipv6Properties.Mtu;
                    }
                }
                catch
                {
                    // IPv6 properties are not available on every platform.
                }
            }
        }

        /// <summary>
        /// Reads unicast addresses from the underlying device or platform.
        /// </summary>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The unicast addresses entries read from the underlying device or platform.</returns>
        internal static IReadOnlyList<NetworkAddressInfo> ReadUnicastAddresses(IPInterfaceProperties properties)
        {
            try
            {
                var result = new List<NetworkAddressInfo>();

                // Convert every unicast address into the portable address and prefix-length model.
                foreach (var address in properties.UnicastAddresses)
                {
                    if (address?.Address == null)
                    {
                        continue;
                    }

                    var information = new NetworkAddressInfo
                    {
                        Address       = address.Address.ToString(),
                        AddressFamily = address.Address.AddressFamily,
                    };

                    try
                    {
                        information.PrefixLength = address.PrefixLength;
                    }
                    catch
                    {
                        // PrefixLength is not implemented by every platform backend.
                    }

                    if (address.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        try
                        {
                            information.SubnetMask = address.IPv4Mask?.ToString() ?? string.Empty;
                        }
                        catch
                        {
                            // IPv4Mask may be unavailable on Unix implementations.
                        }
                    }

                    result.Add(information);
                }

                return result;
            }
            catch
            {
                return Array.Empty<NetworkAddressInfo>();
            }
        }

        /// <summary>
        /// Reads addresses from the underlying device or platform.
        /// </summary>
        /// <param name="read">The read used by the operation.</param>
        /// <returns>The addresses entries read from the underlying device or platform.</returns>
        internal static IReadOnlyList<string> ReadAddresses(Func<IEnumerable<string>> read)
        {
            try
            {
                return read()
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch
            {
                return Array.Empty<string>();
            }
        }

        /// <summary>
        /// Reads statistics from the underlying device or platform.
        /// </summary>
        /// <param name="networkInterface">The network interface used by the operation.</param>
        /// <param name="interfaceID">The interface identifier.</param>
        /// <returns>The statistics value read from the underlying device or platform.</returns>
        internal static NetworkInterfaceReading ReadStatistics(NetworkInterface networkInterface, string interfaceID)
        {
            var reading = new NetworkInterfaceReading
            {
                ID = interfaceID ?? string.Empty,
            };

            try
            {
                var statistics = networkInterface.GetIPv4Statistics();

                reading.BytesReceived             = NonNegative(statistics.BytesReceived);
                reading.BytesSent                 = NonNegative(statistics.BytesSent);
                reading.UnicastPacketsReceived    = NonNegative(statistics.UnicastPacketsReceived);
                reading.UnicastPacketsSent        = NonNegative(statistics.UnicastPacketsSent);
                reading.NonUnicastPacketsReceived = NonNegative(statistics.NonUnicastPacketsReceived);

                if (!PlatformOperatingSystem.IsLinux())
                {
                    reading.NonUnicastPacketsSent = NonNegative(statistics.NonUnicastPacketsSent);
                }

                reading.IncomingPacketsDiscarded = NonNegative(statistics.IncomingPacketsDiscarded);

                if (PlatformOperatingSystem.IsWindows()
                 || PlatformOperatingSystem.IsLinux())
                {
                    reading.OutgoingPacketsDiscarded = NonNegative(statistics.OutgoingPacketsDiscarded);
                }

                reading.IncomingPacketsWithErrors = NonNegative(statistics.IncomingPacketsWithErrors);
                reading.OutgoingPacketsWithErrors = NonNegative(statistics.OutgoingPacketsWithErrors);

                if (!PlatformOperatingSystem.IsLinux())
                {
                    reading.IncomingUnknownProtocolPackets = NonNegative(statistics.IncomingUnknownProtocolPackets);
                }

                reading.OutputQueueLength = NonNegative(statistics.OutputQueueLength);
            }
            catch
            {
                // Statistics are optional for interfaces that disappeared during the read.
            }

            return reading;
        }

        /// <summary>
        /// Applies statistics.
        /// </summary>
        /// <param name="reading">The reading used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        internal static void ApplyStatistics(NetworkInterfaceReading reading, NetworkInterfaceSnapshot snapshot)
        {
            snapshot.BytesReceived                  = reading.BytesReceived;
            snapshot.BytesSent                      = reading.BytesSent;
            snapshot.UnicastPacketsReceived         = reading.UnicastPacketsReceived;
            snapshot.UnicastPacketsSent             = reading.UnicastPacketsSent;
            snapshot.NonUnicastPacketsReceived      = reading.NonUnicastPacketsReceived;
            snapshot.NonUnicastPacketsSent          = reading.NonUnicastPacketsSent;
            snapshot.IncomingPacketsDiscarded       = reading.IncomingPacketsDiscarded;
            snapshot.OutgoingPacketsDiscarded       = reading.OutgoingPacketsDiscarded;
            snapshot.IncomingPacketsWithErrors      = reading.IncomingPacketsWithErrors;
            snapshot.OutgoingPacketsWithErrors      = reading.OutgoingPacketsWithErrors;
            snapshot.IncomingUnknownProtocolPackets = reading.IncomingUnknownProtocolPackets;
            snapshot.OutputQueueLength              = reading.OutputQueueLength;
        }

        /// <summary>
        /// Retrieves stable interface ID.
        /// </summary>
        /// <param name="networkInterface">The network interface used by the operation.</param>
        /// <returns>The requested stable interface ID.</returns>
        internal static string GetStableInterfaceID(NetworkInterface networkInterface)
        {
            var id = TryGet(() => networkInterface.Id);

            if (!string.IsNullOrWhiteSpace(id))
            {
                return id.Trim();
            }

            var name = TryGet(() => networkInterface.Name);

            return string.IsNullOrWhiteSpace(name)
                 ? TryGet(() => networkInterface.Description)
                 : name.Trim();
        }

        /// <summary>
        /// Formats MAC address.
        /// </summary>
        /// <param name="address">The address used by the operation.</param>
        /// <returns>The formatted MAC address text.</returns>
        internal static string FormatMACAddress(PhysicalAddress address)
        {
            byte[] bytes;

            try
            {
                bytes = address?.GetAddressBytes() ?? Array.Empty<byte>();
            }
            catch
            {
                return string.Empty;
            }

            return bytes.Length == 0
                 ? string.Empty
                 : string.Join("-", bytes.Select(value => value.ToString("X2")));
        }

        /// <summary>
        /// Processes non negative for the system network interface component.
        /// </summary>
        /// <param name="value">The value to use for non negative.</param>
        /// <returns>The value produced by non negative.</returns>
        internal static long NonNegative(long value)
        {
            return value < 0 ? 0 : value;
        }

        /// <summary>
        /// Attempts to get.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="read">The read used by the operation.</param>
        /// <param name="fallback">The fallback used by the operation.</param>
        /// <returns>The value produced by try get.</returns>
        internal static T TryGet<T>(Func<T> read, T fallback = default)
        {
            try
            {
                return read();
            }
            catch
            {
                return fallback;
            }
        }

        #endregion
    }
}

#pragma warning restore CA1416
