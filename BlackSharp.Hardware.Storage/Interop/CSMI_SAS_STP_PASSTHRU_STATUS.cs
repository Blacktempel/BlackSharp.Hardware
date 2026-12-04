// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents CSMI SAS STP PASSTHRU STATUS data exchanged with the underlying platform.
    /// </summary>
    public struct CSMI_SAS_STP_PASSTHRU_STATUS
    {
        #region Fields

        /// <summary>
        /// Carries the b connection status value exchanged with the native API.
        /// </summary>
        public byte   bConnectionStatus;

        /// <summary>
        /// Stores the known b reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
        public byte[] bReserved;

        /// <summary>
        /// Stores the known b status FIS entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 20)]
        public byte[] bStatusFIS;

        /// <summary>
        /// Stores the known u SCR entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public uint[] uSCR;

        /// <summary>
        /// Carries the u data bytes value exchanged with the native API.
        /// </summary>
        public uint uDataBytes;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static CSMI_SAS_STP_PASSTHRU_STATUS CreateDefault()
        {
            var value = new CSMI_SAS_STP_PASSTHRU_STATUS();

            value.bReserved  = new byte[3];
            value.bStatusFIS = new byte[20];
            value.uSCR       = new uint[16];

            return value;
        }

        #endregion
    }
}
