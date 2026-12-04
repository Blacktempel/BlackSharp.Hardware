// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents GETVERSIONINPARAMS data exchanged with the underlying platform.
    /// </summary>
    public struct GETVERSIONINPARAMS
    {
        #region Fields

        /// <summary>
        /// Carries the b version value exchanged with the native API.
        /// </summary>
        public byte bVersion;

        /// <summary>
        /// Carries the b revision value exchanged with the native API.
        /// </summary>
        public byte bRevision;

        /// <summary>
        /// Carries the b reserved value exchanged with the native API.
        /// </summary>
        public byte bReserved;

        /// <summary>
        /// Carries the b IDE device map value exchanged with the native API.
        /// </summary>
        public byte bIDEDeviceMap;

        /// <summary>
        /// Carries the f capabilities value exchanged with the native API.
        /// </summary>
        public uint   fCapabilities;

        /// <summary>
        /// Stores the known dw reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public uint[] dwReserved;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static GETVERSIONINPARAMS CreateDefault()
        {
            var value = new GETVERSIONINPARAMS();

            value.dwReserved = new uint[4];

            return value;
        }

        #endregion
    }
}
