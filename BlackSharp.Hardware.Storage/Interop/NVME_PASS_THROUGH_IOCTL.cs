// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents NVMe PASS THROUGH IOCTL data exchanged with the underlying platform.
    /// </summary>
    public struct NVME_PASS_THROUGH_IOCTL
    {
        #region Fields

        /// <summary>
        /// Carries the srb I/O ctrl value exchanged with the native API.
        /// </summary>
        public SRB_IO_CONTROL SrbIoCtrl;

        /// <summary>
        /// Stores the known vendor specific entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
        public uint[]         VendorSpecific;

        /// <summary>
        /// Stores the known NVMe cmd entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public uint[]         NVMeCmd;

        /// <summary>
        /// Stores the known cpl entry entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public uint[]         CplEntry;

        /// <summary>
        /// Carries the direction value exchanged with the native API.
        /// </summary>
        public uint Direction;

        /// <summary>
        /// Carries the queue ID value exchanged with the native API.
        /// </summary>
        public uint QueueID;

        /// <summary>
        /// Carries the data buffer len value exchanged with the native API.
        /// </summary>
        public uint DataBufferLen;

        /// <summary>
        /// Carries the meta data len value exchanged with the native API.
        /// </summary>
        public uint MetaDataLen;

        /// <summary>
        /// Carries the return buffer len value exchanged with the native API.
        /// </summary>
        public uint   ReturnBufferLen;

        /// <summary>
        /// Stores the known data buffer entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = BufferSizeConstants.Size4K)]
        public byte[] DataBuffer;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static NVME_PASS_THROUGH_IOCTL CreateDefault()
        {
            var value = new NVME_PASS_THROUGH_IOCTL();

            value.SrbIoCtrl      = new SRB_IO_CONTROL();
            value.VendorSpecific = new uint[6];
            value.NVMeCmd        = new uint[16];
            value.CplEntry       = new uint[4];
            value.DataBuffer     = new byte[BufferSizeConstants.Size4K];

            return value;
        }

        #endregion
    }
}
