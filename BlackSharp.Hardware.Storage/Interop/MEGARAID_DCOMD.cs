// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents MEGARAID DCOMD data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct MEGARAID_DCOMD
    {
        #region Fields

        /// <summary>
        /// Carries the cmd value exchanged with the native API.
        /// </summary>
        public byte Cmd;

        /// <summary>
        /// Carries the reserved 0 value exchanged with the native API.
        /// </summary>
        public byte Reserved0;

        /// <summary>
        /// Carries the cmd status value exchanged with the native API.
        /// </summary>
        public byte   CmdStatus;

        /// <summary>
        /// Stores the known reserved 1 entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public byte[] Reserved1;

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
        /// Carries the opcode value exchanged with the native API.
        /// </summary>
        public uint   Opcode;

        /// <summary>
        /// Stores the known mbox entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MegaRaidMiniportConstants.MailboxLength)]
        public byte[] Mbox;

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the MEGARAID DCOMD component.
        /// </summary>
        /// <returns>The value produced by create.</returns>
        public static MEGARAID_DCOMD Create()
        {
            return new MEGARAID_DCOMD
            {
                Reserved1 = new byte[4],
                Mbox = new byte[MegaRaidMiniportConstants.MailboxLength]
            };
        }

        #endregion
    }
}
