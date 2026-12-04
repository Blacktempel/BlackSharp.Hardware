// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents SCSI PASS THROUGH data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    public struct SCSI_PASS_THROUGH
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of length.
        /// </summary>
        public ushort Length;

        /// <summary>
        /// Carries the SCSI status value exchanged with the native API.
        /// </summary>
        public byte ScsiStatus;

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

        /// <summary>
        /// Defines the expected size of cdb length.
        /// </summary>
        public byte CdbLength;

        /// <summary>
        /// Defines the expected size of sense info length.
        /// </summary>
        public byte SenseInfoLength;

        /// <summary>
        /// Carries the data in value exchanged with the native API.
        /// </summary>
        public byte DataIn;

        /// <summary>
        /// Defines the expected size of data transfer length.
        /// </summary>
        public uint DataTransferLength;

        /// <summary>
        /// Defines the maximum duration allowed for time out value.
        /// </summary>
        public uint TimeOutValue;

        /// <summary>
        /// Defines the byte offset used to locate data buffer offset in the native payload.
        /// </summary>
        public /*UIntPtr*/ulong DataBufferOffset;

        /// <summary>
        /// Defines the byte offset used to locate sense info offset in the native payload.
        /// </summary>
        public uint   SenseInfoOffset;

        /// <summary>
        /// Stores the known cdb entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] Cdb;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static SCSI_PASS_THROUGH CreateDefault()
        {
            var value = new SCSI_PASS_THROUGH();

            value.Cdb = new byte[16];

            return value;
        }

        #endregion
    }
}
