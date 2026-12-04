// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Models
{
    /// <summary>
    /// Provides the SMART version info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SmartVersionInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SmartVersionInfo"/> class.
        /// </summary>
        public SmartVersionInfo()
        {
            ReservedValues = Array.Empty<uint>();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the version.
        /// </summary>
        public byte Version { get; set; }

        /// <summary>
        /// Gets or sets the revision.
        /// </summary>
        public byte Revision { get; set; }

        /// <summary>
        /// Gets or sets the reserved.
        /// </summary>
        public byte Reserved { get; set; }

        /// <summary>
        /// Gets or sets the ide device map.
        /// </summary>
        public byte IdeDeviceMap { get; set; }

        /// <summary>
        /// Gets or sets the capabilities.
        /// </summary>
        public uint Capabilities { get; set; }

        /// <summary>
        /// Gets or sets the reserved values associated with this instance.
        /// </summary>
        public uint[] ReservedValues { get; set; }

        #endregion
    }
}
