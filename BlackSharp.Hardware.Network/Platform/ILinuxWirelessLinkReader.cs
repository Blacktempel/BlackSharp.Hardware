// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Reads association metadata from the Linux wireless driver.
    /// </summary>
    internal interface ILinuxWirelessLinkReader
    {
        #region Public

        /// <summary>
        /// Reads the current wireless association and negotiated link rates.
        /// </summary>
        /// <param name="interfaceName">The Linux wireless interface name.</param>
        /// <param name="result">The link details to populate when available.</param>
        void ReadWirelessLink(string interfaceName, LinuxWirelessLinkInfo result);

        #endregion
    }
}
