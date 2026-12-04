// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents SENDCMDOUTPARAMS data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SENDCMDOUTPARAMS
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of c buffer size.
        /// </summary>
        public uint cBufferSize;

        /// <summary>
        /// Carries the driver status value exchanged with the native API.
        /// </summary>
        public DRIVERSTATUS DriverStatus;

        /// <summary>
        /// Stores the known b buffer entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
        public byte[]       bBuffer;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static SENDCMDOUTPARAMS CreateDefault()
        {
            var value = new SENDCMDOUTPARAMS();

            value.DriverStatus = DRIVERSTATUS.CreateDefault();
            value.bBuffer      = new byte[1];

            return value;
        }

        #endregion
    }
}
