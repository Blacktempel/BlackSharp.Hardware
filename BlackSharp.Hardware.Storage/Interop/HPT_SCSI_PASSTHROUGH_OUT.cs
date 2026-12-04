// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT SCSI PASSTHROUGH OUT data exchanged with the underlying platform.
    /// </summary>
    internal struct HPT_SCSI_PASSTHROUGH_OUT
    {
        #region Fields

        /// <summary>
        /// Carries the SCSI status value exchanged with the native API.
        /// </summary>
        public byte ScsiStatus;

        /// <summary>
        /// Carries the reserve 1 value exchanged with the native API.
        /// </summary>
        public byte Reserve1;

        /// <summary>
        /// Carries the reserve 2 value exchanged with the native API.
        /// </summary>
        public byte Reserve2;

        /// <summary>
        /// Carries the reserve 3 value exchanged with the native API.
        /// </summary>
        public byte Reserve3;

        /// <summary>
        /// Defines the expected size of data length.
        /// </summary>
        public uint DataLength;

        #endregion
    }
}
