// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents PARTITION INFORMATION MBR RAW data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Explicit)]
    public struct PARTITION_INFORMATION_MBR_RAW
    {
        #region Fields

        /// <summary>
        /// Carries the partition type value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public byte PartitionType;

        /// <summary>
        /// Carries the boot indicator value exchanged with the native API.
        /// </summary>
        [FieldOffset(1)]
        public byte BootIndicator;

        /// <summary>
        /// Carries the recognized partition value exchanged with the native API.
        /// </summary>
        [FieldOffset(2)]
        public byte RecognizedPartition;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        [FieldOffset(3)]
        public byte Reserved;

        /// <summary>
        /// Carries the hidden sectors value exchanged with the native API.
        /// </summary>
        [FieldOffset(4)]
        public uint HiddenSectors;

        /// <summary>
        /// Carries the partition ID value exchanged with the native API.
        /// </summary>
        [FieldOffset(8)]
        public Guid PartitionID;

        #endregion
    }
}
