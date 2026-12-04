// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents CSMI SAS STP PASSTHRU BUFFER data exchanged with the underlying platform.
    /// </summary>
    public struct CSMI_SAS_STP_PASSTHRU_BUFFER
    {
        #region Fields

        /// <summary>
        /// Carries the IOCTL header value exchanged with the native API.
        /// </summary>
        public SRB_IO_CONTROL IoctlHeader;

        /// <summary>
        /// Carries the parameters value exchanged with the native API.
        /// </summary>
        public CSMI_SAS_STP_PASSTHRU Parameters;

        /// <summary>
        /// Carries the status value exchanged with the native API.
        /// </summary>
        public CSMI_SAS_STP_PASSTHRU_STATUS Status;

        /// <summary>
        /// Stores the known b data buffer entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
        public byte[]                       bDataBuffer;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static CSMI_SAS_STP_PASSTHRU_BUFFER CreateDefault()
        {
            var value = new CSMI_SAS_STP_PASSTHRU_BUFFER();

            value.IoctlHeader           = new SRB_IO_CONTROL();
            value.IoctlHeader.Signature = new byte[8];
            value.Parameters            = CSMI_SAS_STP_PASSTHRU.CreateDefault();
            value.Status                = CSMI_SAS_STP_PASSTHRU_STATUS.CreateDefault();
            value.bDataBuffer           = new byte[1];

            return value;
        }

        #endregion
    }
}
