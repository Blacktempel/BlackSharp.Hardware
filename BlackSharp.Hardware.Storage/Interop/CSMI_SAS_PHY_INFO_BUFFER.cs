// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents CSMI SAS PHY INFO BUFFER data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CSMI_SAS_PHY_INFO_BUFFER
    {
        #region Fields

        /// <summary>
        /// Carries the IOCTL header value exchanged with the native API.
        /// </summary>
        public SRB_IO_CONTROL IoctlHeader;

        /// <summary>
        /// Carries the information value exchanged with the native API.
        /// </summary>
        public CSMI_SAS_PHY_INFO Information;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static CSMI_SAS_PHY_INFO_BUFFER CreateDefault()
        {
            var value = new CSMI_SAS_PHY_INFO_BUFFER();

            value.IoctlHeader           = new SRB_IO_CONTROL();
            value.IoctlHeader.Signature = new byte[8];
            value.Information           = CSMI_SAS_PHY_INFO.CreateDefault();

            return value;
        }

        #endregion
    }
}
