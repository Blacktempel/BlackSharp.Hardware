// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents DRIVERSTATUS data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct DRIVERSTATUS
    {
        #region Fields

        /// <summary>
        /// Carries the b driver error value exchanged with the native API.
        /// </summary>
        public byte bDriverError;

        /// <summary>
        /// Carries the b IDE error value exchanged with the native API.
        /// </summary>
        public byte   bIDEError;

        /// <summary>
        /// Stores the known b reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] bReserved;

        /// <summary>
        /// Stores the known dw reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public uint[] dwReserved;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static DRIVERSTATUS CreateDefault()
        {
            var value = new DRIVERSTATUS();

            value.bReserved  = new byte[2];
            value.dwReserved = new uint[2];

            return value;
        }

        #endregion
    }
}
