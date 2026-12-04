// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents ATA PASS THROUGH EX data exchanged with the underlying platform.
    /// </summary>
    public struct ATA_PASS_THROUGH_EX
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of length.
        /// </summary>
        public ushort Length;

        /// <summary>
        /// Carries the ATA flags value exchanged with the native API.
        /// </summary>
        public ushort AtaFlags;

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
        /// Carries the reserved as uchar value exchanged with the native API.
        /// </summary>
        public byte ReservedAsUchar;

        /// <summary>
        /// Defines the expected size of data transfer length.
        /// </summary>
        public uint DataTransferLength;

        /// <summary>
        /// Defines the maximum duration allowed for time out value.
        /// </summary>
        public uint TimeOutValue;

        /// <summary>
        /// Carries the reserved as ulong value exchanged with the native API.
        /// </summary>
        public uint ReservedAsUlong;

        /// <summary>
        /// Carries the padding value exchanged with the native API.
        /// </summary>
        public uint Padding;

        /// <summary>
        /// Defines the byte offset used to locate data buffer offset in the native payload.
        /// </summary>
        public ulong DataBufferOffset;

        /// <summary>
        /// Carries the previous task file value exchanged with the native API.
        /// </summary>
        public IDEREGS PreviousTaskFile;

        /// <summary>
        /// Carries the current task file value exchanged with the native API.
        /// </summary>
        public IDEREGS CurrentTaskFile;

        #endregion
    }
}
