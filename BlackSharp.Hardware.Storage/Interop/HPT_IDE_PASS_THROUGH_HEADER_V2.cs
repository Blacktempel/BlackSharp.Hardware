// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT IDE PASS THROUGH HEADER V 2 data exchanged with the underlying platform.
    /// </summary>
    internal struct HPT_IDE_PASS_THROUGH_HEADER_V2
    {
        #region Fields

        /// <summary>
        /// Carries the device ID value exchanged with the native API.
        /// </summary>
        public uint DeviceID;

        /// <summary>
        /// Carries the features reg value exchanged with the native API.
        /// </summary>
        public ushort FeaturesReg;

        /// <summary>
        /// Carries the sector count reg value exchanged with the native API.
        /// </summary>
        public ushort SectorCountReg;

        /// <summary>
        /// Carries the lba low reg value exchanged with the native API.
        /// </summary>
        public ushort LbaLowReg;

        /// <summary>
        /// Carries the lba mid reg value exchanged with the native API.
        /// </summary>
        public ushort LbaMidReg;

        /// <summary>
        /// Carries the lba high reg value exchanged with the native API.
        /// </summary>
        public ushort LbaHighReg;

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
        public ushort SectorTransferCount;

        /// <summary>
        /// Carries the protocol value exchanged with the native API.
        /// </summary>
        public byte Protocol;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        public byte Reserved;

        #endregion
    }
}
