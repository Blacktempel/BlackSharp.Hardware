// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop.Linux
{
    /// <summary>
    /// Represents SG I/O HDR data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct SG_IO_HDR
    {
        #region Fields

        /// <summary>
        /// Carries the interface ID value exchanged with the native API.
        /// </summary>
        public int    interface_id;

        /// <summary>
        /// Carries the dxfer direction value exchanged with the native API.
        /// </summary>
        public int    dxfer_direction;

        /// <summary>
        /// Carries the cmd len value exchanged with the native API.
        /// </summary>
        public byte   cmd_len;

        /// <summary>
        /// Carries the mx sb len value exchanged with the native API.
        /// </summary>
        public byte   mx_sb_len;

        /// <summary>
        /// Defines the expected size of iovec count.
        /// </summary>
        public ushort iovec_count;

        /// <summary>
        /// Carries the dxfer len value exchanged with the native API.
        /// </summary>
        public uint   dxfer_len;

        /// <summary>
        /// Carries the dxferp value exchanged with the native API.
        /// </summary>
        public IntPtr dxferp;

        /// <summary>
        /// Carries the cmdp value exchanged with the native API.
        /// </summary>
        public IntPtr cmdp;

        /// <summary>
        /// Carries the sbp value exchanged with the native API.
        /// </summary>
        public IntPtr sbp;

        /// <summary>
        /// Defines the maximum duration allowed for timeout.
        /// </summary>
        public uint   timeout;

        /// <summary>
        /// Carries the flags value exchanged with the native API.
        /// </summary>
        public uint   flags;

        /// <summary>
        /// Carries the pack ID value exchanged with the native API.
        /// </summary>
        public int    pack_id;

        /// <summary>
        /// Carries the usr ptr value exchanged with the native API.
        /// </summary>
        public IntPtr usr_ptr;

        /// <summary>
        /// Carries the status value exchanged with the native API.
        /// </summary>
        public byte   status;

        /// <summary>
        /// Carries the masked status value exchanged with the native API.
        /// </summary>
        public byte   masked_status;

        /// <summary>
        /// Carries the msg status value exchanged with the native API.
        /// </summary>
        public byte   msg_status;

        /// <summary>
        /// Carries the sb len wr value exchanged with the native API.
        /// </summary>
        public byte   sb_len_wr;

        /// <summary>
        /// Carries the host status value exchanged with the native API.
        /// </summary>
        public ushort host_status;

        /// <summary>
        /// Carries the driver status value exchanged with the native API.
        /// </summary>
        public ushort driver_status;

        /// <summary>
        /// Carries the resid value exchanged with the native API.
        /// </summary>
        public int    resid;

        /// <summary>
        /// Carries the duration value exchanged with the native API.
        /// </summary>
        public uint   duration;

        /// <summary>
        /// Carries the info value exchanged with the native API.
        /// </summary>
        public uint   info;

        #endregion
    }
}
