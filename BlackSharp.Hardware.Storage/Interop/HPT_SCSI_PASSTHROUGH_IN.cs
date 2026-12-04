// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT SCSI PASSTHROUGH IN data exchanged with the underlying platform.
    /// </summary>
    internal struct HPT_SCSI_PASSTHROUGH_IN
    {
        #region Fields

        /// <summary>
        /// Carries the device ID value exchanged with the native API.
        /// </summary>
        public uint DeviceID;

        /// <summary>
        /// Carries the protocol value exchanged with the native API.
        /// </summary>
        public byte Protocol;

        /// <summary>
        /// Carries the reserve 1 value exchanged with the native API.
        /// </summary>
        public byte Reserve1;

        /// <summary>
        /// Carries the reserve 2 value exchanged with the native API.
        /// </summary>
        public byte Reserve2;

        /// <summary>
        /// Defines the expected size of cdb length.
        /// </summary>
        public byte   CdbLength;

        /// <summary>
        /// Stores the known cdb entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] Cdb;

        /// <summary>
        /// Defines the expected size of data length.
        /// </summary>
        public uint DataLength;

        #endregion
    }
}
