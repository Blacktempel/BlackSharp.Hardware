// SPDX-License-Identifier: MPL-2.0

using System.Net.Sockets;

namespace BlackSharp.Hardware.Network.Models
{
    /// <summary>
    /// Provides the network address info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class NetworkAddressInfo
    {
        #region Properties

        /// <summary>
        /// Gets or sets the address.
        /// </summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the address family.
        /// </summary>
        public AddressFamily AddressFamily { get; set; } = AddressFamily.Unspecified;

        /// <summary>
        /// Gets or sets the prefix length.
        /// </summary>
        public int? PrefixLength { get; set; }

        /// <summary>
        /// Gets or sets the subnet mask.
        /// </summary>
        public string SubnetMask { get; set; } = string.Empty;

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the network address info component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public NetworkAddressInfo Clone()
        {
            return new NetworkAddressInfo
            {
                Address       = Address ?? string.Empty,
                AddressFamily = AddressFamily,
                PrefixLength  = PrefixLength,
                SubnetMask    = SubnetMask ?? string.Empty,
            };
        }

        #endregion
    }
}
