// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Network.Enumeration;
using BlackSharp.Hardware.Network.Models;
using BlackSharp.Hardware.Network.Monitoring;
using BlackSharp.Hardware.Network.Provider;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace BlackSharp.Hardware.Network.Tests
{
    /// <summary>
    /// Provides the network test data implementation used by the hardware monitoring system.
    /// </summary>
    internal static class NetworkTestData
    {
        #region Fields

        /// <summary>
        /// Defines the fixed MB value used by this component.
        /// </summary>
        public const long MB = 1_000_000L;

        #endregion

        #region Public

        /// <summary>
        /// Verifies that create snapshot.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="timestamp">The timestamp used by the operation.</param>
        /// <param name="bytesReceived">The bytes received used by the operation.</param>
        /// <param name="bytesSent">The bytes sent used by the operation.</param>
        /// <returns>A new snapshot instance.</returns>
        public static NetworkInterfaceSnapshot CreateSnapshot(
            string id = "adapter-1",
            string name = "Ethernet",
            long timestamp = 1_000,
            long bytesReceived = 10 * MB,
            long bytesSent = 5 * MB)
        {
            return new NetworkInterfaceSnapshot
            {
                ID                             = id,
                Name                           = name,
                Description                    = "Intel Ethernet Controller",
                Manufacturer                   = "Intel Corporation",
                Model                          = "Intel Ethernet Controller I226-V",
                PnPDeviceID                    = @"PCI\VEN_8086&DEV_125C",
                VendorID                       = "0x8086",
                DeviceID                       = "0x125C",
                SubsystemVendorID              = "0x1043",
                SubsystemDeviceID              = "0x87D2",
                BusAddress                     = "0000:04:00.0",
                DriverName                     = "e2fnexpress",
                DriverVersion                  = "2.1.4.3",
                DriverDate                     = "2026-01-02",
                InterfaceType                  = NetworkInterfaceType.Ethernet,
                OperationalStatus              = OperationalStatus.Up,
                SupportsMulticast              = true,
                SupportsIPv4                   = true,
                SupportsIPv6                   = true,
                IsDHCPEnabled                  = true,
                IsDNSEnabled                   = true,
                IsDynamicDNSEnabled            = true,
                MTU                            = 1500,
                MaximumLinkSpeedBitsPerSecond  = 2_500_000_000,
                ReceiveLinkSpeedBitsPerSecond  = 100_000_000,
                TransmitLinkSpeedBitsPerSecond = 100_000_000,
                ReceiveBufferSize              = 512,
                TransmitBufferSize             = 256,
                BufferSizeUnit                 = NetworkBufferSizeUnit.Descriptors,
                DNSSuffix                      = "example.test",
                MACAddresses                   = new[] { "00-11-22-33-44-55" },
                IPAddresses = new[]
                {
                    new NetworkAddressInfo
                    {
                        Address       = "192.0.2.10",
                        AddressFamily = AddressFamily.InterNetwork,
                        PrefixLength  = 24,
                        SubnetMask    = "255.255.255.0",
                    },
                    new NetworkAddressInfo
                    {
                        Address       = "2001:db8::10",
                        AddressFamily = AddressFamily.InterNetworkV6,
                        PrefixLength  = 64,
                    },
                },
                GatewayAddresses               = new[] { "192.0.2.1" },
                DNSAddresses                   = new[] { "192.0.2.53", "2001:db8::53" },
                DHCPServerAddresses            = new[] { "192.0.2.2" },
                BytesReceived                  = bytesReceived,
                BytesSent                      = bytesSent,
                UnicastPacketsReceived         = 1000,
                UnicastPacketsSent             = 500,
                NonUnicastPacketsReceived      = 10,
                NonUnicastPacketsSent          = 5,
                IncomingPacketsDiscarded       = 2,
                OutgoingPacketsDiscarded       = 3,
                IncomingPacketsWithErrors      = 4,
                OutgoingPacketsWithErrors      = 5,
                IncomingUnknownProtocolPackets = 6,
                OutputQueueLength              = 7,
                Timestamp                      = timestamp,
                TimestampFrequency             = 1000,
            };
        }

        /// <summary>
        /// Verifies that create options.
        /// </summary>
        /// <returns>A new options instance.</returns>
        public static NetworkHardwareProviderOptions CreateOptions()
        {
            return new NetworkHardwareProviderOptions
            {
                EnableHardwareChangeMonitoring = false,
                IncludeInactiveInterfaces      = true,
                IncludeVirtualInterfaces       = true,
                SensorLifecycleOptions = new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 0,
                },
            };
        }

        #endregion
    }

    /// <summary>
    /// Discovers fake network interface entries exposed by the system.
    /// </summary>
    internal sealed class FakeNetworkInterfaceEnumerator : INetworkInterfaceEnumerator
    {
        #region Fields

        /// <summary>
        /// Stores the known snapshots entries used by this component.
        /// </summary>
        private IReadOnlyList<NetworkInterfaceSnapshot> _snapshots =
            Array.Empty<NetworkInterfaceSnapshot>();

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the throw on enumeration.
        /// </summary>
        public bool ThrowOnEnumeration
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the throw on read.
        /// </summary>
        public bool ThrowOnRead
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets whether discovery returns no result.
        /// </summary>
        public bool ReturnNullOnEnumeration { get; set; }

        /// <summary>
        /// Gets or sets whether discovery returns candidates before applying the requested filters.
        /// </summary>
        public bool IgnoreEnumerationOptions { get; set; }

        /// <summary>
        /// Gets or sets the full enumeration count.
        /// </summary>
        public int FullEnumerationCount { get; private set; }

        /// <summary>
        /// Gets or sets the last full enumeration result count.
        /// </summary>
        public int LastFullEnumerationResultCount { get; private set; }

        /// <summary>
        /// Gets or sets the last requested interface IDs associated with this instance.
        /// </summary>
        public IReadOnlyList<string> LastRequestedInterfaceIDs { get; private set; } =
            Array.Empty<string>();

        /// <summary>
        /// Gets or sets the reading enumeration count.
        /// </summary>
        public int ReadingEnumerationCount { get; private set; }

        /// <summary>
        /// Gets or sets the single reading count.
        /// </summary>
        public int SingleReadingCount { get; private set; }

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
            ++FullEnumerationCount;
            if (ThrowOnEnumeration)
            {
                throw new NetworkInformationException();
            }

            if (ReturnNullOnEnumeration)
            {
                return null;
            }

            if (IgnoreEnumerationOptions)
            {
                LastFullEnumerationResultCount = _snapshots.Count;

                return _snapshots.Select(snapshot => snapshot.Clone()).ToArray();
            }

            options ??= new NetworkInterfaceEnumerationOptions();

            var result = _snapshots
                .Where(snapshot =>
                    (options.IncludeLoopbackInterfaces
                  || snapshot.InterfaceType != NetworkInterfaceType.Loopback)
                 && (options.IncludeTunnelInterfaces
                  || snapshot.InterfaceType != NetworkInterfaceType.Tunnel)
                 && (options.IncludeVirtualInterfaces || !snapshot.IsVirtual)
                 && (options.IncludeHiddenOrFilterInterfaces
                  || !snapshot.IsHiddenOrFilterInterface)
                 && (options.IncludeInactiveInterfaces
                  || snapshot.OperationalStatus == OperationalStatus.Up))
                .Select(snapshot => snapshot.Clone())
                .ToArray();

            LastFullEnumerationResultCount = result.Length;

            return result;
        }

        /// <inheritdoc/>
        public IReadOnlyList<NetworkInterfaceReading> GetNetworkInterfaceReadings(IReadOnlyCollection<string> interfaceIDs)
        {
            ++ReadingEnumerationCount;
            if (ThrowOnRead)
            {
                throw new NetworkInformationException();
            }

            var requestedInterfaceIDs = new HashSet<string>(interfaceIDs ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);

            LastRequestedInterfaceIDs = requestedInterfaceIDs.ToArray();

            return _snapshots
                .Where(snapshot => requestedInterfaceIDs.Contains(snapshot.ID))
                .Select(NetworkInterfaceReading.FromSnapshot)
                .ToArray();
        }

        /// <inheritdoc/>
        public bool TryGetNetworkInterface(string interfaceID, out NetworkInterfaceSnapshot networkInterface)
        {
            if (ThrowOnRead)
            {
                throw new NetworkInformationException();
            }

            var match = _snapshots.FirstOrDefault(
                snapshot => StringComparer.OrdinalIgnoreCase.Equals(snapshot.ID, interfaceID));

            networkInterface = match?.Clone();

            return networkInterface != null;
        }

        /// <inheritdoc/>
        public bool TryGetNetworkInterfaceReading(string interfaceID, out NetworkInterfaceReading reading)
        {
            ++SingleReadingCount;
            if (ThrowOnRead)
            {
                throw new NetworkInformationException();
            }

            var match = _snapshots.FirstOrDefault(
                snapshot => StringComparer.OrdinalIgnoreCase.Equals(snapshot.ID, interfaceID));

            reading = match == null
                ? null
                : NetworkInterfaceReading.FromSnapshot(match);

            return reading != null;
        }

        /// <summary>
        /// Verifies that set snapshots.
        /// </summary>
        /// <param name="snapshots">The snapshots used by the operation.</param>
        public void SetSnapshots(params NetworkInterfaceSnapshot[] snapshots)
        {
            _snapshots = (snapshots ?? Array.Empty<NetworkInterfaceSnapshot>())
                .Where(snapshot => snapshot != null)
                .Select(snapshot => snapshot.Clone())
                .ToArray();
        }

        #endregion
    }

    /// <summary>
    /// Monitors fake network change state and reports relevant changes.
    /// </summary>
    internal sealed class FakeNetworkChangeMonitor : INetworkChangeMonitor
    {
        #region Properties

        /// <summary>
        /// Gets or sets a value indicating whether the disposed condition is present.
        /// </summary>
        public bool IsDisposed
        {
            get; private set;
        }

        #endregion

        #region Public

        /// <summary>
        /// Verifies that raise changed.
        /// </summary>
        public void RaiseChanged()
        {
            NetworkChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            IsDisposed = true;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler NetworkChanged;

        #endregion
    }
}
