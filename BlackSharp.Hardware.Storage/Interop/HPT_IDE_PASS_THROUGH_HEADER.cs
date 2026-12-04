// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT IDE PASS THROUGH HEADER data exchanged with the underlying platform.
    /// </summary>
    internal struct HPT_IDE_PASS_THROUGH_HEADER
    {
        #region Fields

        /// <summary>
        /// Carries the device ID value exchanged with the native API.
        /// </summary>
        public uint DeviceID;

        /// <summary>
        /// Carries the features reg value exchanged with the native API.
        /// </summary>
        public byte FeaturesReg;

        /// <summary>
        /// Carries the sector count reg value exchanged with the native API.
        /// </summary>
        public byte SectorCountReg;

        /// <summary>
        /// Carries the lba low reg value exchanged with the native API.
        /// </summary>
        public byte LbaLowReg;

        /// <summary>
        /// Carries the lba mid reg value exchanged with the native API.
        /// </summary>
        public byte LbaMidReg;

        /// <summary>
        /// Carries the lba high reg value exchanged with the native API.
        /// </summary>
        public byte LbaHighReg;

        /// <summary>
        /// Carries the drive head reg value exchanged with the native API.
        /// </summary>
        public byte DriveHeadReg;

        /// <summary>
        /// Carries the command reg value exchanged with the native API.
        /// </summary>
        public byte CommandReg;

        /// <summary>
        /// Defines the expected size of sector transfer count.
        /// </summary>
        public byte SectorTransferCount;

        /// <summary>
        /// Carries the protocol value exchanged with the native API.
        /// </summary>
        public byte   Protocol;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
        public byte[] Reserved;

        #endregion
    }
}
