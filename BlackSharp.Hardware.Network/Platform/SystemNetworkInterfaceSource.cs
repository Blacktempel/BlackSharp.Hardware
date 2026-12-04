// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Enumeration;
using BlackSharp.Hardware.Network.Models;
using System.Net.NetworkInformation;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Enumerates framework network interfaces and reads OS-specific adapter metadata.
    /// </summary>
    internal sealed class SystemNetworkInterfaceSource : INetworkInterfaceSource
    {
        #region Public

        /// <inheritdoc/>
        public NetworkInterface[] GetInterfaces()
        {
            return NetworkInterface.GetAllNetworkInterfaces();
        }

        /// <inheritdoc/>
        public void EnrichSnapshot(NetworkInterfaceSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            try
            {
                if (PlatformOperatingSystem.IsWindows())
                {
                    WindowsNetworkAdapterMetadataReader.Enrich(snapshot);
                }
                else if (PlatformOperatingSystem.IsLinux())
                {
                    LinuxNetworkAdapterMetadataReader.Instance.Enrich(snapshot);
                }
            }
            catch
            {
                // Platform enrichment must never make portable discovery fail.
            }

            if (string.IsNullOrWhiteSpace(snapshot.Manufacturer))
            {
                snapshot.Manufacturer = NetworkVendorResolver.Resolve(snapshot.VendorID);
            }

            if (string.IsNullOrWhiteSpace(snapshot.Model))
            {
                snapshot.Model = snapshot.Description ?? string.Empty;
            }

            snapshot.IsVirtual = snapshot.IsVirtual || NetworkInterfaceClassifier.IsVirtual(snapshot);

            snapshot.IsHiddenOrFilterInterface = snapshot.IsHiddenOrFilterInterface
                                              || NetworkInterfaceClassifier.IsHiddenOrFilter(snapshot);
        }

        /// <inheritdoc/>
        public void EnrichReading(NetworkInterface networkInterface, NetworkInterfaceType interfaceType, NetworkInterfaceReading reading)
        {
            if (interfaceType == NetworkInterfaceType.Wireless80211
             && PlatformOperatingSystem.IsWindows())
            {
                var wirelessSnapshot = new NetworkInterfaceSnapshot
                {
                    ID                             = reading.ID,
                    InterfaceType                  = interfaceType,
                    ReceiveLinkSpeedBitsPerSecond  = reading.ReceiveLinkSpeedBitsPerSecond,
                    TransmitLinkSpeedBitsPerSecond = reading.TransmitLinkSpeedBitsPerSecond,
                };

                WindowsWirelessMetadataReader.Enrich(wirelessSnapshot);

                reading.WirelessNetworkName            = wirelessSnapshot.WirelessNetworkName;
                reading.WirelessSignalQualityPercent   = wirelessSnapshot.WirelessSignalQualityPercent;
                reading.ReceiveLinkSpeedBitsPerSecond  = wirelessSnapshot.ReceiveLinkSpeedBitsPerSecond;
                reading.TransmitLinkSpeedBitsPerSecond = wirelessSnapshot.TransmitLinkSpeedBitsPerSecond;
            }
            else if (PlatformOperatingSystem.IsLinux()
                  && LinuxNetworkAdapterMetadataReader.Instance.IsWirelessInterface(networkInterface.Name))
            {
                var wireless = LinuxNetworkAdapterMetadataReader.Instance.ReadWirelessLink(networkInterface.Name);

                reading.WirelessNetworkName            = wireless.NetworkName;
                reading.WirelessSignalQualityPercent   = wireless.SignalQualityPercent;
                reading.ReceiveLinkSpeedBitsPerSecond  = wireless.ReceiveRateBitsPerSecond ?? reading.ReceiveLinkSpeedBitsPerSecond;
                reading.TransmitLinkSpeedBitsPerSecond = wireless.TransmitRateBitsPerSecond ?? reading.TransmitLinkSpeedBitsPerSecond;
            }
        }

        #endregion
    }
}
