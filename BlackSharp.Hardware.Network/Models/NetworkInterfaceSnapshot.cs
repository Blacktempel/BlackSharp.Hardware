// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Models
{
    /// <summary>
    /// Provides the network interface snapshot implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class NetworkInterfaceSnapshot
    {
        #region Properties

        /// <summary>
        /// Gets or sets the stable identifier associated with this instance.
        /// </summary>
        public string ID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the manufacturer.
        /// </summary>
        public string Manufacturer { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the model.
        /// </summary>
        public string Model { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the pn P device identifier.
        /// </summary>
        public string PnPDeviceID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vendor identifier.
        /// </summary>
        public string VendorID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the device identifier.
        /// </summary>
        public string DeviceID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the subsystem vendor identifier.
        /// </summary>
        public string SubsystemVendorID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the subsystem device identifier.
        /// </summary>
        public string SubsystemDeviceID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the bus address.
        /// </summary>
        public string BusAddress { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the driver name.
        /// </summary>
        public string DriverName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the driver version.
        /// </summary>
        public string DriverVersion { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the driver date.
        /// </summary>
        public string DriverDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the interface type.
        /// </summary>
        public NetworkInterfaceType InterfaceType { get; set; } = NetworkInterfaceType.Unknown;

        /// <summary>
        /// Gets or sets the operational status.
        /// </summary>
        public OperationalStatus OperationalStatus { get; set; } = OperationalStatus.Unknown;

        /// <summary>
        /// Gets or sets a value indicating whether the receive only condition is present.
        /// </summary>
        public bool IsReceiveOnly { get; set; }
        /// <summary>
        /// Gets or sets a value indicating whether this instance supports multicast.
        /// </summary>
        public bool SupportsMulticast { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this instance supports I pv 4.
        /// </summary>
        public bool SupportsIPv4 { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this instance supports I pv 6.
        /// </summary>
        public bool SupportsIPv6 { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the virtual condition is present.
        /// </summary>
        public bool IsVirtual { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the hidden or filter interface condition is present.
        /// </summary>
        public bool IsHiddenOrFilterInterface { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the DHCP enabled condition is present.
        /// </summary>
        public bool IsDHCPEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the DNS enabled condition is present.
        /// </summary>
        public bool IsDNSEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the dynamic DNS enabled condition is present.
        /// </summary>
        public bool IsDynamicDNSEnabled { get; set; }

        /// <summary>
        /// Gets or sets the MTU.
        /// </summary>
        public int? MTU { get; set; }

        /// <summary>
        /// Gets or sets the maximum link speed bits per second.
        /// </summary>
        public long? MaximumLinkSpeedBitsPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the receive link speed bits per second.
        /// </summary>
        public long? ReceiveLinkSpeedBitsPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the transmit link speed bits per second.
        /// </summary>
        public long? TransmitLinkSpeedBitsPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the receive buffer size.
        /// </summary>
        public long? ReceiveBufferSize { get; set; }

        /// <summary>
        /// Gets or sets the transmit buffer size.
        /// </summary>
        public long? TransmitBufferSize { get; set; }

        /// <summary>
        /// Gets or sets the buffer size unit.
        /// </summary>
        public NetworkBufferSizeUnit BufferSizeUnit { get; set; } = NetworkBufferSizeUnit.Unknown;

        /// <summary>
        /// Gets or sets the DNS suffix.
        /// </summary>
        public string DNSSuffix { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the wireless network name.
        /// </summary>
        public string WirelessNetworkName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the wireless signal quality percent.
        /// </summary>
        public double? WirelessSignalQualityPercent { get; set; }

        /// <summary>
        /// Gets or sets the MAC addresses associated with this instance.
        /// </summary>
        public IReadOnlyList<string> MACAddresses { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Gets or sets the IP addresses associated with this instance.
        /// </summary>
        public IReadOnlyList<NetworkAddressInfo> IPAddresses { get; set; } = Array.Empty<NetworkAddressInfo>();

        /// <summary>
        /// Gets or sets the gateway addresses associated with this instance.
        /// </summary>
        public IReadOnlyList<string> GatewayAddresses { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Gets or sets the DNS addresses associated with this instance.
        /// </summary>
        public IReadOnlyList<string> DNSAddresses { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Gets or sets the DHCP server addresses associated with this instance.
        /// </summary>
        public IReadOnlyList<string> DHCPServerAddresses { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Gets or sets the bytes received.
        /// </summary>
        public long BytesReceived { get; set; }

        /// <summary>
        /// Gets or sets the bytes sent.
        /// </summary>
        public long BytesSent { get; set; }

        /// <summary>
        /// Gets or sets the unicast packets received.
        /// </summary>
        public long UnicastPacketsReceived { get; set; }

        /// <summary>
        /// Gets or sets the unicast packets sent.
        /// </summary>
        public long UnicastPacketsSent { get; set; }

        /// <summary>
        /// Gets or sets the non unicast packets received.
        /// </summary>
        public long NonUnicastPacketsReceived { get; set; }

        /// <summary>
        /// Gets or sets the non unicast packets sent.
        /// </summary>
        public long NonUnicastPacketsSent { get; set; }

        /// <summary>
        /// Gets or sets the incoming packets discarded.
        /// </summary>
        public long IncomingPacketsDiscarded { get; set; }

        /// <summary>
        /// Gets or sets the outgoing packets discarded.
        /// </summary>
        public long OutgoingPacketsDiscarded { get; set; }

        /// <summary>
        /// Gets or sets the incoming packets with errors.
        /// </summary>
        public long IncomingPacketsWithErrors { get; set; }

        /// <summary>
        /// Gets or sets the outgoing packets with errors.
        /// </summary>
        public long OutgoingPacketsWithErrors { get; set; }

        /// <summary>
        /// Gets or sets the incoming unknown protocol packets.
        /// </summary>
        public long IncomingUnknownProtocolPackets { get; set; }

        /// <summary>
        /// Gets or sets the output queue length.
        /// </summary>
        public long OutputQueueLength { get; set; }

        /// <summary>
        /// Gets or sets the timestamp.
        /// </summary>
        public long Timestamp { get; set; } = Stopwatch.GetTimestamp();

        /// <summary>
        /// Gets or sets the timestamp frequency.
        /// </summary>
        public long TimestampFrequency { get; set; } = Stopwatch.Frequency;

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the network interface snapshot component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public NetworkInterfaceSnapshot Clone()
        {
            // Scalars and immutable strings copy directly; normalize optional text to a stable empty value.
            return new NetworkInterfaceSnapshot
            {
                ID                             = ID ?? string.Empty,
                Name                           = Name ?? string.Empty,
                Description                    = Description ?? string.Empty,
                Manufacturer                   = Manufacturer ?? string.Empty,
                Model                          = Model ?? string.Empty,
                PnPDeviceID                    = PnPDeviceID ?? string.Empty,
                VendorID                       = VendorID ?? string.Empty,
                DeviceID                       = DeviceID ?? string.Empty,
                SubsystemVendorID              = SubsystemVendorID ?? string.Empty,
                SubsystemDeviceID              = SubsystemDeviceID ?? string.Empty,
                BusAddress                     = BusAddress ?? string.Empty,
                DriverName                     = DriverName ?? string.Empty,
                DriverVersion                  = DriverVersion ?? string.Empty,
                DriverDate                     = DriverDate ?? string.Empty,
                InterfaceType                  = InterfaceType,
                OperationalStatus              = OperationalStatus,
                IsReceiveOnly                  = IsReceiveOnly,
                SupportsMulticast              = SupportsMulticast,
                SupportsIPv4                   = SupportsIPv4,
                SupportsIPv6                   = SupportsIPv6,
                IsVirtual                      = IsVirtual,
                IsHiddenOrFilterInterface      = IsHiddenOrFilterInterface,
                IsDHCPEnabled                  = IsDHCPEnabled,
                IsDNSEnabled                   = IsDNSEnabled,
                IsDynamicDNSEnabled            = IsDynamicDNSEnabled,
                MTU                            = MTU,
                MaximumLinkSpeedBitsPerSecond  = MaximumLinkSpeedBitsPerSecond,
                ReceiveLinkSpeedBitsPerSecond  = ReceiveLinkSpeedBitsPerSecond,
                TransmitLinkSpeedBitsPerSecond = TransmitLinkSpeedBitsPerSecond,
                ReceiveBufferSize              = ReceiveBufferSize,
                TransmitBufferSize             = TransmitBufferSize,
                BufferSizeUnit                 = BufferSizeUnit,
                DNSSuffix                      = DNSSuffix ?? string.Empty,
                WirelessNetworkName            = WirelessNetworkName ?? string.Empty,
                WirelessSignalQualityPercent   = WirelessSignalQualityPercent,
                MACAddresses                   = CloneStrings(MACAddresses),

                // Deep-copy mutable address records and arrays so polling cannot alter an earlier snapshot.
                IPAddresses                    = (IPAddresses ?? Array.Empty<NetworkAddressInfo>())
                    .Where(value => value != null)
                    .Select(value => value.Clone())
                    .ToArray(),
                GatewayAddresses               = CloneStrings(GatewayAddresses),
                DNSAddresses                   = CloneStrings(DNSAddresses),
                DHCPServerAddresses            = CloneStrings(DHCPServerAddresses),
                BytesReceived                  = BytesReceived,
                BytesSent                      = BytesSent,
                UnicastPacketsReceived         = UnicastPacketsReceived,
                UnicastPacketsSent             = UnicastPacketsSent,
                NonUnicastPacketsReceived      = NonUnicastPacketsReceived,
                NonUnicastPacketsSent          = NonUnicastPacketsSent,
                IncomingPacketsDiscarded       = IncomingPacketsDiscarded,
                OutgoingPacketsDiscarded       = OutgoingPacketsDiscarded,
                IncomingPacketsWithErrors      = IncomingPacketsWithErrors,
                OutgoingPacketsWithErrors      = OutgoingPacketsWithErrors,
                IncomingUnknownProtocolPackets = IncomingUnknownProtocolPackets,
                OutputQueueLength              = OutputQueueLength,
                Timestamp                      = Timestamp,
                TimestampFrequency             = TimestampFrequency,
            };
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes clone strings for the network interface snapshot component.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>The clone strings entries.</returns>
        private static IReadOnlyList<string> CloneStrings(IReadOnlyList<string> values)
        {
            return (values ?? Array.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        #endregion
    }
}
