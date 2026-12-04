// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents MEGARAID PASS THROUGH IOCTL data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct MEGARAID_PASS_THROUGH_IOCTL
    {
        #region Fields

        /// <summary>
        /// Carries the srb I/O ctrl value exchanged with the native API.
        /// </summary>
        public SRB_IO_CONTROL SrbIoCtrl;

        /// <summary>
        /// Carries the mpt value exchanged with the native API.
        /// </summary>
        public MEGARAID_PASS_THROUGH Mpt;

        /// <summary>
        /// Stores the known sense buf entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MegaRaidMiniportConstants.SenseBufferLengthForPassThrough)]
        public byte[]                SenseBuf;

        /// <summary>
        /// Stores the known data buf entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MegaRaidMiniportConstants.DataBufferLength)]
        public byte[]                DataBuf;

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the MEGARAID PASS THROUGH IOCTL component.
        /// </summary>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="payloadDataLength">The payload data length used by the operation.</param>
        /// <returns>The value produced by create.</returns>
        public static MEGARAID_PASS_THROUGH_IOCTL Create(string signature, uint payloadDataLength)
        {
            return new MEGARAID_PASS_THROUGH_IOCTL
            {
                SrbIoCtrl = MegaRaidMiniportStructureFactory.CreateSrbIoControl(signature, (uint)(Marshal.SizeOf<MEGARAID_PASS_THROUGH_IOCTL>() - MegaRaidMiniportConstants.DataBufferLength + payloadDataLength)),
                Mpt       = MEGARAID_PASS_THROUGH.Create(),
                SenseBuf  = new byte[MegaRaidMiniportConstants.SenseBufferLengthForPassThrough],
                DataBuf = new byte[MegaRaidMiniportConstants.DataBufferLength]
            };
        }

        #endregion
    }
}
