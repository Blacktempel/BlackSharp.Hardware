// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Describes the negotiated Linux wireless connection reported by the kernel's nl80211 interface.
    /// </summary>
    internal sealed class LinuxWirelessLinkInfo
    {
        #region Properties

        /// <summary>
        /// Gets or sets the connected network name.
        /// </summary>
        public string NetworkName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the receive PHY rate in bits per second.
        /// </summary>
        public long? ReceiveRateBitsPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the transmit PHY rate in bits per second.
        /// </summary>
        public long? TransmitRateBitsPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the normalized signal quality when legacy wireless statistics provide it.
        /// </summary>
        public double? SignalQualityPercent { get; set; }

        /// <summary>
        /// Gets or sets the monotonic timestamp when this link snapshot was read.
        /// </summary>
        public long SampleTimestamp { get; set; }

        #endregion
    }
}
