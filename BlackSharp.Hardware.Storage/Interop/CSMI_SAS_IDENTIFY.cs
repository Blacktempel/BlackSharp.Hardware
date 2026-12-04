// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents CSMI SAS IDENTIFY data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CSMI_SAS_IDENTIFY
    {
        #region Fields

        /// <summary>
        /// Carries the b device type value exchanged with the native API.
        /// </summary>
        public byte bDeviceType;

        /// <summary>
        /// Carries the b restricted value exchanged with the native API.
        /// </summary>
        public byte bRestricted;

        /// <summary>
        /// Carries the b initiator port protocol value exchanged with the native API.
        /// </summary>
        public byte bInitiatorPortProtocol;

        /// <summary>
        /// Carries the b target port protocol value exchanged with the native API.
        /// </summary>
        public byte   bTargetPortProtocol;

        /// <summary>
        /// Stores the known b restricted 2 entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] bRestricted2;

        /// <summary>
        /// Stores the known b SAS address entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] bSASAddress;

        /// <summary>
        /// Carries the b phy identifier value exchanged with the native API.
        /// </summary>
        public byte bPhyIdentifier;

        /// <summary>
        /// Carries the b signal class value exchanged with the native API.
        /// </summary>
        public byte   bSignalClass;

        /// <summary>
        /// Stores the known b reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
        public byte[] bReserved;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static CSMI_SAS_IDENTIFY CreateDefault()
        {
            var value = new CSMI_SAS_IDENTIFY();

            value.bRestricted2 = new byte[8];
            value.bSASAddress  = new byte[8];
            value.bReserved    = new byte[6];

            return value;
        }

        #endregion
    }
}
