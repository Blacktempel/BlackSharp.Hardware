// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Models;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Provides the network interface classifier implementation used by the hardware monitoring system.
    /// </summary>
    internal static class NetworkInterfaceClassifier
    {
        #region Fields

        /// <summary>
        /// Defines the bit mask used to extract hidden or filter characteristics mask.
        /// </summary>
        private const long HiddenOrFilterCharacteristicsMask =
            0x8 | 0x400 | 0x4000 | 0x40000;

        /// <summary>
        /// Stores the known virtual markers entries used by this component.
        /// </summary>
        private static readonly string[] VirtualMarkers =
        {
            "virtual",
            "hyper-v",
            "vmware",
            "virtualbox",
            "vpn",
            "wireguard",
            "tailscale",
            "zerotier",
            "docker",
            "container",
            "veth",
            "vethernet",
            "wsl",
            "tap",
            "tun",
            "loopback",
        };

        /// <summary>
        /// Stores the known hidden or filter markers entries used by this component.
        /// </summary>
        private static readonly string[] HiddenOrFilterMarkers =
        {
            "qos packet scheduler",
            "packet scheduler miniport",
            "native wifi filter driver",
            "wfp 802.3 mac layer lightweight filter",
            "wfp native mac layer lightweight filter",
            "microsoft wan miniport",
            "wan miniport (",
            "ms_psched",
            "ms_wfplwf",
            "ms_nativewifip",
            "ms_ndiswan",
        };

        #endregion

        #region Public

        /// <summary>
        /// Determines whether virtual.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsVirtual(NetworkInterfaceSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return false;
            }

            if (snapshot.InterfaceType == NetworkInterfaceType.Loopback
             || snapshot.InterfaceType == NetworkInterfaceType.Tunnel)
            {
                return true;
            }

            var identity = (snapshot.Name + " " + snapshot.Description).ToLowerInvariant();

            return VirtualMarkers.Any(marker => identity.Contains(marker));
        }

        /// <summary>
        /// Determines whether hidden or filter.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <param name="windowsComponentCharacteristics">
        /// The Windows component characteristics used by the operation.
        /// </param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsHiddenOrFilter(NetworkInterfaceSnapshot snapshot, long? windowsComponentCharacteristics = null)
        {
            if (snapshot == null)
            {
                return false;
            }

            if (windowsComponentCharacteristics.HasValue
             && (windowsComponentCharacteristics.Value & HiddenOrFilterCharacteristicsMask) != 0)
            {
                return true;
            }

            var identity = string.Join(
                    " ",
                    snapshot.Name,
                    snapshot.Description,
                    snapshot.Model,
                    snapshot.DriverName,
                    snapshot.PnPDeviceID)
                .ToLowerInvariant();

            return HiddenOrFilterMarkers.Any(marker => identity.Contains(marker));
        }

        #endregion
    }
}
