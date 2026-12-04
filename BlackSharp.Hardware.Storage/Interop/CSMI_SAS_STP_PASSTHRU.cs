// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents CSMI SAS STP PASSTHRU data exchanged with the underlying platform.
    /// </summary>
    public struct CSMI_SAS_STP_PASSTHRU
    {
        #region Fields

        /// <summary>
        /// Carries the b phy identifier value exchanged with the native API.
        /// </summary>
        public byte bPhyIdentifier;

        /// <summary>
        /// Carries the b port identifier value exchanged with the native API.
        /// </summary>
        public byte bPortIdentifier;

        /// <summary>
        /// Carries the b connection rate value exchanged with the native API.
        /// </summary>
        public byte bConnectionRate;

        /// <summary>
        /// Carries the b reserved value exchanged with the native API.
        /// </summary>
        public byte   bReserved;

        /// <summary>
        /// Stores the known b destination SAS address entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] bDestinationSASAddress;

        /// <summary>
        /// Stores the known b reserved 2 entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public byte[] bReserved2;

        /// <summary>
        /// Stores the known b command FIS entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 20)]
        public byte[] bCommandFIS;

        /// <summary>
        /// Carries the u flags value exchanged with the native API.
        /// </summary>
        public uint uFlags;

        /// <summary>
        /// Defines the expected size of u data length.
        /// </summary>
        public uint uDataLength;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static CSMI_SAS_STP_PASSTHRU CreateDefault()
        {
            var value = new CSMI_SAS_STP_PASSTHRU();

            value.bDestinationSASAddress = new byte[8];
            value.bReserved2             = new byte[4];
            value.bCommandFIS            = new byte[20];

            return value;
        }

        #endregion
    }
}
