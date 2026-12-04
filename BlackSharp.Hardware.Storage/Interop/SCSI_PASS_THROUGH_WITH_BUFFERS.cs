// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents SCSI PASS THROUGH WITH BUFFERS data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SCSI_PASS_THROUGH_WITH_BUFFERS
    {
        #region Fields

        /// <summary>
        /// Carries the spt value exchanged with the native API.
        /// </summary>
        public SCSI_PASS_THROUGH Spt;

        /// <summary>
        /// Carries the filler value exchanged with the native API.
        /// </summary>
        public uint   Filler;

        /// <summary>
        /// Stores the known sense buf entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] SenseBuf;

        /// <summary>
        /// Stores the known data buf entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 512)]
        public byte[] DataBuf;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static SCSI_PASS_THROUGH_WITH_BUFFERS CreateDefault()
        {
            var value = new SCSI_PASS_THROUGH_WITH_BUFFERS();

            value.Spt      = SCSI_PASS_THROUGH.CreateDefault();
            value.SenseBuf = new byte[32];
            value.DataBuf  = new byte[512];

            return value;
        }

        #endregion
    }
}
