// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents SCSI ADDRESS data exchanged with the underlying platform.
    /// </summary>
    public struct SCSI_ADDRESS
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of length.
        /// </summary>
        public int Length;

        /// <summary>
        /// Carries the port number value exchanged with the native API.
        /// </summary>
        public byte PortNumber;

        /// <summary>
        /// Carries the path ID value exchanged with the native API.
        /// </summary>
        public byte PathID;

        /// <summary>
        /// Carries the target ID value exchanged with the native API.
        /// </summary>
        public byte TargetID;

        /// <summary>
        /// Carries the lun value exchanged with the native API.
        /// </summary>
        public byte Lun;

        #endregion
    }
}
