// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop.Linux
{
    /// <summary>
    /// Represents Linux NVMe ADMIN CMD data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct LINUX_NVME_ADMIN_CMD
    {
        #region Fields

        /// <summary>
        /// Carries the opcode value exchanged with the native API.
        /// </summary>
        public byte   opcode;

        /// <summary>
        /// Carries the flags value exchanged with the native API.
        /// </summary>
        public byte   flags;

        /// <summary>
        /// Carries the rsvd 1 value exchanged with the native API.
        /// </summary>
        public ushort rsvd1;

        /// <summary>
        /// Carries the nsid value exchanged with the native API.
        /// </summary>
        public uint   nsid;

        /// <summary>
        /// Carries the CDW2 value exchanged with the native API.
        /// </summary>
        public uint   cdw2;

        /// <summary>
        /// Carries the CDW3 value exchanged with the native API.
        /// </summary>
        public uint   cdw3;

        /// <summary>
        /// Carries the metadata value exchanged with the native API.
        /// </summary>
        public ulong  metadata;

        /// <summary>
        /// Carries the addr value exchanged with the native API.
        /// </summary>
        public ulong  addr;

        /// <summary>
        /// Carries the metadata len value exchanged with the native API.
        /// </summary>
        public uint   metadata_len;

        /// <summary>
        /// Carries the data len value exchanged with the native API.
        /// </summary>
        public uint   data_len;

        /// <summary>
        /// Carries the CDW10 value exchanged with the native API.
        /// </summary>
        public uint   cdw10;

        /// <summary>
        /// Carries the CDW11 value exchanged with the native API.
        /// </summary>
        public uint   cdw11;

        /// <summary>
        /// Carries the CDW12 value exchanged with the native API.
        /// </summary>
        public uint   cdw12;

        /// <summary>
        /// Carries the CDW13 value exchanged with the native API.
        /// </summary>
        public uint   cdw13;

        /// <summary>
        /// Carries the CDW14 value exchanged with the native API.
        /// </summary>
        public uint   cdw14;

        /// <summary>
        /// Carries the CDW15 value exchanged with the native API.
        /// </summary>
        public uint   cdw15;

        /// <summary>
        /// Defines the maximum duration allowed for timeout ms.
        /// </summary>
        public uint   timeout_ms;

        /// <summary>
        /// Carries the result value exchanged with the native API.
        /// </summary>
        public uint   result;

        #endregion
    }
}
