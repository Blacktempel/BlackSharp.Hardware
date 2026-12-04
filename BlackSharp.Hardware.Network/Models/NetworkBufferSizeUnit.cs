// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Models
{
    /// <summary>
    /// Defines the supported network buffer size unit values.
    /// </summary>
    public enum NetworkBufferSizeUnit
    {
        /// <summary>
        /// Indicates that the measurement unit could not be determined.
        /// </summary>
        Unknown     = 0,

        /// <summary>
        /// Uses descriptors as the measurement unit.
        /// </summary>
        Descriptors = 1,

        /// <summary>
        /// Uses bytes as the measurement unit.
        /// </summary>
        Bytes       = 2,
    }
}
