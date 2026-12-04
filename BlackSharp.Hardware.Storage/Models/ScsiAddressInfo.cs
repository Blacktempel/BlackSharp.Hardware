// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Models
{
    /// <summary>
    /// Provides the SCSI address info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class ScsiAddressInfo
    {
        #region Properties

        /// <summary>
        /// Gets or sets the length.
        /// </summary>
        public int Length { get; set; }

        /// <summary>
        /// Gets or sets the port number.
        /// </summary>
        public byte PortNumber { get; set; }

        /// <summary>
        /// Gets or sets the path identifier.
        /// </summary>
        public byte PathID { get; set; }

        /// <summary>
        /// Gets or sets the target identifier.
        /// </summary>
        public byte TargetID { get; set; }

        /// <summary>
        /// Gets or sets the lun.
        /// </summary>
        public byte Lun { get; set; }

        #endregion
    }
}
