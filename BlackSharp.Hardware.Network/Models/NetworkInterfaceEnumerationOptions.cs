// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Models
{
    /// <summary>
    /// Specifies configuration used by the network interface enumeration component.
    /// </summary>
    public sealed class NetworkInterfaceEnumerationOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include inactive interfaces.
        /// </summary>
        public bool IncludeInactiveInterfaces { get; set; } = true;

        /// <summary>
        /// Gets or sets the include virtual interfaces.
        /// </summary>
        public bool IncludeVirtualInterfaces { get; set; } = true;

        /// <summary>
        /// Gets or sets the include loopback interfaces.
        /// </summary>
        public bool IncludeLoopbackInterfaces { get; set; } = true;

        /// <summary>
        /// Gets or sets the include tunnel interfaces.
        /// </summary>
        public bool IncludeTunnelInterfaces { get; set; } = true;

        /// <summary>
        /// Gets or sets the include hidden or filter interfaces.
        /// </summary>
        public bool IncludeHiddenOrFilterInterfaces { get; set; }

        #endregion
    }
}
