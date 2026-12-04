// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents SRB I/O CONTROL data exchanged with the underlying platform.
    /// </summary>
    public struct SRB_IO_CONTROL
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of header length.
        /// </summary>
        public uint   HeaderLength;

        /// <summary>
        /// Stores the known signature entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] Signature;

        /// <summary>
        /// Defines the maximum duration allowed for timeout.
        /// </summary>
        public uint Timeout;

        /// <summary>
        /// Carries the control code value exchanged with the native API.
        /// </summary>
        public uint ControlCode;

        /// <summary>
        /// Carries the return code value exchanged with the native API.
        /// </summary>
        public uint ReturnCode;

        /// <summary>
        /// Defines the expected size of length.
        /// </summary>
        public uint Length;

        #endregion
    }
}
