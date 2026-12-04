// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Models
{
    /// <summary>
    /// Provides the network interface reading implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class NetworkInterfaceReading
    {
        #region Properties

        /// <summary>
        /// Gets or sets the stable identifier associated with this instance.
        /// </summary>
        public string ID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the operational status.
        /// </summary>
        public OperationalStatus OperationalStatus { get; set; } = OperationalStatus.Unknown;

        /// <summary>
        /// Gets or sets the receive link speed bits per second.
        /// </summary>
        public long? ReceiveLinkSpeedBitsPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the transmit link speed bits per second.
        /// </summary>
        public long? TransmitLinkSpeedBitsPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the wireless network name.
        /// </summary>
        public string WirelessNetworkName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the wireless signal quality percent.
        /// </summary>
        public double? WirelessSignalQualityPercent { get; set; }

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
        /// Applies to.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="snapshot"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="snapshot"/> is invalid.</exception>
        public void ApplyTo(NetworkInterfaceSnapshot snapshot)
        {
            // A reading may update only the snapshot with the same stable interface ID. Apply all
            // volatile counters and link state together as one sampling cycle.
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (!StringComparer.OrdinalIgnoreCase.Equals(ID, snapshot.ID))
            {
                throw new ArgumentException("The reading belongs to a different network interface.", nameof(snapshot));
            }

            snapshot.OperationalStatus              = OperationalStatus;
            snapshot.ReceiveLinkSpeedBitsPerSecond  = ReceiveLinkSpeedBitsPerSecond;
            snapshot.TransmitLinkSpeedBitsPerSecond = TransmitLinkSpeedBitsPerSecond;
            snapshot.WirelessNetworkName            = WirelessNetworkName ?? string.Empty;
            snapshot.WirelessSignalQualityPercent   = WirelessSignalQualityPercent;
            snapshot.BytesReceived                  = BytesReceived;
            snapshot.BytesSent                      = BytesSent;
            snapshot.UnicastPacketsReceived         = UnicastPacketsReceived;
            snapshot.UnicastPacketsSent             = UnicastPacketsSent;
            snapshot.NonUnicastPacketsReceived      = NonUnicastPacketsReceived;
            snapshot.NonUnicastPacketsSent          = NonUnicastPacketsSent;
            snapshot.IncomingPacketsDiscarded       = IncomingPacketsDiscarded;
            snapshot.OutgoingPacketsDiscarded       = OutgoingPacketsDiscarded;
            snapshot.IncomingPacketsWithErrors      = IncomingPacketsWithErrors;
            snapshot.OutgoingPacketsWithErrors      = OutgoingPacketsWithErrors;
            snapshot.IncomingUnknownProtocolPackets = IncomingUnknownProtocolPackets;
            snapshot.OutputQueueLength              = OutputQueueLength;
            snapshot.Timestamp                      = Timestamp;
            snapshot.TimestampFrequency             = TimestampFrequency;
        }

        /// <summary>
        /// Processes clone for the network interface reading component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public NetworkInterfaceReading Clone()
        {
            return new NetworkInterfaceReading
            {
                ID                             = ID ?? string.Empty,
                OperationalStatus              = OperationalStatus,
                ReceiveLinkSpeedBitsPerSecond  = ReceiveLinkSpeedBitsPerSecond,
                TransmitLinkSpeedBitsPerSecond = TransmitLinkSpeedBitsPerSecond,
                WirelessNetworkName            = WirelessNetworkName ?? string.Empty,
                WirelessSignalQualityPercent   = WirelessSignalQualityPercent,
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

        /// <summary>
        /// Processes from snapshot for the network interface reading component.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <returns>The value produced by from snapshot.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="snapshot"/> is <see langword="null"/>.
        /// </exception>
        public static NetworkInterfaceReading FromSnapshot(NetworkInterfaceSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            return new NetworkInterfaceReading
            {
                ID                             = snapshot.ID ?? string.Empty,
                OperationalStatus              = snapshot.OperationalStatus,
                ReceiveLinkSpeedBitsPerSecond  = snapshot.ReceiveLinkSpeedBitsPerSecond,
                TransmitLinkSpeedBitsPerSecond = snapshot.TransmitLinkSpeedBitsPerSecond,
                WirelessNetworkName            = snapshot.WirelessNetworkName ?? string.Empty,
                WirelessSignalQualityPercent   = snapshot.WirelessSignalQualityPercent,
                BytesReceived                  = snapshot.BytesReceived,
                BytesSent                      = snapshot.BytesSent,
                UnicastPacketsReceived         = snapshot.UnicastPacketsReceived,
                UnicastPacketsSent             = snapshot.UnicastPacketsSent,
                NonUnicastPacketsReceived      = snapshot.NonUnicastPacketsReceived,
                NonUnicastPacketsSent          = snapshot.NonUnicastPacketsSent,
                IncomingPacketsDiscarded       = snapshot.IncomingPacketsDiscarded,
                OutgoingPacketsDiscarded       = snapshot.OutgoingPacketsDiscarded,
                IncomingPacketsWithErrors      = snapshot.IncomingPacketsWithErrors,
                OutgoingPacketsWithErrors      = snapshot.OutgoingPacketsWithErrors,
                IncomingUnknownProtocolPackets = snapshot.IncomingUnknownProtocolPackets,
                OutputQueueLength              = snapshot.OutputQueueLength,
                Timestamp                      = snapshot.Timestamp,
                TimestampFrequency             = snapshot.TimestampFrequency,
            };
        }

        #endregion
    }
}
