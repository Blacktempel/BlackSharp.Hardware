// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Models;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Enumeration
{
    /// <summary>
    /// Supplies network interfaces and their OS-specific metadata.
    /// </summary>
    internal interface INetworkInterfaceSource
    {
        #region Public

        /// <summary>
        /// Enumerates the current network interfaces.
        /// </summary>
        /// <returns>The interfaces available to the source.</returns>
        NetworkInterface[] GetInterfaces();

        /// <summary>
        /// Adds OS-specific device data to an interface snapshot.
        /// </summary>
        /// <param name="snapshot">The snapshot to enrich.</param>
        void EnrichSnapshot(NetworkInterfaceSnapshot snapshot);

        /// <summary>
        /// Adds OS-specific link data to an interface reading.
        /// </summary>
        /// <param name="networkInterface">The interface being sampled.</param>
        /// <param name="interfaceType">The reported network interface type.</param>
        /// <param name="reading">The reading to enrich.</param>
        void EnrichReading(NetworkInterface networkInterface, NetworkInterfaceType interfaceType, NetworkInterfaceReading reading);

        #endregion
    }
}
