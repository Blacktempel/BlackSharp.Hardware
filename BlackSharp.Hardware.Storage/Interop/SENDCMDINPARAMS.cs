// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents SENDCMDINPARAMS data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SENDCMDINPARAMS
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of c buffer size.
        /// </summary>
        public uint cBufferSize;

        /// <summary>
        /// Carries the ir drive regs value exchanged with the native API.
        /// </summary>
        public IDEREGS irDriveRegs;

        /// <summary>
        /// Carries the b drive number value exchanged with the native API.
        /// </summary>
        public byte   bDriveNumber;

        /// <summary>
        /// Stores the known b reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
        public byte[] bReserved;

        /// <summary>
        /// Stores the known dw reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public uint[] dwReserved;

        /// <summary>
        /// Stores the known b buffer entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
        public byte[] bBuffer;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static SENDCMDINPARAMS CreateDefault()
        {
            var value = new SENDCMDINPARAMS();

            value.bReserved  = new byte[3];
            value.dwReserved = new uint[4];
            value.bBuffer    = new byte[1];

            return value;
        }

        #endregion
    }
}
