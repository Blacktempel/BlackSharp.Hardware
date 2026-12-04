// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents MEGARAID PASS THROUGH data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct MEGARAID_PASS_THROUGH
    {
        #region Fields

        /// <summary>
        /// Carries the cmd value exchanged with the native API.
        /// </summary>
        public byte Cmd;

        /// <summary>
        /// Defines the expected size of sense length.
        /// </summary>
        public byte SenseLength;

        /// <summary>
        /// Carries the cmd status value exchanged with the native API.
        /// </summary>
        public byte CmdStatus;

        /// <summary>
        /// Carries the SCSI status value exchanged with the native API.
        /// </summary>
        public byte ScsiStatus;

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
        /// Carries the context value exchanged with the native API.
        /// </summary>
        public uint Context;

        /// <summary>
        /// Carries the padding 0 value exchanged with the native API.
        /// </summary>
        public uint Padding0;

        /// <summary>
        /// Carries the flags value exchanged with the native API.
        /// </summary>
        public ushort Flags;

        /// <summary>
        /// Defines the maximum duration allowed for time out value.
        /// </summary>
        public ushort TimeOutValue;

        /// <summary>
        /// Defines the expected size of data transfer length.
        /// </summary>
        public uint DataTransferLength;

        /// <summary>
        /// Carries the sense info offset lo value exchanged with the native API.
        /// </summary>
        public uint SenseInfoOffsetLo;

        /// <summary>
        /// Carries the sense info offset hi value exchanged with the native API.
        /// </summary>
        public uint   SenseInfoOffsetHi;

        /// <summary>
        /// Stores the known cdb entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] Cdb;

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the MEGARAID PASS THROUGH component.
        /// </summary>
        /// <returns>The value produced by create.</returns>
        public static MEGARAID_PASS_THROUGH Create()
        {
            return new MEGARAID_PASS_THROUGH
            {
                Cdb = new byte[16]
            };
        }

        #endregion
    }
}
