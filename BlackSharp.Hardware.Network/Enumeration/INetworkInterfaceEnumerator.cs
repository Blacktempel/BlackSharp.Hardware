// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Models;

namespace BlackSharp.Hardware.Network.Enumeration
{
    /// <summary>
    /// Defines the contract for network interface operations.
    /// </summary>
    public interface INetworkInterfaceEnumerator
    {
        #region Public

        /// <summary>
        /// Retrieves network interfaces.
        /// </summary>
        /// <returns>The requested network interfaces entries.</returns>
        IReadOnlyList<NetworkInterfaceSnapshot> GetNetworkInterfaces();

        /// <summary>
        /// Retrieves network interfaces.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The requested network interfaces entries.</returns>
        IReadOnlyList<NetworkInterfaceSnapshot> GetNetworkInterfaces(NetworkInterfaceEnumerationOptions options);

        /// <summary>
        /// Retrieves network interface readings.
        /// </summary>
        /// <param name="interfaceIDs">The interface IDs used by the operation.</param>
        /// <returns>The requested network interface readings entries.</returns>
        IReadOnlyList<NetworkInterfaceReading> GetNetworkInterfaceReadings(IReadOnlyCollection<string> interfaceIDs);

        /// <summary>
        /// Attempts to get network interface.
        /// </summary>
        /// <param name="interfaceID">The interface identifier.</param>
        /// <param name="networkInterface">When this method returns, contains the network interface result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetNetworkInterface(string interfaceID, out NetworkInterfaceSnapshot networkInterface);

        /// <summary>
        /// Attempts to get network interface reading.
        /// </summary>
        /// <param name="interfaceID">The interface identifier.</param>
        /// <param name="reading">When this method returns, contains the reading result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetNetworkInterfaceReading(string interfaceID, out NetworkInterfaceReading reading);

        #endregion
    }
}
